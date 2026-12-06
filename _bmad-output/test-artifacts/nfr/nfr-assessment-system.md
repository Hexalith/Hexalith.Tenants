---
runScope: 'system'
runKey: 'system'
workflowStatus: 'completed'
stepsCompleted: ['step-01-load-context', 'step-02-define-thresholds', 'step-03-gather-evidence', 'step-04e-aggregate-nfr', 'step-05-generate-report']
lastStep: 'step-05-generate-report'
lastSaved: '2026-12-06'
workflowType: 'testarch-nfr-assess'
inputDocuments:
  - '_bmad/config.toml'
  - '_bmad/custom/config.toml'
  - '_bmad/custom/config.user.toml'
  - '_bmad-output/initiative-tenants/initiative-tenants.md'
  - '_bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md'
  - '_bmad-output/initiative-tenants/prd-tenants-2026-06-02/addendum.md'
  - '_bmad-output/initiative-tenants/architecture-tenants/architecture-tenants.md'
  - '_bmad-output/implementation-artifacts/tests/test-summary.md'
  - '_bmad-output/test-artifacts/trace/traceability-matrix-release-v8-1-3.md'
  - '_bmad-output/initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-evidence.md'
  - '.agents/skills/bmod-tea/knowledge/adr-quality-readiness-checklist.md'
  - '.agents/skills/bmod-tea/knowledge/ci-burn-in.md'
  - '.agents/skills/bmod-tea/knowledge/test-quality.md'
  - '.agents/skills/bmod-tea/knowledge/playwright-config.md'
  - '.agents/skills/bmod-tea/knowledge/error-handling.md'
  - '.agents/skills/bmod-tea/knowledge/playwright-cli.md'
  - '_bmad-output/test-artifacts/nfr/hosted-evidence-system.md'
  - '_bmad-output/initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-decision.md'
  - '.agents/skills/bmod-tea/knowledge/nfr-criteria.md'
---

# NFR Evidence Audit — Hexalith.Tenants

**Date:** 2026-12-06  
**Scope:** System, including domain, API, UI and deployment handoff.  
**Overall status:** **FAIL** for checkout `f17defc35e4de083e655be1316a81cf2db7bc455`. Overall risk **HIGH**.

## Executive Summary

**Two PASS, eleven CONCERNS, one FAIL.** Do not qualify the audited checkout for release. All four required hosted shipping-package profiles failed at build before live test execution. The release tag `v8.1.3` is a different source revision, `793d805d7220fc0e40f8d4bedcd371bd480e9927`, and all four profiles passed there. This is a gate failure for the checkout, not a finding that the published release failed those tests. Neither run executed the dedicated audit-grid performance job. [Hosted evidence](hosted-evidence-system.md)

