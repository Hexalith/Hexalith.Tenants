---
title: Authorize bound bootstrap without Dapr replay
type: bugfix
ticket: 3
created: '2026-12-20'
status: built
baseline_revision: d59aff5a0b659a9f099f158961a4424114bd2752
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
  - deploy/dapr/README.md
  - deploy/source-authority-settings.example.json
  - docs/production-auth-claim-contract.md
  - docs/production-auth-readiness.md
  - _bmad-output/initiative-tenants/architecture-tenants/architecture-tenants.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** REQ-01, REQ-02, REQ-03, REQ-04, REQ-05, REQ-06, REQ-07

The deployment omits explicit bound command enrollment. Both calling sidecars can repeat an administrator command. Supply a tested, reversible qualification configuration with authenticated receiver controls and one delivery per attempted hop.

## Boundaries & Constraints

**Always** preserve Option B1 (Tenants 8.2.0, SDK 7.2.0, Gateway 7.1.0, Folders 2.7.1), default deny, ordinary commands, native reads, signed callbacks, finite timeouts, breakers, unrelated retries and local behavior. Use disposable fixtures.

**Never** change dependencies, CI, images or existing data, expose public bootstrap, fall back to direct dispatch, broaden workload access, run hosted qualification or publish the receipt. Leave artifact verification, REST reader, deployment and live proof to backlog/4–7.

## I/O & Edge-Case Matrix

