#!/usr/bin/env bash
set -euo pipefail

# Contracts.Tests owns the executable recovery, destination and NuGet range
# suites. These remaining product suites have no second CI owner.
# Run independent product checks concurrently while preserving deterministic
# output ordering and fail-fast error reporting.
log_dir="$(mktemp -d "${RUNNER_TEMP:-/tmp}/tenants-product-unit-checks.XXXXXX")"
declare -a task_pids=()
declare -a task_names=()
declare -a task_logs=()
declare -a task_statuses=()

cleanup_logs() {
    local pid
    for pid in "${task_pids[@]+"${task_pids[@]}"}"; do
        if [[ -n "$pid" ]]; then
            kill "$pid" >/dev/null 2>&1 || true
        fi
    done
    rm -rf -- "$log_dir"
}
trap cleanup_logs EXIT

start_task() {
    local name="$1"
    shift
    local log_path="${log_dir}/${#task_pids[@]}-${name}.log"
    "$@" >"$log_path" 2>&1 &
    task_pids+=("$!")
    task_names+=("$name")
    task_logs+=("$log_path")
    task_statuses+=("")
}

# Start the 91s loopback sleep-dominated Node browser-wait contract suite first so
# its timer overlaps completely with the CPU-bound Python, browser, and pack checks.
run_node_tests() {
    node --test \
        tests/Hexalith.Tenants.UI.Tests/Browser/authenticated-live-route-waits.test.mjs \
        tests/Hexalith.Tenants.UI.Tests/Browser/authenticated-live-route-evidence.test.mjs \
        tests/Hexalith.Tenants.UI.Tests/Browser/published-frontcomposer-evidence.test.mjs \
        tests/Hexalith.Tenants.UI.Tests/Browser/workspace-focus-host-identity.test.mjs
}

run_fast_python_tests() {
    python3 tests/scripts/test_bootstrap_handoff.py
    python3 tests/scripts/test_catalog_package_consumer.py
    python3 tests/scripts/test_create_synthetic_tenant.py
    python3 tests/scripts/test_dapr_read_policy_evidence.py
    python3 tests/scripts/test_hosted_package_profile.py
    python3 tests/scripts/test_release_validation_context.py
    python3 tests/scripts/test_tenant_audit_source_provenance.py
    python3 -m unittest discover -s scripts/tests -p 'test_*.py' -v
}

run_catalog_artifact_guards() {
    python3 tests/scripts/test_catalog_artifact_guards.py
}

run_focus_and_fast_python() {
    # Use the browser installed centrally for the locked functional workspace.
    export CHROMIUM_BIN
    CHROMIUM_BIN="$(node tests/performance/tenant-audit/chromium.mjs)"
    test -x "$CHROMIUM_BIN"
    TENANTS_BROWSER_BUILD_CONFIGURATION=Release \
        TENANTS_FOCUS_BROWSER_JOBS="${TENANTS_FOCUS_BROWSER_JOBS:-3}" \
        tests/Hexalith.Tenants.UI.Tests/Browser/validate-tenants-focus-browser.sh
    run_fast_python_tests
}

run_pack_consumers_and_cohorts() {
    # Pack the existing Release assets and prove both archive integrity and actual
    # package consumers. No solution rebuild or publication occurs in this hook.
    local package_directory="${RUNNER_TEMP}/tenants-product-packages"
    mkdir "$package_directory"
    for package in Contracts Client Server Testing Aspire; do
        dotnet pack "src/Hexalith.Tenants.${package}/Hexalith.Tenants.${package}.csproj" \
            --configuration Release --no-build --no-restore --output "$package_directory" \
            -p:Version="0.0.0-ci.${GITHUB_RUN_ID}" -p:RepositoryCommit="$GITHUB_SHA" \
            -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true \
            -p:CatalogArtifactVerifierNoBuild=true
    done
    python3 scripts/validate-nuget-packages.py "$package_directory"
    python3 scripts/verify-catalog-package-consumer.py "$package_directory" \
        --expected-source-sha "$GITHUB_SHA" --output "${RUNNER_TEMP}/tenants-product-catalog-consumer.json"
    python3 scripts/validate-consumer-package-references.py "$package_directory" \
        --work-directory "${RUNNER_TEMP}/tenants-product-package-consumers"
    python3 tests/scripts/test_eventstore_cohort_compilation.py
}

# Build CatalogArtifactVerifier once upfront so the five package packs reuse its compiled binary.
dotnet build tools/CatalogArtifactVerifier/CatalogArtifactVerifier.csproj \
    --configuration Release --nologo -v:minimal

start_task node-tests run_node_tests
start_task catalog-guards run_catalog_artifact_guards
start_task focus-browser-and-fast-python run_focus_and_fast_python
start_task pack-consumers-and-cohorts run_pack_consumers_and_cohorts

overall_status=0
for i in "${!task_names[@]}"; do
    status=0
    wait "${task_pids[$i]}" || status=$?
    task_statuses[$i]="$status"
    task_pids[$i]=""
    if [[ "$status" -ne 0 ]]; then
        overall_status=1
    fi
    echo "=== product-unit-check: ${task_names[$i]} (exit ${status}) ==="
    cat "${task_logs[$i]}"
done

task_pids=()
exit "$overall_status"
