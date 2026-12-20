---
id: 3
type: story
title: Authorize bound bootstrap without Dapr replay
baseline_commit: d59aff5a0b659a9f099f158961a4424114bd2752
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
  - deploy/dapr/README.md
  - deploy/source-authority-settings.example.json
  - docs/production-auth-claim-contract.md
  - docs/production-auth-readiness.md
after: []
refined: true
hitl: false
risk: high
---

# Authorize bound bootstrap without Dapr replay

## Description

Tenants supplies a tested Dapr configuration for a single internal bootstrap delivery. Operations can apply it in the [isolated deployment](story-prepare-the-isolated-delegated-bootstrap-deployment.md) without rebuilding any Option B1 image.

## Requirements

- **REQ-01** WHEN the expected Tenants sidecar passes self-invoked `GET /alive`, the readiness check shall release an otherwise authorized bootstrap attempt.
- **REQ-02** IF readiness fails, THEN the bootstrap client shall send zero commands.
- **REQ-03** WHEN authenticated `tenants` submits `POST /api/v1/commands/bound/workload`, the EventStore receiver policy shall explicitly admit that route.
- **REQ-04** IF the caller, verb, channel, assertion or signed binding fails validation, THEN the receiving system shall refuse bootstrap before command execution.
- **REQ-05** WHEN operators select bound bootstrap, the Gateway configuration shall restrict the `tenants` command domain to `global-administrators`.
- **REQ-06** WHEN the qualification profile handles bootstrap traffic, each calling sidecar shall perform zero retries on its command hop.
- **REQ-07** IF delivery remains uncertain, THEN the recovery procedure shall restrict operators to read-only checks with the original attempt identifiers.

## Invariants & Boundaries

Keep receiver ACLs deny-by-default. Preserve ordinary command and native read access, signed callbacks, finite timeouts, circuit breakers, unrelated retries and existing local behavior. No public bootstrap, direct fallback, wider workload permissions, new images, dependency changes or CI edits. Local tests use disposable fixtures without registry credentials or a hosted store.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01–02 | Matching sidecar with healthy self-probe, then identity mismatch or refused readiness | Exercise the actual readiness path. Only the healthy case dispatches. Check effective policy before adding any self permission. |
| REQ-03–05 | Production receiver ACL, matching trust domain and namespace, separate delegated human and `tenants` workload proofs | Test explicit bound POST admission and authenticated callback. Check `Authentication:BoundCommand:AllowedDomains:tenants=global-administrators` separately from `Authentication:BoundStreamRead:AllowedDomains:tenants=tenants,global-administrators`. |
| REQ-04–05 | Wrong caller including `tenants-api`, verb, domain, signature or channel | Confirm zero accepted bootstrap commands. Check effective route matching, including inherited command prefixes. Test Gateway enforcement separately from Dapr admission. |
| REQ-06 | Isolated sidecars with instrumented receivers. Return success, then inject a retryable failure or lost response in separate synthetic trials | Count one delivery per attempted hop, including Tenants → Gateway and Gateway → Tenants processing when reached. Verify no second POST after the retry window. Changing the disposable policy to replay must fail the count check. |
| REQ-07 | Simulate uncertain delivery with event 2008 handles | Retain the original message and correlation IDs privately. Disable bootstrap before restart. Verify only status and membership reads occur, with no second submission. Missing or mismatched handles stop handoff. |
| REQ-06 | Compare ordinary and qualification settings | Retain route and resiliency regression tests. Document the effective caller bindings, affected traffic and how to restore ordinary policy with bootstrap disabled. |

Verify: Run the local route and delivery tests with the deployment templates. Report the Dapr runtime, caller policies, receiver counts and denial outcomes. A buffered request and one client send alone cannot prove single delivery. Reserve live verification for Operations.

## References

- Contract — [backlog/1, REQ-04–06](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#verification)
- Findings — [Local preflight and retry risk](story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md#implementation-notes)
- Deployment — [Production mode](../../deploy/dapr/README.md#production-mode) and [authority example](../../deploy/source-authority-settings.example.json)
- Identity — [Canonical bootstrap](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract) and [read-only recovery](../../docs/production-auth-readiness.md#explicit-bootstrap-recovery)

## Notes

Decision: 2026-12-20 — First approved Tenants implementation story. The current example omits command enrollment and both app targets specify three retries. Verify the effective configuration without assuming path-specific retry support. A platform limitation blocks handoff and goes to the owning team.

High risk because replay can repeat an administrator command. Also verify the authenticated native stream read still succeeds after the policy change.
