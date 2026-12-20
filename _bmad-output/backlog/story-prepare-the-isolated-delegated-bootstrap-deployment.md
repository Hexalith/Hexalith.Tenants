---
id: 6
type: story
title: Prepare the isolated delegated bootstrap deployment
baseline_commit: d59aff5a0b659a9f099f158961a4424114bd2752
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md
  - deploy/dapr/README.md
  - deploy/source-authority-settings.example.json
  - docs/production-auth-claim-contract.md
  - docs/production-auth-readiness.md
after: [3, 4, 5]
refined: false
hitl: true
risk: high
---

# Prepare the isolated delegated bootstrap deployment

## Description

Hosted Operations and identity administrators combine the [tested Dapr policy](story-authorize-bound-bootstrap-without-dapr-replay.md), [verified artifacts](story-verify-option-b1-artifacts-in-the-hosted-lane.md) and [approved REST reader](story-supply-the-matching-tenants-rest-reader.md) in a fresh lane. They hand off a deployment with bootstrap disabled to the [proof operator](story-prove-hosted-delegated-authority-and-record-the-receipt.md).

## Requirements

- **REQ-01** WHEN provisioning the isolated lane, Operations shall verify every selected artifact against its approved immutable reference.
- **REQ-02** WHILE preparing the fresh store, Operations shall keep automatic bootstrap disabled.
- **REQ-03** WHEN enrolling the delegated subject, Identity Operations shall validate the human credential against the configured bootstrap target.
- **REQ-04** WHEN enrolling workloads, Identity Operations shall separate command submission from native stream-read authority.
- **REQ-05** BEFORE enabling bootstrap, Operations shall verify effective channel authentication and delivery policies on the deployed sidecars.
- **REQ-06** IF any preflight check lacks evidence, THEN Operations shall withhold the execution handoff.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01–02 | Three prerequisite receipts, isolated network, fresh dedicated store and disposable negative fixtures | Match runtime artifacts including the separately retrieved reader. Confirm empty bootstrap history, no startup dispatch, one controlled submitter and no automatic restart with bootstrap enabled. Never reset shared state. |
| REQ-03 | Trusted issuer, audience, endpoint and lifetime, secret-provider credentials | Validated `sub` equals `Tenants:BootstrapGlobalAdminUserId` and command target. Check JSON boolean `global_admin=true` and `global-administrators:bootstrap`. Provision the scoped reader, second administrator candidate and independent tenant permission fixture. |
| REQ-04 | Workload `tenants`, audience `eventstore`, paired RSA keys | Verify separate `eventstore:command-submit` and `eventstore:stream-read` assertions, exact proof bindings, command domain only `global-administrators` and read domains only `tenants,global-administrators`. |
| REQ-05–06 | Effective configuration, read-only readiness and synthetic transport controls away from the fresh store | Check actual app IDs, mTLS identity, namespace, receiver ACLs, application-channel authentication, signed callbacks, self-probe, REST reachability and no replay on either hop. Confirm receiver counting and private event 2008 capture are available. |

Verify: Confirm that the scoped GET reaches the reader but cannot return administrator data before bootstrap. Distinguish an authorization refusal from a missing route or unavailable service. Record a redacted preflight run link, UTC time, reviewer, Dapr versions and comparison outcomes. Check zero bootstrap submissions before releasing the lane. Reserve both enabled flags and the sole live attempt for the proof operator.

## References

- Inputs — [backlog/1, verification matrix](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#verification) and [unverified deployment settings](story-qualify-tenants-delegated-bootstrap-for-hosted-folders-plan.md#implementation-notes)
- Deployment — [Production mode](../../deploy/dapr/README.md#production-mode) and [authority settings](../../deploy/source-authority-settings.example.json)
- Identity — [Canonical claims](../../docs/production-auth-claim-contract.md#current-7x-canonical-scope-contract) and [bootstrap credential](../../docs/production-auth-readiness.md#global-administrator-bootstrap-credential)

## Notes

High risk because startup can persist administrator authority. Independently confirm the negative fixtures cannot write to the proof store. Board status alone never replaces prerequisite receipts.
