#!/usr/bin/env bash
set -euo pipefail

# The current catalog topology is qualified on fresh, isolated backends by the
# serial catalog profiles in scripts/run-product-integration.py.
# This tier retains every in-process and slim Dapr actor integration test across
# five disjoint OS processes so environment-mutating and Dapr sidecar classes stay
# strictly process-isolated while pure in-process tests run concurrently.
mkdir -p TestResults/aspire
log_dir="$(mktemp -d "${RUNNER_TEMP:-/tmp}/tenants-aspire-tier.XXXXXX")"
declare -a shard_pids=()
declare -a shard_names=()
declare -a shard_logs=()

cleanup() {
    local pid
    for pid in "${shard_pids[@]+"${shard_pids[@]}"}"; do
        if [[ -n "$pid" ]]; then
            kill "$pid" >/dev/null 2>&1 || true
        fi
    done
    rm -rf -- "$log_dir"
}
trap cleanup EXIT

project="tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj"
common_args=(
    --project "$project"
    --no-build --no-restore --configuration Release --stop-on-fail off
    --filter-not-trait Category=Performance
    --fail-skips on
    --results-directory TestResults/aspire
    --report-xunit-trx
)

start_shard() {
    local name="$1"
    shift
    local log_path="${log_dir}/${name}.log"
    dotnet test "${common_args[@]}" "$@" >"$log_path" 2>&1 &
    shard_pids+=("$!")
    shard_names+=("$name")
    shard_logs+=("$log_path")
}

# Shard 1: Slim Dapr sidecar tests (process-isolated DAPR_HTTP_PORT/DAPR_GRPC_PORT, serialized).
start_shard dapr \
    --filter-class \
        Hexalith.Tenants.IntegrationTests.DaprEndToEndTests \
        Hexalith.Tenants.IntegrationTests.GracefulDegradationTests \
        Hexalith.Tenants.IntegrationTests.StatelessRestartTests \
    --minimum-expected-tests 20 \
    --report-xunit-trx-filename aspire-dapr.trx

# Shard 2: Environment-variable-mutating bootstrap/gateway/redis/progress tests (process-isolated, serialized).
start_shard env \
    --filter-class \
        Hexalith.Tenants.IntegrationTests.TenantOwnerSourceGatewayTests \
        Hexalith.Tenants.IntegrationTests.AspireTopologyBootstrapTests \
        Hexalith.Tenants.IntegrationTests.AuthenticatedRouteFixtureIsolationTests \
        Hexalith.Tenants.IntegrationTests.TenantsAspireLifecycleTests \
        Hexalith.Tenants.IntegrationTests.CatalogRedisBackendTests \
        Hexalith.Tenants.IntegrationTests.SnapshotPerformanceProgressTests \
    --minimum-expected-tests 185 \
    --report-xunit-trx-filename aspire-env.trx

# Shard 3: The 50-second API gateway total-budget timeout proof runs independently of the 31-second boundary proof.
start_shard resilience-budget \
    --filter-method \
        Hexalith.Tenants.IntegrationTests.TenantsApiGatewayResilienceTests.TotalRequestBudgetCancelsTheActualTransport \
    --minimum-expected-tests 1 \
    --report-xunit-trx-filename aspire-resilience-budget.trx

# Shard 4: Stateless in-memory CommandApiRuntimeIntegrationTests methods run concurrently within their own process.
start_shard command-api \
    --parallel all --max-threads 4 \
    --filter-class \
        Hexalith.Tenants.IntegrationTests.CommandApiRuntimeIntegrationTests \
    --minimum-expected-tests 180 \
    --report-xunit-trx-filename aspire-command-api.trx

# Shard 5: All remaining pure in-process integration tests (exact complement of cold profiles + shards 1-4).
start_shard inproc \
    --parallel collections --max-threads 2 \
    --filter-not-class \
        Hexalith.Tenants.IntegrationTests.AspireTopologyTests \
        Hexalith.Tenants.IntegrationTests.TenantsUiRouteSmokeTests \
        Hexalith.Tenants.IntegrationTests.AuthenticatedTenantsRouteTests \
        Hexalith.Tenants.IntegrationTests.AuthenticatedTenantsUiRouteTests \
        Hexalith.Tenants.IntegrationTests.SourceCatalogOwnerProfileTests \
        Hexalith.Tenants.IntegrationTests.DaprEndToEndTests \
        Hexalith.Tenants.IntegrationTests.GracefulDegradationTests \
        Hexalith.Tenants.IntegrationTests.StatelessRestartTests \
        Hexalith.Tenants.IntegrationTests.TenantOwnerSourceGatewayTests \
        Hexalith.Tenants.IntegrationTests.AspireTopologyBootstrapTests \
        Hexalith.Tenants.IntegrationTests.AuthenticatedRouteFixtureIsolationTests \
        Hexalith.Tenants.IntegrationTests.TenantsAspireLifecycleTests \
        Hexalith.Tenants.IntegrationTests.CatalogRedisBackendTests \
        Hexalith.Tenants.IntegrationTests.SnapshotPerformanceProgressTests \
        Hexalith.Tenants.IntegrationTests.CommandApiRuntimeIntegrationTests \
    --filter-not-method \
        Hexalith.Tenants.IntegrationTests.TenantsApiGatewayResilienceTests.TotalRequestBudgetCancelsTheActualTransport \
    --minimum-expected-tests 285 \
    --report-xunit-trx-filename aspire-results.trx

overall_status=0
for i in "${!shard_pids[@]}"; do
    status=0
    wait "${shard_pids[$i]}" || status=$?
    if [[ "$status" -ne 0 ]]; then
        overall_status=1
    fi
    echo "=== aspire-integration-shard: ${shard_names[$i]} (exit ${status}) ==="
    cat "${shard_logs[$i]}"
done

shard_pids=()
exit "$overall_status"
