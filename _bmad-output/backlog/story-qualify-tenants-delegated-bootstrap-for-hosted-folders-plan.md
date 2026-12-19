---
title: "Qualify Tenants delegated bootstrap for hosted Folders"
type: chore
ticket: 1
created: '2026-12-19'
status: built
baseline_revision: bf2ff9392324154ba14836f32cb1315bcc7d8563
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - docs/production-auth-claim-contract.md
  - docs/production-auth-readiness.md
  - docs/quickstart.md
  - _bmad-output/initiative-tenants/architecture-tenants/architecture-tenants.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** REQ-01, REQ-02, REQ-03, REQ-04, REQ-05, REQ-06

**Decision, 2026-12-19** — Run local isolated diagnostics only for [Option B1](https://github.com/Hexalith/Hexalith.EventStore/issues/455#issuecomment-7873118445). Compare Tenants 8.2.0, EventStore SDK 7.2.0, Gateway 7.1.0 and Folders 2.7.1. Keep hosted qualification, the #455 receipt, Folders 5.13 and McpCli 6.1 pending.

## Boundaries & Constraints

**Always** distinguish cached, simulated and live evidence. Live checks require verified artifacts, a fresh store, authenticated Dapr channels, signed callbacks and enrolled test identities. Use EventStore commands only.

**Never** change product code, dependencies, CI, existing state or authorization rules. No bootstrap retries or public bootstrap. Omit credentials, identifiers, raw metadata and cursors.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|---|---|---|---|---|
| REQ-01 | Provenance | CI and release | Both green on the same revision containing both fixes | Hold on drift |
| REQ-02 | Isolated restore | Published packages | Contracts and Server versions, archive SHA-256 and nuspec commits match the receipt | Reject substitutions |
| REQ-03 | Digest pulls | Five Linux amd64 children | Each digest, source, version and revision matches | Stop before startup |
| REQ-04 | Both bootstrap flags enabled | Validated sub equals configured ID and target, boolean global_admin true, global-administrators:bootstrap | One internal BootstrapGlobalAdmin at platform:global-administrators, terminal Completed matching both IDs | Recover read-only |
| REQ-05 | Invalid submission | Actor mismatch, string flag, invalid command binding, unconfirmed global authority or unauthenticated callback | Each refused with unchanged durable state | Investigate any delta |
| REQ-04–06 | Invalid read | Missing or wrong purpose, unavailable authority, stale, degraded or mixed-version pages | No handoff even after acceptance or prior bootstrap | Preserve original IDs |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Tenants/Bootstrap/TenantBootstrapHostedService.cs` emits event 2008. `TenantBootstrapBoundCommand` uses POST `/api/v1/commands/bound/workload`, absent from `deploy/dapr/accesscontrol.eventstore.yaml`.
- `src/Hexalith.Tenants/Authorization/TenantsGlobalAdministratorAuthority.cs` verifies replay and final proof. See `tests/Hexalith.Tenants.IntegrationTests/AuthenticatedTenantsRouteTests.cs` for comparison logic.
- `docs/quickstart.md` provides `resume_bootstrap` and `has_admin_membership`. The REST reader requires a separate host.

## Tasks & Acceptance

- [x] Compare published packages and available images to the [story table](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision). Check the REST reader and bound route before live startup. Continue independent tests if blocked.
- [ ] Exercise the matrix. For live checks, compare `deploy/source-authority-settings.example.json` with effective settings. Verify the separate tenants assertion for eventstore:command-submit, exact signed command restricted to global-administrators, authenticated callback and terminal status.
- [ ] Follow `docs/production-auth-readiness.md` for read-only recovery with original IDs. Check paired RSA keys, caller tenants, eventstore:stream-read, domains limited to tenants and global-administrators, scope, bound-stream-read purpose and freshness.
- [ ] Compare durable state before and after each denied submission. Follow `docs/quickstart.md` to establish a second administrator and independent tenant membership before removing the original administrator. Verify the committed removal.
- [x] Record UTC time, redacted comparisons, failures and unrun checks in this plan. Reserve hosted run links, reviewer and publication for hosted verification.

**Acceptance criteria**

- REQ-04 WHEN bootstrap completes, replay shall confirm membership and match final metadata for incarnation, head and prefix at an equal or later observation.
- REQ-04 BEFORE tenant creation, two independent GETs to `/api/global-administrators` with global-administrators:read and platform:global-administrators scope shall confirm the subject on current, non-degraded pages sharing one version per read.
- REQ-05 WHEN removal is verified, the next global-only request shall be denied.
- REQ-04 WHEN the removed subject reads its tenant, independent membership shall still allow detail access.
- REQ-06 WHEN local checks end, every case shall have an outcome or explicit blocker. Qualification remains withheld even if all local checks pass.

## Implementation Notes

### Local diagnostics, 2026-12-19, 21:10–21:22 UTC

**REQ-06 — Qualification withheld.** The local diagnostic run is complete. Unchecked tasks below the code map retain their live requirements. Preflight stopped before live startup. No workload was deployed, no store was opened and no bootstrap was submitted. No live event 2008 handles exist for recovery. Hosted qualification, the #455 proof receipt, Folders 5.13 and McpCli 6.1 remain pending.

| Requirement | Local comparison with the release decision |
|---|---|
| REQ-01 | GitHub reported successful push CI and dispatched Release for the exact Tenants v8.2.0 tag revision. Both the SDK issuer and bootstrap fixes are ancestors. Gateway v7.1.0 and SDK v7.2.0 have no source differences in the two bound proof files, Authorization or ServiceDefaults. |
| REQ-02 | A new net11.0 consumer restored exact Contracts and Server 8.2.0 from NuGet.org with empty package and HTTP caches. Both archive SHA-256 values, package names, versions and embedded nuspec commits matched. All five resolved EventStore packages were 7.2.0. Separate downloads of Folders and Folders.Contracts 2.7.1 matched their release revision and direct EventStore 7.1.0 dependencies. |
| REQ-03 | All five fresh digest pulls failed. Registry manifest reads returned `authentication required`. Docker cache inspection matched Linux amd64, full child digest, source, version and revision for Tenants 8.2.0 and Folders 2.7.1 server, UI and workers. Gateway 7.1.0 was absent. No other version was substituted. |

The approved set lacks the separate `tenants-api` reader and the local cache has no 8.2.0 reader. The release EventStore receiver ACL permits stream reads but omits POST `/api/v1/commands/bound/workload` for `tenants` under default deny. Gateway 7.1.0 checks `Authentication:BoundCommand:AllowedDomains:tenants`. The development catalog sets it to `global-administrators`, but the source-authority example supplies only the read domains `tenants,global-administrators`. No effective deployment settings, fresh store, enrolled identities, paired deployment keys, authenticated Dapr channels or signed callback profile were verified.

The release template `deploy/dapr/resiliency.yaml` assigns both EventStore and Tenants `defaultRetry` with three retries. The bound client buffers the body for replay. Check the effective sidecar policy and count deliveries at the receiver before claiming single delivery. One client send alone cannot establish that.

### Simulated checks and remaining live evidence

| Case | Local result | Blocked by preflight |
|---|---|---|
| REQ-04 delegated bootstrap | The bound request fixture verified the authenticated subject, configured target, boolean administrator claim, bootstrap permission, platform scope, exact RSA binding and separate `tenants` assertion for `eventstore:command-submit`. | Both flags enabled together in a fresh deployment, exactly one internal dispatch, receiver domain restriction, authenticated callback and terminal `Completed` matching both original IDs. |
| REQ-04 native authority | The transport fixture verified a paired RSA proof, caller and `eventstore:stream-read` request with a substitute issuer. Replay tests accepted matching source evidence and refused unavailable or changed evidence. The SDK refused signed missing and wrong purposes and invalid lifetimes. | Verify deployed enrollment, exact scope, two-domain limit and fresh `bound-stream-read` proof. Confirm membership and match incarnation, head and prefix at an equal or later final observation. |
| REQ-04–06 read-only recovery | With synthetic event handles, `resume_bootstrap` and an independent `has_admin_membership` each completed a scoped two-page read on current, consistent evidence. Stale, degraded, mixed-version and absent membership each blocked handoff after simulated completion. Rejected status and mismatched message or correlation also blocked recovery. Original handles were retained without resubmission. | Two independent authorized GET traversals of `/api/global-administrators` with `global-administrators:read` and `platform:global-administrators` before tenant creation. |
| REQ-05 denied submissions | Mismatched actor, string administrator flag and incorrect payload or principal binding failed validation. Unconfirmed global authority did not grant access. In-memory HTTP returned 401 for a projection callback with channel and caller headers alone and accepted the authenticated control. | No durable before/after comparison for any of the five cases. Aggregate rejection events can persist even when membership stays unchanged. |
| REQ-04–05 removal | Separate aggregate and query fixtures denied subsequent administrator management and a global-only read despite stale grants. Independent tenant ownership preserved detail access. | No second administrator grant, tenant creation or independent membership enrollment, committed original-administrator removal, next global-only denial or authorized detail read on the live cohort. |

### Additional checks after review

The hosted service transport test enabled the bound workload with bootstrap enabled by default. It verified one client send and the receipt phase against simulated responses. In the 7.2.0 Gateway test host, a matching delegated request produced one `GlobalAdministratorSet` from the empty aggregate. The fixture substituted the status store, so its completion response cannot prove persistence.

Nine invalid bound requests returned 401 or 403 without calling the substituted router, status store or archive. Anonymous and forged `/process` callbacks returned 401. The signed workload control returned 200 with a `TenantCreated` result. After simulated removal, the command and query paths denied global access despite the retained granting projection. A separate owner fixture allowed detail and user queries with global authority unavailable.

## Plan Change Log

## Review Triage Log

Quick review raised three medium findings and one low finding about the diagnostic evidence. No product changes were requested.

| Finding | Verdict | Resolution |
|---|---|---|
| Dapr retries | Medium | Recorded the deployment policy and retained receiver delivery count as an open live check. |
| Bound startup | Medium | The direct-client tests leave the bound flag unset. Ran the bound transport cases separately. |
| Callback | Medium | The projection test exercises `/project`. Ran the separate `/process` and bound receiver tests. |
| Gitlink validation | Low | Separated the working-tree command from the release checkout commands. The tagged plan lacks a baseline. |

## Design Notes

Separate negative fixtures from the one successful bootstrap. Aggregate rejections can persist events. A 202, duplicate rejection or cold-start 500 cannot establish success.

## Verification

Run tests with the Tenants 8.2.0 release source and its SDK 7.2.0 pins under `$TMPDIR` via `run-with-temp`.

- `python3 -B tests/scripts/test_bootstrap_handoff.py`
- `dotnet test tests/Hexalith.Tenants.Server.Tests/Hexalith.Tenants.Server.Tests.csproj --configuration Release --filter-class Hexalith.Tenants.Server.Tests.Bootstrap.TenantBootstrapBoundCommandTests --fail-skips on`
- Repeat for `Hexalith.Tenants.Server.Tests.Authorization.TenantsGlobalAdministratorAuthorityTests` and `Hexalith.Tenants.Server.Tests.Aggregates.GlobalAdministratorsAggregateTests`.

Run the plan check from the current Tenants working tree.

- `python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md`

All disposable runs used `run-with-temp` and the tagged source with its recorded Builds catalog. The test assets resolved EventStore 7.2.0. The Python suite passed 22 tests. The three Release classes above passed 33, 25 and 22 tests respectively, with zero skips.

Additional Release classes passed with zero skips. `TenantOwnerSourceTargetTests` passed 4, `TenantsGlobalAdministratorVerifierTests` 16, `TenantQueryHandlerGlobalAdminClaimTests` 32, `DomainServiceEndpointsTests` 5 and the pinned SDK's `BoundProofDomainSeparationTests` 15. Six additional loopback cases using the Python fixture checked two independent reads, stale, degraded, mixed-version, missing membership and rejection. All passed. These checks used synthetic data only.

At 21:16 UTC an independent disposable run repeated all 102 planned tests and confirmed EventStore SDK 7.2.0 in the restored assets. All passed. The same Release command with `--filter-class Hexalith.Tenants.Server.Tests.Bootstrap.TenantBootstrapHostedServiceTests` passed another 205 cases with zero skips, including single-attempt dispatch and ambiguous delivery logging.

The two additional release-source runs passed with zero skips.

- `dotnet test tests/Hexalith.Tenants.Server.Tests/Hexalith.Tenants.Server.Tests.csproj --configuration Release --filter-class Hexalith.Tenants.Server.Tests.Bootstrap.TenantBootstrapCommandTransportTests --fail-skips on` passed 43 tests.
- `dotnet test tests/Hexalith.Tenants.IntegrationTests/Hexalith.Tenants.IntegrationTests.csproj --configuration Release --filter-class Hexalith.Tenants.IntegrationTests.CommandApiRuntimeIntegrationTests --fail-skips on` passed 204 tests.

**Total** — 626 passing tests plus six recovery simulations, excluding repeat runs.

The registry check used `skopeo copy --preserve-digests "docker://$child" "dir:$TMPDIR/$name"` and `skopeo inspect --raw "docker://$child"` for each story child. Neither supplied fresh image evidence. The plan gitlink check passed with the previously declared EventStore change.

## File List

- `_bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md` (diagnostic record only)
- `references/Hexalith.EventStore`

## Completion Notes List

External change on main in 64ce0b4e19e4f89099aad36d5600b0d7fe25bdc9 aligning the host to 7.4.0. Preserve it outside the diagnostic copy. The original ticket now reports ten undeclared changes.