| ID | Input | Expected behavior |
|---|---|---|
| REQ-01 | Matching sidecar and successful self GET /alive | Release one authorized startup dispatch |
| REQ-02 | Identity mismatch or readiness refusal | Zero commands |
| REQ-03 | Authenticated tenants, matching namespace and trust domain | Explicit POST /api/v1/commands/bound/workload admission |
| REQ-04 | Wrong caller including tenants-api, verb, assertion, channel or signed binding | No accepted command |
| REQ-05 | Signed command vs native read | Only global-administrators for commands. Both tenants and global-administrators for reads |
| REQ-06 | Success and retryable failures on each hop | One delivery per reached hop after retry window. Mutation fails |
| REQ-07 | Uncertain dispatch | Disable bootstrap before restart. Only status and membership reads with private event 2008 handles. Missing or mismatched IDs halt handoff |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Tenants/Bootstrap/TenantBootstrapAppReadiness.cs` checks metadata and self invocation before signing. Keep the existing transport and verify with TenantBootstrapAppReadinessDispatchTests.
- `tests/integration/qualify-dapr-read-retries.py` demonstrates isolated mTLS Sentry, ephemeral ports and receiver counts.
- `tests/Hexalith.Tenants.IntegrationTests/Fixtures/TenantGatewayTestHost.cs` exercises real controllers. TenantGatewayBoundWorkloadAuthority loads receiver enrollment from the deployment example.

## Tasks & Acceptance

- [x] Verify self invocation before changing `deploy/dapr/accesscontrol.tenants.yaml`. Update `deploy/dapr/accesscontrol.eventstore.yaml` for bound POST, accounting for inherited routes. Extend `tests/Hexalith.Tenants.Server.Tests/Configuration/EventPublicationConfigurationTests.cs`.
- [x] Set the command restriction in `deploy/source-authority-settings.example.json`. Bind the example in the Gateway fixture and extend `tests/Hexalith.Tenants.IntegrationTests/CommandApiRuntimeIntegrationTests.BoundWorkload.cs` with denial and signed native read controls. Verify authenticated processing.
- [x] Derive isolated caller profiles from `deploy/dapr/resiliency.yaml`. Exercise real admission and delivery in `tests/integration/qualify-dapr-bootstrap.py`, including disposable retry mutations on both hops.
- [x] Document caller selection, impact, restoration and recovery in `deploy/dapr/README.md` and `docs/production-auth-readiness.md`. Strengthen `tests/scripts/test_bootstrap_handoff.py`.

**Acceptance criteria**

- REQ-01–05 WHEN readiness and both receiver layers are exercised, each shall enforce its part of the matrix independently.
- REQ-06 WHEN the qualification policies are compared with ordinary policy, only the relevant caller's app target retry shall change.
- REQ-07 IF delivery is unresolved, recovery shall prevent another submission.

## Implementation Notes

### Local checks, 20 December 2026

**REQ-01–04.** Metadata matched and self `GET /alive` reached the receiver once with HTTP 200 under the unchanged Tenants ACL. A peer health request was denied. The hosted-service fixture independently checks one authorized dispatch and zero command effects on mismatch, refusal or cancellation.

Dapr admitted both `tenants-api` and `eventstore-admin` when a denial followed the original prefix grants. The revised ACL separates the ordinary command match from the explicit bound POST and orders the admin exception before wildcard fallbacks. With per-run app aliases, an isolated namespace, a private Sentry, `public` workload trust domain and disposable channel tokens, Dapr 1.19.1 and 1.19.3 each passed all 20 controls. Wrong namespace, trust domain, verb, callback caller, and bound POST from API, admin or UI returned 403 with zero receiver calls. Ordinary commands, API readiness and query, admin status and PUT, and the native read route succeeded.

**REQ-05.** The in-memory Gateway reads the example with ephemeral keys. The signed bootstrap and authenticated `/process` callback returned one `GlobalAdministratorSet` for the validated actor. Invalid channel, assertion, caller, binding, verb and command domain stopped before routing or storage. The production signed reader obtained matching native metadata for both enrolled domains from a substituted actor. A signed third domain failed before actor access. These tests substitute routing and persistence and do not establish durable authority.

**REQ-06.** Only `apps.eventstore.retry` on Tenants and `apps.tenants.retry` on EventStore select `noReadRetry` in their respective replacement resources. The complete resource comparison preserves 55s and 50s timeouts, breakers and all other policies. Both runtimes gave the following synthetic mTLS receiver counts after an additional four seconds.

| Trial | HTTP | Gateway calls | Processing calls | Result |
| --- | --- | --- | --- | --- |
| Success | 202 | 1 | 1 | Passed |
| Gateway failure | 503 | 1 | 0 | Passed |
| Processing failure | 503 | 1 | 1 | Passed |
| `--mutate-retries tenants` | 503 | 4 | 0 | Expected exit 1, Gateway count only |
| `--mutate-retries eventstore` | 503 | 1 | 4 | Expected exit 1, processing count only |

The mutation trials isolate the failing destination because the ordinary breaker can open after four refusals. The normal run exercises all denials. These controls cover sidecar retry behavior only.

**REQ-07.** All 24 loopback handoff checks passed after review. The curl and jq arguments exclude both handles. A 403 or 404 during membership verification requires explicit read-only resumption. The documented recovery stops on missing, malformed or mismatched handles. A simulated unresolved attempt retained its private IDs through status recovery and a scoped two-page membership read with no POST. Deployment must disable startup before restart.

**Release compatibility.** Disposable `git archive` copies used the tested deployment and fixture files over main and Tenants v8.2.0, each with its recorded Builds, Platform and EventStore sources. Restored test assets selected EventStore Client and Gateway 7.4.0 on main and 7.2.0 on v8.2.0. Comparing EventStore v7.1.0 to v7.2.0 showed no source differences in CommandsController, StreamsController, DaprInternal authentication, Authorization, the Gateway bound proof files or ServiceDefaults. The 7.1.0 image was not run.

Each copy passed all 293 planned Release tests with zero skips using the per-project commands below. Counts were 33 in `TenantBootstrapAppReadinessTests`, 21 in `TenantBootstrapAppReadinessDispatchTests`, 28 in `EventPublicationConfigurationTests` and 211 in `CommandApiRuntimeIntegrationTests`. The gitlink check passed with no reference changes.

After review, each copy passed 339 Release tests with no skips. This repeats the 293 planned tests and adds 33 `TenantBootstrapBoundCommandTests`, six `DeploymentReadinessDocumentationTests` and seven `QuickstartDocumentationTests`.

On v8.2.0 the additional eight `TenantBootstrapReadinessBudgetTests` and `TenantBootstrapHostedServiceTests.StartAsyncWithDisabledBootstrapPreservesConfiguredAdministrator` passed. Disabled startup scheduled no submission and kept the configured identity.

**Scope.** No hosted attempt, registry qualification, reader provisioning, live state or published receipt. Option B1 remains unchanged. Backlog/4–7 retain those gates.

A repeat compiler launch failed with HRESULT `0x8007000E` and one repeat Sentry startup did not reach readiness. Serialized disposable builds with bounded processor count and no MSBuild node reuse, and the Dapr harness with `GOMAXPROCS=2`, completed successfully. No check was relaxed.

## Plan Change Log

## Review Triage Log

Quick review identified one high and three medium findings. All four were corrected. No deferred findings.

| Finding | Verdict | Evidence and correction |
| --- | --- | --- |
| REQ-06 physical IDs | High, patch | The targets use literal IDs but the host accepts an override. Require matching physical IDs in preflight. |
| REQ-03–05 enrollment | Medium, patch | The native read section lists only read scopes. Distinguish the temporary command scope from standing read enrollment. |
| REQ-07 private handles | Medium, patch | The status helper included both handles in process arguments. Move them to private inputs and check the arguments in the fixture. |
| REQ-07 membership refusal | Medium, patch | The general polling helper retries 403 and 404. Require explicit recovery after a failed membership traversal. |

## Design Notes

Use app targets because the Dapr policy applies across operations to a destination. Avoid loading conflicting resources. Report local runtime evidence separately from hosted proof.

## Verification

- `run-with-temp python3 tests/integration/qualify-dapr-bootstrap.py` and separate `--mutate-retries tenants` and `--mutate-retries eventstore` runs. The environment selects 1.19.1. Repeat with `--daprd "$HOME/.dapr/bin/daprd"` for 1.19.3.
- `run-with-temp python3 -B tests/scripts/test_bootstrap_handoff.py`
- In disposable copies run `dotnet test <csproj> --configuration Release --filter-class <class> --fail-skips on` for Server.Tests readiness, dispatch, EventPublicationConfigurationTests and IntegrationTests CommandApiRuntimeIntegrationTests. Check release compatibility separately.
- `python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/story-authorize-bound-bootstrap-without-dapr-replay-plan.md`
