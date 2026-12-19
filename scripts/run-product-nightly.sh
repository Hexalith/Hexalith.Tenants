#!/usr/bin/env bash
set -euo pipefail

if [[ "${1:-}" == cleanup ]]; then
    progress_directory="${2:-}"
    runner_temp="${RUNNER_TEMP:?A canonical RUNNER_TEMP is required.}"
    [[ "$runner_temp" == "$(realpath -- "$runner_temp")" && "$runner_temp" != / &&
       "$progress_directory" =~ ^"$runner_temp"/tenants-performance-progress-[[:alnum:]]{8}$ &&
       -d "$progress_directory" && ! -L "$progress_directory" &&
       "$progress_directory" == "$(realpath -- "$progress_directory")" &&
       "$(stat -c %a -- "$progress_directory")" == 700 &&
       -f "$progress_directory/owner" && ! -L "$progress_directory/owner" &&
       "$(stat -c %a -- "$progress_directory/owner")" == 600 ]] || { echo 'performance-progress-cleanup-invalid' >&2; exit 1; }
    cmp -s "$progress_directory/owner" <(printf 'tenants-performance-progress-v1\n') || { echo 'performance-progress-cleanup-invalid' >&2; exit 1; }
    rm -rf -- "$progress_directory"
    exit
fi

# The retained tier has daily cadence. Central release scheduling invokes this
# hook; new cadences must name another real product tier instead of rerunning CI.
[[ "${1:-}" == daily ]] || { echo 'The scheduled product tier requires daily cadence.' >&2; exit 1; }
runner_temp="${RUNNER_TEMP:?A canonical RUNNER_TEMP is required.}"
[[ "$runner_temp" == "$(realpath -- "$runner_temp")" && "$runner_temp" != / ]] || { echo 'performance-progress-root-invalid' >&2; exit 1; }
umask 077
progress_directory="$(mktemp -d "$runner_temp/tenants-performance-progress-XXXXXXXX")"
printf 'tenants-performance-progress-v1\n' > "$progress_directory/owner"
printf '{"schemaVersion":2,"phase":"RunnerStarting","status":"incomplete"}\n' > "$progress_directory/progress.json"
export HEXALITH_TENANTS_PERFORMANCE_PROGRESS_DIRECTORY="$progress_directory"
if [[ -n "${GITHUB_OUTPUT:-}" ]]; then
    printf 'progress_directory=%s\nprogress_path=%s/progress.json\n' "$progress_directory" "$progress_directory" >> "$GITHUB_OUTPUT"
fi
# Reuse the image installed by dapr init, with disposable storage for the
# benchmark. Never leave a partial dataset in the shared Dapr Redis instance.
redis_image="$(docker inspect --type container --format '{{.Image}}' dapr_redis)"
redis_container="$(docker run --rm --detach --publish 127.0.0.1::6379 "$redis_image")"
trap 'docker rm --force "$redis_container" >/dev/null' EXIT
redis_address="$(docker port "$redis_container" 6379/tcp)"
[[ "$redis_address" =~ ^127\.0\.0\.1:([1-9][0-9]{0,4})$ && "${BASH_REMATCH[1]}" -le 65535 ]] || {
    echo 'performance-redis-port-invalid' >&2
    exit 1
}
export HEXALITH_EVENTSTORE_TEST_REDIS_PORT="${BASH_REMATCH[1]}"
HEXALITH_EVENTSTORE_RUN_PERFORMANCE_TESTS=1 HEXALITH_TENANTS_RUN_PERFORMANCE_TESTS=1 \
    dotnet test --project tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj \
        --configuration Release --no-build --no-restore --stop-on-fail off \
        --filter-trait Category=Performance --minimum-expected-tests 1 --fail-skips on \
        --results-directory TestResults/performance \
        --report-xunit-trx --report-xunit-trx-filename perf-results.trx