**Keep production runtime sign-off pending.** The handoff does not establish a deployed revision or target environment. Production identity at ingress, first enforcing-consumer recovery, and tenant-index capacity remain unverified. These are existing deployment-owner checks. [Deployment handoff](../../initiative-tenants/initiative-tenants.md#deployment-handoff)

The local trace titled `v8.1.3` maps 25/25 functional criteria to test code at the checkout SHA. That is static traceability. It does not certify the published tag, replace the failed checkout CI, or prove deployment outcomes. [Traceability matrix](../trace/traceability-matrix-release-v8-1-3.md)

## Evidence boundaries

This audit read existing sources, including historical measurement packets, hosted job metadata and published TRX/Cobertura artifacts. It did not trigger a workflow, run product tests, or probe a deployment. The PRD and its addendum supplied the declared thresholds. No system TEA test-design plan was found. Generic checklist examples do not create requirements, and no new throughput, resource, availability, error-rate, MTTR, RTO/RPO or duplication gates are implied. The readiness checklist is used for evidence quality. No separate 29-item score is inferred.

## Performance Assessment

**Domain status:** CONCERNS.

### Freshness

- **Criterion ID:** `performance-freshness`
- **Status:** PASS
- **Threshold:** Projection metadata on data and unchanged reads, unknown if unusable. Cursor pagination and conditional reads.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md`
- **Finding:** Contract tests assert authoritative projection freshness and sequence metadata, cursor pagination, no ServedAt substitution, and matching conditional reads. They also verify that missing, non-projection, or contradictory freshness metadata fails closed to unknown.
- **Evidence:** [tests/Hexalith.Tenants.Server.Tests/Queries/TenantQueryFreshnessTests.cs](../../../tests/Hexalith.Tenants.Server.Tests/Queries/TenantQueryFreshnessTests.cs)
  - **Supports:** Tests assert authoritative read-model freshness and sequence metadata, including a degenerate validator.
- **Evidence:** [tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsRestQueryClientTests.cs](../../../tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsRestQueryClientTests.cs)
  - **Supports:** Tests assert cursor pagination, no ServedAt freshness substitution and strong matching conditional reads with projection provenance.
- **Evidence:** [tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsRestQueryClientTests.cs](../../../tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsRestQueryClientTests.cs)
  - **Supports:** The direct REST test explicitly asserts that missing, non-projection and contradictory metadata fail closed to unknown.

### Warm list, detail and member target

- **Criterion ID:** `performance-warm-list-detail-and-member-target`
- **Status:** CONCERNS
- **Threshold:** UNKNOWN. About one second to interactive is proposed.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md`
- **Finding:** Warm list, detail and member target: no supplied implementation evidence.
- **Follow-up:** Agree the target and measurement protocol, then capture warm journey timings for the named candidate.

### Audit performance

- **Criterion ID:** `performance-audit-performance`
- **Status:** CONCERNS
- **Threshold:** Candidate, 500 seeded entries / 50 rows, every desktop and phone batch p75/p95 at most 2.5/4.0 s initial, 1.5/3.0 s result, 200/500 ms feedback.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/addendum.md`
- **Finding:** Historical clean revision 697cdb58 passed the corrected full 500-row audit v4 contract on a dedicated Linux runner. Worst batch p75/p95 was 594.3/849.7 ms initial, 165.3/226.6 ms result, and 84.8/100.7 ms feedback. The dedicated job was skipped on both audited checkout and published tag, so passing candidate evidence is missing.
- **Evidence:** [_bmad-output/initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-evidence.md](../../initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-evidence.md)
  - **Supports:** Historical clean revision 697cdb58 passed the corrected full 500-row audit v4 contract on a dedicated Linux runner. Worst batch p75/p95 in ms was 594.3/849.7 initial, 165.3/226.6 result and 84.8/100.7 feedback.
- **Evidence:** [_bmad-output/initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-v4-authoritative-2026-09-24/summary.json](../../initiative-tenants/tickets/epic-audit-evidence-and-corrective-recovery/evidence/story-5-1-performance-v4-authoritative-2026-09-24/summary.json)
  - **Supports:** Authoritative historical v4 reports 126 percentile groups, ten functional gates, five warmups, three 40-sample batches across viewports and no setup failures.
- **Evidence:** [_bmad-output/test-artifacts/nfr/hosted-evidence-system.md](hosted-evidence-system.md)
  - **Supports:** Dedicated performance job was skipped on both audited checkout and published tag.
- **Follow-up:** Run the approved desktop and phone audit workload against the exact release candidate and retain the percentile groups and functional gates.

### Tenant-index capacity

- **Criterion ID:** `performance-tenant-index-capacity`
- **Status:** CONCERNS
- **Threshold:** Measure representative deployed size, write contention and update latency. Numeric threshold not declared.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/addendum.md`
- **Finding:** Historical single-process fingerprint work measured 27.2 MiB after optimization and a 49.4–50.2 ms per-run median for 10k tenants and 50k memberships. It did not measure deployment write contention or end-to-end update latency. The declared criterion has no numerical cap.
- **Evidence:** [_bmad-output/initiative-tenants/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md](../../initiative-tenants/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md)
  - **Supports:** Historical single-process fingerprint work on 10k tenants and 50k memberships measured 27.2 MiB after optimization and 49.4–50.2 ms per-run median. It did not measure deployment contention or end-to-end update latency.
- **Follow-up:** Measure representative index size, write contention and end-to-end update latency on the target deployment.

## Security Assessment

**Domain status:** CONCERNS.

### Production identity

- **Criterion ID:** `security-production-identity`
- **Status:** CONCERNS
- **Threshold:** Both hosts fail closed at startup for invalid Production OIDC or shared keys. Target identity through ingress verifies HTTPS discovery, issuer, audience and key rotation.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/addendum.md`
- **Finding:** Current host validators and the earlier local OIDC verification establish fail-closed configuration controls, but do not verify deployed HTTPS discovery, issuer, audience, or key rotation through ingress.
- **Evidence:** [_bmad-output/initiative-tenants/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md](../../initiative-tenants/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md)
  - **Supports:** The November implementation verification reported 16 API configuration cases passed twice and local asymmetric OIDC on Kestrel. This is not deployed ingress or key rotation evidence.
- **Evidence:** [src/Hexalith.Tenants.Api/Services/ProductionApiAuthentication.cs](../../../src/Hexalith.Tenants.Api/Services/ProductionApiAuthentication.cs)
  - **Supports:** The public API applies the EventStore bearer contract and rejects any supported configured Production shared signing key.
- **Evidence:** [src/Hexalith.Tenants/Configuration/ValidateTenantProductionAuthenticationOptions.cs](../../../src/Hexalith.Tenants/Configuration/ValidateTenantProductionAuthenticationOptions.cs)
  - **Supports:** The domain validator requires HTTPS authority, issuer, audience and HTTPS metadata and rejects a shared signing key in Production.
- **Follow-up:** Collect redacted identity verification from the deployment owner on the actual ingress and identity configuration, including a key rotation.

### Authorization

- **Criterion ID:** `security-authorization`
- **Status:** CONCERNS
- **Threshold:** Server-enforced API, domain and query tenant authorization.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md`
- **Finding:** The checkout provides mapped authorization regression tests and an audit-query tenant boundary. The published tag passed its hosted profiles, but the checkout did not complete them and the static mapping does not establish current enforcement across all server boundaries.
- **Evidence:** [_bmad-output/test-artifacts/nfr/hosted-evidence-system.md](hosted-evidence-system.md)
  - **Supports:** All four exact-tag live profiles passed, including anonymous and authenticated UI. The corresponding checkout jobs failed during build and did not verify live behavior.
- **Evidence:** [_bmad-output/test-artifacts/trace/traceability-matrix-release-v8-1-3.md](../trace/traceability-matrix-release-v8-1-3.md)
  - **Supports:** The checkout static map found authorization regression tests across domain, API and UI, with no supplied live execution result in the trace.
- **Evidence:** [tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsRestQueryClientTests.cs](../../../tests/Hexalith.Tenants.UI.Tests/Services/Gateways/TenantsRestQueryClientTests.cs)
  - **Supports:** The tenant audit query contract rejects rows from the wrong tenant scope.
- **Follow-up:** Restore the shipping-package hosted profiles and retain results from exact-checkout positive and negative authorization cases across API, domain and query boundaries.

### Support-safety

- **Criterion ID:** `security-support-safety`
- **Status:** CONCERNS
- **Threshold:** BFF redacts receipts, previews and failures. No forbidden raw data reaches support/relevant UI surfaces.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md`
- **Finding:** Receipt component tests specify suppression of unsafe references, rendering and copy. The supplied observation does not extend to redaction in the BFF for previews and failures or across all applicable support and UI surfaces.
- **Evidence:** [tests/Hexalith.Tenants.UI.Tests/Components/AuditEvidenceReceiptTests.cs](../../../tests/Hexalith.Tenants.UI.Tests/Components/AuditEvidenceReceiptTests.cs)
  - **Supports:** Component tests omit unsafe references and block unsafe rendering and copy, including unsafe localized summaries.
- **Follow-up:** Retain current release evidence demonstrating BFF redaction of receipts, previews and failures across applicable support-facing outputs.

### Privacy

- **Criterion ID:** `security-privacy`
- **Status:** CONCERNS
- **Threshold:** No existence leak, exact display allowlist and applicable ordinal prefix gate.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md`
- **Finding:** The configuration and audit tests specify the display allowlist and prefix checks, fail-closed configuration and audit-stream isolation. Supplied evidence does not establish the broader no-existence-disclosure behavior across tenant-scoped surfaces.
- **Evidence:** [tests/Hexalith.Tenants.UI.Tests/Services/Configuration/TenantConfigurationReadPolicyTests.cs](../../../tests/Hexalith.Tenants.UI.Tests/Services/Configuration/TenantConfigurationReadPolicyTests.cs)
  - **Supports:** Tests assert exact configuration approval, literal scope/prefix, fail-closed malformed policy, and no mutation of the authorized API model.
- **Evidence:** [tests/Hexalith.Tenants.UI.Tests/Services/Gateways/AuditStreamIsolationTests.cs](../../../tests/Hexalith.Tenants.UI.Tests/Services/Gateways/AuditStreamIsolationTests.cs)
  - **Supports:** Tests assert audit retention and global proof cannot cross audit streams.
- **Follow-up:** Retain current release evidence for no existence disclosure on tenant-scoped endpoints and UI while preserving the existing display-policy checks.

## Reliability Assessment

**Domain status:** FAIL.

### Reliability & consistency

- **Criterion ID:** `reliability-reliability-consistency`
- **Status:** CONCERNS
- **Threshold:** Only matching projection confirms success. No premature success in assessed journeys, safe under repeated delivery and lag.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md`
- **Finding:** The role-change and member-removal state tests exercise projection-gated confirmation and separate audit availability, but they do not establish that the current candidate meets the journey-level requirement across repeated delivery and projection lag.
- **Evidence:** [tests/Hexalith.Tenants.UI.Tests/State/TenantChangeRoleCommandSnapshotTests.cs](../../../tests/Hexalith.Tenants.UI.Tests/State/TenantChangeRoleCommandSnapshotTests.cs)
  - **Supports:** State tests prevent SignalR and terminal non-success statuses from producing confirmed success without matching projection.
- **Evidence:** [tests/Hexalith.Tenants.UI.Tests/State/TenantRemoveMemberCommandSnapshotTests.cs](../../../tests/Hexalith.Tenants.UI.Tests/State/TenantRemoveMemberCommandSnapshotTests.cs)
  - **Supports:** State tests require projection advancement and absence, and keep audit availability separate from confirmation.
- **Follow-up:** Capture current-candidate journey results that show confirmation only after matching projection evidence under lag and repeated delivery.

### No data-store edits

- **Criterion ID:** `reliability-no-data-store-edits`
- **Status:** CONCERNS
- **Threshold:** Forward compensating commands only. Original evidence is preserved.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md`
- **Finding:** The checkout test map and correction-start regressions support forward intent and preservation of the original audit reference. The supplied observations do not verify persisted original evidence or the full write path after correction dispatch.
- **Evidence:** [_bmad-output/test-artifacts/trace/traceability-matrix-release-v8-1-3.md](../trace/traceability-matrix-release-v8-1-3.md)
  - **Supports:** The checkout static map links R24 and R25 to forward-correction and proof-state tests. It does not show production execution.
- **Evidence:** [tests/Hexalith.Tenants.UI.Tests/Components/TenantCorrectionStartPanelTests.cs](../../../tests/Hexalith.Tenants.UI.Tests/Components/TenantCorrectionStartPanelTests.cs)
  - **Supports:** Starting a tenant correction preserves safe original evidence and does not issue a command or status request until handoff.
- **Evidence:** [tests/Hexalith.Tenants.UI.Tests/State/TenantCorrectionStartIntentTests.cs](../../../tests/Hexalith.Tenants.UI.Tests/State/TenantCorrectionStartIntentTests.cs)
  - **Supports:** Correction intent preserves original audit reference and carries explicit forward intent rather than raw evidence.
- **Follow-up:** Provide current-candidate evidence of a compensating command appending a new event while preserving the original persisted event and audit evidence.

### Hosted release qualification

- **Criterion ID:** `reliability-hosted-release-qualification`
- **Status:** FAIL
- **Threshold:** All four blocking live profiles must pass on the same candidate and shipping package set.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/addendum.md`
- **Finding:** At checkout f17defc3, all four required shipping-package live profiles failed during build before test execution. The four equivalent profiles passed on published tag 793d805d, which does not qualify the checkout.
- **Evidence:** [_bmad-output/test-artifacts/nfr/hosted-evidence-system.md](hosted-evidence-system.md)
  - **Supports:** All four shipping-package live profiles failed at build before executing on checkout f17defc3. The four equivalent profiles passed on published tag 793d805d.
- **Follow-up:** Resolve the build failures and obtain all four passing hosted profiles on one candidate and its shipping package set.

### First enforcement consumer

- **Criterion ID:** `reliability-first-enforcement-consumer`
- **Status:** CONCERNS
- **Threshold:** On deployed durable shared state and authorized history, delayed removal survives restart and old-grant replay.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/addendum.md`
- **Finding:** Local regressions exercise denying on gaps, delayed revocation recovery, restart persistence and stale or unsupported history. No supplied observation verifies that the deployed consumer retains removal after restart and replay of the older grant using durable shared state and authorized history.
- **Evidence:** [tests/Hexalith.Tenants.Client.Tests/Projections/DurableTenantProjectionStoreTests.cs](../../../tests/Hexalith.Tenants.Client.Tests/Projections/DurableTenantProjectionStoreTests.cs)
  - **Supports:** Local regressions cover denying on gaps, delayed revocation recovery, restart persistence and stale/unsupported history. They do not prove deployed operation.
- **Follow-up:** Record deployed consumer results for delayed removal, restart and older-grant replay against the durable shared store and authorized history.

## Maintainability Assessment

**Domain status:** CONCERNS.

### Stable automation selector / component contract

- **Criterion ID:** `maintainability-stable-automation-selector-component-contract`
- **Status:** CONCERNS
- **Threshold:** Every interactive element and status has a stable selector or component contract, independent of row text or color.
- **Threshold Source:** `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md`
- **Finding:** The static trace and component tests verify stable test IDs across representative journeys, including membership inputs and lifecycle or audit status. They do not determine whether every interactive element and status has a stable selector or component contract.
- **Evidence:** [_bmad-output/test-artifacts/trace/traceability-matrix-release-v8-1-3.md](../trace/traceability-matrix-release-v8-1-3.md)
  - **Supports:** The checkout static map found component and browser assertions tied to named UI selectors across representative workflows. This is not a full inventory of controls or statuses.
- **Evidence:** [tests/Hexalith.Tenants.UI.Tests/Components/AddTenantMemberFlowTests.cs](../../../tests/Hexalith.Tenants.UI.Tests/Components/AddTenantMemberFlowTests.cs)
  - **Supports:** Component asserts stable test IDs for membership fields, submit, lifecycle and audit states.
- **Follow-up:** Inventory interactive elements and statuses in release routes and attest a stable selector or component contract independent of row text and color.

### Test coverage

- **Criterion ID:** `maintainability-test-coverage`
- **Status:** PASS
- **Threshold:** >80% scoped unioned line coverage. 100% named isolation and authorization branch coverage. CI aggregation must be treated separately from underlying branch results.
- **Threshold Source:** `scripts/validate-coverage.py`
- **Finding:** The underlying evidence meets both numeric thresholds. Scoped line coverage is 97.14% on the checkout and 97.13% at the tag. Reanalysis shows a complete observation at the largest reported branch denominator for every named-file source location, yielding 192/192 on both. The CI aggregate printed 192/190 and should not be used as evidence of coverage.
- **Evidence:** [_bmad-output/test-artifacts/nfr/hosted-evidence-system.md](hosted-evidence-system.md)
  - **Supports:** Checkout line coverage was 97.14% and tag coverage 97.13%. Both gates printed invalid 192/190. On reanalysis all reported source-line locations had an observation fully covering the largest reported denominator (192/192 on both).
- **Follow-up:** Correct the CI branch aggregation so the numerator and denominator stay consistent and the reported rate cannot exceed 100%.

## Recorded-Only NFR Criteria

These declarations are preserved without automated assessment and do not enter the gate.

| ID | Category | Label | Declared threshold | Threshold source | Assessment mode |
| --- | --- | --- | --- | --- | --- |
| `qos-qoe-accessibility-localization` | QoS/QoE | Accessibility & Localization | WCAG 2.1 AA baseline, 2.2 AA conditional target, with applicable keyboard, screen reader, visual modes, responsive and localization evidence. | `_bmad-output/initiative-tenants/prd-tenants-2026-06-02/prd-tenants-2026-06-02.md` §9 | RECORDED ONLY |
| `monitorability-production-operations-and-scaling-are-platform-governed` | Monitorability | Production Operations And Scaling Are Platform-Governed | External config/secrets and shared health/telemetry, with persistence outside UI host. | `_bmad-output/initiative-tenants/architecture-tenants/architecture-tenants.md` AD-14 | RECORDED ONLY |
| `deployability-interactiveserver-replica-count` | Deployability | InteractiveServer replica count | One replica until shared Data Protection, circuit routing and cursor durability are qualified. | `_bmad-output/initiative-tenants/architecture-tenants/architecture-tenants.md` AD-14 | RECORDED ONLY |

## Recommended Actions

Estimates are for collecting or repairing evidence and do not promise a fix duration before diagnosis.

| Priority and timing | Suggested owner and effort | Close when |
| --- | --- | --- |
| Critical · before qualifying a successor to v8.1.3 | Tenants engineering and Release owner · ½–1 day initial triage | Diagnose the hosted build failures, command-status/UI proof and blocking TRX failures separately, then attach four passing shipping-package profiles on the exact candidate SHA. Keep failures isolated from scope labels. |
| High · before candidate NFR sign-off | Release owner · ½ day once runner is available | Attach the approved complete audit-grid run for the exact candidate, all percentile groups and functional gates passing. Apply the documented fallback only if a valid batch fails. |
| High · before production runtime sign-off | Deployment and first enforcing-consumer owners · 1–2 days to collect once the target is available | Record target alias and exact version. Attach separate redacted evidence for production OIDC through ingress with signing-key rotation, revoked access staying denied across restart and replay, and index p95 with realistic concurrency and conflict/retry counters. Record UTC time and reviewer. |
| Medium · next CI maintenance | CI/build owner · ½–1 day | Correct the ambiguous branch denominator merge and add a focused regression. The reporter must never exceed 100% and must not hide contradictory denominators or incomplete coverage. |
| Medium · next evidence pass | Product/UX and QA · ½–1 day initial inventory | Approve or retire the proposed warm-read target, verify selectors against the interaction/status inventory, and capture projection-first journey checks with explicit assessed and unassessed counts. |

## Quick Wins

- Stamp each evidence packet and trace title with the exact source SHA and whether its findings came from static inspection, hosted execution, or a target deployment.
- Reuse the deployment handoff's three action records and existing evidence template. Capture the target identity once before the owners collect their independent observations.

## Monitoring and Fail-Fast Checks

- **Release:** Keep the existing four hosted profiles mandatory on a single shipping-package graph. Make their result and the coverage artifact directly visible to the release owner before promotion.
- **Performance:** Deployment owner records tenant-index update p95, writes, conflicts and exhausted retries in one representative window and compares them with the agreed freshness target.
- **Security and reliability:** Deployment and consumer owners retain redacted identity verification and checkpoint sequences. Preserve existing fail-closed startup and access-denial behavior, and use the read-model sequence rather than HTTP acceptance to verify an outcome.

## Evidence Gaps

The structured list covers criteria with no sufficient baseline or no supplied observation. Partially supported criteria and their remaining qualification work are detailed in the assessments and actions.

- **performance-warm-list-detail-and-member-target:** Warm list, detail and member target: declared threshold is UNKNOWN

## Findings Summary

| Domain | PASS | CONCERNS | FAIL | Status |
| --- | ---: | ---: | ---: | --- |
| Performance | 1 | 3 | 0 | CONCERNS |
| Security | 0 | 4 | 0 | CONCERNS |
| Reliability | 0 | 3 | 1 | FAIL |
| Maintainability | 1 | 1 | 0 | CONCERNS |
| **Total** | **2** | **11** | **1** | **FAIL** |

No compliance certification is asserted. The legacy checklist keys in the gate use `N/A` where no checklist-category decision was made. Only the four `audited_domains` govern this result.

## Gate YAML Snippet

```yaml
nfr_assessment:
  date: '2026-12-06'
  run_scope: system
  run_key: system
  source_sha: f17defc35e4de083e655be1316a81cf2db7bc455
  published_release_ref: v8.1.3
  published_release_sha: 793d805d7220fc0e40f8d4bedcd371bd480e9927
  feature_name: Hexalith.Tenants
  categories:
    testability_automation: CONCERNS
    test_data_strategy: 'N/A'
    scalability_availability: 'N/A'
    disaster_recovery: 'N/A'
    security: CONCERNS
    monitorability: 'N/A'
    qos_qoe: CONCERNS
    deployability: 'N/A'
  audited_domains:
    security: CONCERNS
    performance: CONCERNS
    reliability: FAIL
    maintainability: CONCERNS
  overall_status: FAIL
  overall_risk: HIGH
  critical_issues: 1
  high_priority_issues: 2
  medium_priority_issues: 2
  concerns: 11
  blockers: true
  quick_wins: 2
  evidence_gaps: 1
  recommendations:
    - Restore all four required hosted profiles on a single exact candidate SHA.
    - Run the approved dedicated audit-grid workload for that candidate.
    - Keep runtime sign-off pending the three deployment-owner checks.
```

## Sign-Off

**Checkout release qualification blocked. Published v8.1.3 is not invalidated by that failure. Deployment runtime sign-off remains pending.** Re-run `bmad-tea-nfr` on the next qualified candidate. Use `bmad-tea-trace` for the acceptance-criteria release gate after the NFR blocker is cleared.
