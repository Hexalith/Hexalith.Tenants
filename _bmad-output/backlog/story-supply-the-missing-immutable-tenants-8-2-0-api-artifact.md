---
id: 8
type: story
title: Supply the missing immutable Tenants 8.2.0 API artifact
baseline_commit: fb0ceac85eeb8e5409f522e71731383759afa5f2
context:
  - _bmad-output/backlog/story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md
  - _bmad-output/backlog/story-supply-the-matching-tenants-rest-reader.md
  - _bmad-output/backlog/story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md
after: []
refined: true
hitl: true
risk: high
---

# Supply the missing immutable Tenants 8.2.0 API artifact

## Description

Tenants Release recovers an existing immutable OCI reader and supplies verified build evidence to [Backlog/5, REST reader verification](story-supply-the-matching-tenants-rest-reader.md). If the reader is missing, build and publication require separate human approvals.

## Execution plan

**27 December 2026 · Platform 4.42 policy proposal accepted in both roles.** Backlog/8 remains blocked. The same person, acting as Administrator and Identity owner, accepted the proposed one-account AD-6 exception and the residual phishing risk of allowing Microsoft Authenticator TOTP alongside a Dashlane passkey. Technical evidence and formal adoption remain outstanding. Standing AD-6 still applies. The [earlier approval](#administrator-approval-request) covered phishing-resistant MFA. Its window request does not apply to this revision. Platform 4.34 check 3 remains failed. Keep the publisher disabled and the build request withheld. [Registry Operations 2B](#registry-operations) remains an independent records review.

### Earlier phishing-resistant MFA scope

**27 December 2026 — Backlog/8 remains blocked. Keep `hexalith-tenants-api-backfill` disabled and withhold the build request.** The requester [approved the Administrator MFA change](#administrator-approval-request). Execution remains on hold. The Platform Administrator and Identity owner must decide whether the safeguards support a specific UTC change window. [Registry Operations continues its independent records review](#registry-operations).

### Platform Story 4.34 reconciliation

The [signed Administrator response recorded by Tenants](#signed-administrator-response) resolves the December 25 route dispute. Tenants records SSH verification for private SHA-256 prefix `fb0661dd6d3e875c`. The owner exception covers the evidence only. [Platform’s pinned inventory](https://github.com/Hexalith/Hexalith.Platform/blob/986d16de32d20ddb5dcbc1fcad599fdcd11749cd/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/tickets/story-inventory-the-existing-keycloak-server-for-staging.md#after-a-route-match) and [blocked result](https://github.com/Hexalith/Hexalith.Platform/blob/986d16de32d20ddb5dcbc1fcad599fdcd11749cd/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/tickets/story-inventory-the-existing-keycloak-server-for-staging-result.md) at `986d16de` still show checks 3 and 4 open. The table records the difference for Platform to reconcile privately.

| Check | Finding for the signed observation | What Platform still needs |
| --- | --- | --- |
| 1 · Private HTTPS | **Pass.** The Administrator accepted the [December 26 closeout at 20:33:32 UTC](https://github.com/Hexalith/Hexalith.Platform/blob/986d16de32d20ddb5dcbc1fcad599fdcd11749cd/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/staging-sequence.md#sole-contributor-review) and route continuity. | Retain the accepted scope. The proposed staging issuer and current replica identities remain separate checks. No route redeployment requested. |
| 2 · TLS trust | **Pass.** The [saved private hostname, validity and chain checks](https://github.com/Hexalith/Hexalith.Platform/blob/986d16de32d20ddb5dcbc1fcad599fdcd11749cd/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/staging-sequence.md#access-checks-after-closeout) against the approved root supersede the December 25 failures. | Reuse only within the recorded scope and validity. |
| 3 · Phishing-resistant MFA | **Fail.** Platform records possible use of a Dashlane passkey or Microsoft Authenticator code. The signed finding for this `master` flow and Administrator account shows password and TOTP only, with no WebAuthn credential. | Require a successful, policy-qualified factor bound to the human’s actual Keycloak admin session. Enrollment alone, a different sign-in or a [manually entered code](https://pages.nist.gov/800-63-4/sp800-63b.html) cannot pass. |
| 4 · Exact realm name | **Pass in the signed reply.** Authenticated `GET /admin/realms/hexalith-staging` returned 404 with a successful same-session `master` read. This supports the December 25 full-visibility absence attestation, including disabled realms. | Attach the existing receipt privately and [match reader, target, time, visibility and continuity](https://github.com/Hexalith/Hexalith.Platform/blob/986d16de32d20ddb5dcbc1fcad599fdcd11749cd/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/staging-sequence.md#how-to-classify-the-private-reply). Exclude routing and permission masking. Hold as unconfirmed if any comparison fails. No repeat lookup now. |

**Inventory remains on HOLD.** The reply expires on 2027-01-03 or earlier on any route, certificate, flow or image change. The proposed flow change itself invalidates reuse. Require fresh, aligned evidence for all four checks after a change. Any new sign-in, read or inventory refresh outside an explicitly approved scope needs its own decision. This comparison used saved records only, with zero target reads, sign-ins or changes.

### Administrator approval request

**Scope of the record below.** The approval and window decision here apply only to the earlier proposal. See the [current policy decision](#execution-plan) before considering any window.

**Approved by the requester on 27 December 2026. Execution on HOLD.** The approval covers the named human Administrator’s WebAuthn passkey enrollment on the verified private Keycloak installation, the reviewed `master` administrator browser flow change to enforce [phishing-resistant MFA](https://github.com/Hexalith/Hexalith.Platform/blob/986d16de32d20ddb5dcbc1fcad599fdcd11749cd/_bmad-output/initiative-platform/architecture-platform-2026-09-27/architecture-platform-2026-09-27.md#L140), the emergency recovery rehearsal and the verification below.

**Next human decision.** Platform Administrator and Identity owner, record a private, authenticated go or hold decision for the exact operations and UTC window in step 1. Identify any missing safeguard and its owner. No window is recorded here. The approval supplies no evidence of enrollment, recovery or a successful sign-in. Check 3 remains failed until the verification passes.

1. **Bind the decision.** Record the target and private origin, affected administrators, approved factor policy, before-state and reviewed flow change, operator, reviewer, recovery custodian, rollback owner, UTC window and expiry, permitted reads and writes, audit destination and evidence references. Require the [shared change safeguards](https://github.com/Hexalith/Hexalith.Platform/blob/986d16de32d20ddb5dcbc1fcad599fdcd11749cd/_bmad-output/backlog/story-restrict-keycloak-https-administration-to-the-main-lan.md#invariants--boundaries), including isolated rehearsal, current recovery point, verified restore, both environment locks and fencing.
2. **Prove recovery before enforcement.** Require a witnessed rehearsal with ordinary administrator sign-in unavailable. Demonstrate independent break-glass access, sealed custody, alert on use, audit capture, restoration of normal access and withdrawal or resealing of emergency access. Record the outcome and approved rollback procedure. Hold before enforcement if any step is unproven.
3. **Confirm enrollment before switching flows.** Limit enrollment to the named human and approved private origin. Require proof the passkey works with user verification before making it mandatory. Preserve an independent recovery path throughout. No standing password or TOTP fallback for administration.
4. **Prove enforcement within the approved window.** Require a fresh private admin sign-in using the passkey under the changed flow. Bind the successful method, policy classification, human, installation and UTC time to the same session via a redacted audit reference. Verify that both the console and API deny administration in two cases — a password and TOTP without the required factor, and a caller without admin rights. Compare unrelated application sign-in, issuers and independent recovery with the [protected baseline](https://github.com/Hexalith/Hexalith.Platform/blob/986d16de32d20ddb5dcbc1fcad599fdcd11749cd/_bmad-output/backlog/story-restrict-keycloak-https-administration-to-the-main-lan.md#verification).
5. **Stop and report.** On drift, expiry, lockout, unexpected access, failed recovery or missing proof, stop, use only approved containment or rollback and return HOLD. Report the decision, reviewer, UTC, validity, drift, read/change ledger, test results and recovery references [privately to Story 4.34](https://github.com/Hexalith/Hexalith.Platform/blob/986d16de32d20ddb5dcbc1fcad599fdcd11749cd/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/tickets/story-inventory-the-existing-keycloak-server-for-staging.md#private-reply). Keep credentials, private endpoints, identifiers, session details and raw evidence outside Git. The Administrator decides acceptance and residual risk. This request excludes realm lookup or creation, Zot changes or tests, publisher access and all Tenants operations.

### API artifact status

**Current API tag presence is unconfirmed.** The [last authenticated pull-only check](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/51584154792/job/159433276906) found `registry.hexalith.com/tenants-api:8.2.0` absent at 12:23:05 UTC on 2026-12-24. The [operator handoff](#registry-activation-order) also reports a manifest 404, but that identity does not satisfy REQ-01. At 13:17:21 UTC the restricted module profile received HTTP 403 (resource inaccessible) for `gh workflow run check-tenants-api-tag.yml --repo Hexalith/Hexalith.CiCd --ref main`. No new run started. No credentials were switched.

**Hosting confirmed.** The corrected Zot server is stored in the Hexalith Platform registry at `registry.hexalith.com/infrastructure/zot:2.1.20-hexalith.2`. The [verified manifest and recovery copies](#registry-evidence-and-recovery) supersede the earlier GHCR proposal and replacement build request. Keep the retired `.1` tag untouched. No GHCR account, new upload or server rebuild is needed for this path.

**Only the isolated Zot fixture has been tested.** The [latest test](#isolated-identity-evidence) reached Zot with synthetic identities. The owner decisions cover staging planning (1B) and read-only registry review (2B) only. No shared flow, staging test, live sign-in or production change is approved. Keep credentials, permissions, workflows and services unchanged.

Tenants Release confirmed no retained reader. That closes the owner search in the [historical plan](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#intent). [CiCd delivered the dedicated workflow](#current-tenants-ci). Passing CI and protection checks on the reviewed main revision remain required. Two production controls remain open.

1. **Registry Operations** must prove that the active registry preserves the first accepted manifest under concurrent writes, including mixed identities and digest aliases.
2. **Registry Operations and CiCd** must prove that the delivered backfill publisher can create only the approved tag and its OCI graph in the exact API repository. Preserve ordinary releases and pull access.

If new evidence appears, recover a proven match without writing. Stop on conflict, refusal or incomplete evidence.

### Publisher identity review

**Both assessments remain unverified.** [Platform’s independent owner decisions](https://github.com/Hexalith/Hexalith.Platform/blob/986d16de32d20ddb5dcbc1fcad599fdcd11749cd/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/staging-sequence.md#independent-owner-decisions) require separate answers. Only the dedicated local publisher may use `hexalith-tenants-api-backfill` at Zot. Administrator MFA cannot establish either verdict. Review existing controls only. Do not sign in as the publisher.

| Private reply from each owner | What to record |
| --- | --- |
| Scope | Reviewer, UTC time, environment and paths checked |
| Verdict | **Exclusive** if every path in your scope rules out other access, **conflict** if another identity can use the name or grant, **unverified** if any check is incomplete |
| Evidence | Redacted control reference, remaining gaps and who reviews subsequent changes. Exclude user lists, credentials, tokens, session records, keys and raw logs. |

Keep the grant off on any gap, disagreement or drift. Two exclusive verdicts allow review of the [activation prerequisites](#registry-activation-order) only.

#### Platform identity owner

**Can Keycloak ever authenticate another identity to Zot as `hexalith-tenants-api-backfill`?** The [Platform Administrator](https://github.com/Hexalith/Hexalith.Platform/blob/2e8a69271a1190081e199b29f4e524e7ba1e68be/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/tickets/story-close-public-admin-exposure-and-anonymous-registry-reads-plan.md#L54) owns [Keycloak policy](https://github.com/Hexalith/Hexalith.Platform/blob/2e8a69271a1190081e199b29f4e524e7ba1e68be/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/tickets/story-prepare-the-two-stream-identity-event-exporter-candidate-offline.md#L34-L41). At 16:02–16:09 UTC the authenticated review of `tache` / `zot-private` found one apparent source of `preferred_username` among 23 effective mappers, the profile username mapper. The search found no matching user or active client session. Neither the search nor the email and role restrictions prove durable exclusion.

Cite the enforced control that prevents the exact name from reaching Zot through direct login, returning single sign-on and Microsoft or Google sign-in. Account for aliases, registration, renames, imports, service identities, federation, administrative changes and mapper overrides. Confirm the checked username remains the one Zot receives. Recheck after flow or mapping changes.

#### Zot-only staging plan

**Story 4.34 — [inventory on HOLD at administrator MFA](#platform-story-434-reconciliation).** The signed absence result applies only to its observation. Recheck full visibility and the exact name immediately before any separately authorized creation. Reconcile a match against the original ownership receipt, immutable ID and protected baseline without writing. Stop on conflict or uncertainty. Keep both shared creation and Story 4.39 exporter integration on hold.

**Story 4.35 — closed handoff built, shared creation on hold.** [Platform signed off 201 disposable tests on Keycloak 26.7.4](https://github.com/Hexalith/Hexalith.Platform/blob/aa6d3a8ca12186565dcfee98aac73029769ecba8/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/tickets/story-create-a-closed-staging-realm-on-shared-keycloak-result.md#keycloak-2674-follow-up--25-december-2026). Both replicas in the December 24 inventory matched that image. The Administrator accepted automatic creation of the `hexalith-staging-realm` management client in `master` and extension of the existing `admin` composite to 20 management roles plus `impersonation`. Direct creator grants, manual master edits and automated cross-realm authority remain excluded. The Administrator confirmed backup, restore, locking and isolation readiness. No lock, execution window, shared change approval or hosted receipt follows.

| Remaining [Platform evidence](https://github.com/Hexalith/Hexalith.Platform/blob/986d16de32d20ddb5dcbc1fcad599fdcd11749cd/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/staging-sequence.md#remaining-owner-evidence) | Owner and scope |
| --- | --- |
| Routes and ownership | Network, Identity and DNS must confirm public admin and master-route closure and supply evidence mapping the private origin and proposed issuer to the same installation. For 4.34, Codex compares saved records and the Administrator decides residual risk. Preserve the separate 4.35 review requirements. Verify callback and synthetic tenant ownership separately. |
| Server and events | Keycloak, database and export owners must confirm current replica health and digests, PostgreSQL 15.15 topology, loaded provider hashes per replica, exchange policy, event storage, export and retention. Reconcile the 26.6.4 exporter fixture separately. |
| [Human handoff and change controls](https://github.com/Hexalith/Hexalith.Platform/blob/aa6d3a8ca12186565dcfee98aac73029769ecba8/docs/implementation/story-4-35-keycloak-26-7-4.md#decisions-and-prerequisites) | The Administrator, Identity and change owner must document a separately approved human rehearsal, classify the change and bind current recovery, restore, isolation, both locks, fencing, audit, custody and a UTC window to a separate execution decision. The private human bootstrap receipt remains outstanding. |

**Zot readiness remains a separate hold.** Return the inventory even if Zot evidence is incomplete. Platform owns provisioning. [The staging candidates](https://github.com/Hexalith/Hexalith.Platform/blob/aa6d3a8ca12186565dcfee98aac73029769ecba8/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/staging-sequence.md#tenants-backlog-8-zot-identity) remain unverified. The following steps describe future decisions only.

1. **Platform readiness.** First seek an existing enforced [name exclusion](#platform-identity-owner). Platform Identity and DNS must confirm the issuer, Zot endpoint, `zot-private-staging` client, exclusive `zot-staging-only` scope, TLS, exact callbacks, eligible test identities and unrelated control client. Microsoft and Google owners must confirm separate staging registrations, exact broker redirects and credential custody. Registry Operations must attest separate administration, storage, credentials, cookies and sessions, read-only synthetic repositories and no live callbacks, sync or writes. Neither live Zot instance nor the secrets test environment qualifies.
2. **Separate execution decision.** Before any test, require approval covering the exact target, operator, reviewer, custodian, rollback owner, window, baseline and recovery procedure. Review the browser check and shared [provider return flow](https://www.keycloak.org/docs/latest/server_admin/#_identity_broker_post_login_flow). The new provider denial requires both the exact effective username and a default scope exclusive to Zot. Preserve the shared profile. Never import the fixture.
3. **Acceptance.** Compare first linking, fresh and returning sessions for both providers and direct login where enabled. Verify exact-name denial, permitted ordinary and similar-name access, existing email, role, one-time password and Google restricted-client denials, and unchanged control-client behavior. Verify code redemption and final permitted and denied reads at staging Zot. A generic login failure cannot prove exclusion.
4. **Rollback and receipt.** Retire temporary access and restore the staging baseline through approved forward corrections. Never rewind the shared database. Repeat the controls and reconcile cleanup. Record reviewer, UTC time, scope, redacted comparisons and unverified cases. Stop on isolation gaps, unexpected access, changed controls, missing evidence or failed recovery. Live changes and verification of the effective exclusion require separate authority.

#### Registry Operations

**27 December · 2B records review — unverified.** Registry Operations can return its verdict now, even if the answer is incomplete. The [December 19–20 receipt](https://github.com/Hexalith/Hexalith.CiCd/blob/42c40d695232f76a1421882595e3510c04d0209b/_bmad-output/specs/spec-cicd/evidence/23/tenants-v8-2-0-release-evidence.md#L87-L98) records removal of Tenants from GitHub’s shared credential selection and separately claims removal of legacy Zot writes. GitHub selection cannot establish Zot revocation. The [December 24 inventory](https://github.com/Hexalith/Hexalith.CiCd/blob/42c40d695232f76a1421882595e3510c04d0209b/docs/tenants-api-registry-evidence.md#live-baseline) and [18:57:39–18:58:07 UTC review](#private-review-records) still show configured legacy writes. Assume those writes remain possible for planning. A separate writer alone does not demonstrate use of the reserved name or grant.

| Read-only evidence | Result |
| --- | --- |
| Deployment `61811490` and ConfigMap `61004838` | One ready stock Zot replica. The source policy digest (`8830803f…`) matches the [earlier inventory](#registry-evidence-and-recovery). The pod uses a read-only [subPath mount](https://kubernetes.io/docs/concepts/configuration/configmap/). Loaded bytes remain unverified. |
| Local account counts and configured grants | Zero entries for the reserved name, including a case-insensitive comparison. No dedicated grant or administrator role. One entry each for ordinary and legacy publishers and the reader. The policy grants both the ordinary publisher and `hexalith-legacy-publish` read, create and update on `tenants`, `tenants/**`, `tenants-api` and `tenants-api/**`. The reader has read only. |
| Other paths | No configured group or default grants and no anonymous rights on these paths. Two global administrator entries include delete rights. Secure sessions and API keys are enabled. The source policy cannot establish who holds existing access. |

**Evidence available for comparison.** The [November 16 provisioning receipt](https://github.com/Hexalith/Hexalith.CiCd/blob/42c40d695232f76a1421882595e3510c04d0209b/_bmad-output/specs/spec-cicd/evidence/23/provision-registry.json#L83-L168) records successful ordinary authentication and both tag lists under an older policy. The [December 21 recovery release](https://github.com/Hexalith/Hexalith.CiCd/blob/42c40d695232f76a1421882595e3510c04d0209b/_bmad-output/specs/spec-cicd/evidence/23/tenants-v8-2-4-release-evidence.md#package-and-image-checks) records matching tag and child-digest reads on both 8.2.4 images. The [December 24 pull-only check](#evidence-reviewed-on-2026-12-24) establishes absence at that time only. These records support historical continuity. They cannot establish current access, qualify a replacement reader or prove legacy revocation.

**Request to Registry Operations — saved records only.** Return the [private owner verdict](#publisher-identity-review) with these comparisons. Cite the [December 24 review and assessment](#private-review-records) (`019d3e237484…` and `3f18f840dc37…`) and identify any later evidence. No new login, probe, write test, grant or revocation.

1. For each of `tenants`, `tenants/**`, `tenants-api` and `tenants-api/**`, report effective legacy create and update rights as present, absent or unverified. All four remain **unverified**. Compare the mounted policy digest and loaded local bindings with the source, rollout history and removal record. If present, propose separately approved removal of only those legacy writes, preserving reads, ordinary releases and unrelated consumers. If absent, explain the discrepancy and refer the record to its owner for correction.
2. Separately establish who could exercise the proposed grant and whether the dedicated account inherits broader rights. Include active, retained and offline sessions, API keys, effective groups, administrator and inherited rights. Compare existing sign-in, pull and ordinary release evidence against the same effective policy. Record missing coverage by owner.
3. The [candidate policy](https://github.com/Hexalith/Hexalith.CiCd/blob/42c40d695232f76a1421882595e3510c04d0209b/tools/registry/tenants-api.json) moves the API descendant rule and adds root-only read/create for the dedicated identity, allowing untagged uploads and tag `8.2.0`. It removes no legacy grants. Require independent proof of the [protected OCI graph and first-write controls](#registry-activation-order). Keep clearance withheld on any gap.

#### Isolated identity evidence

**Isolated evidence only.** At 16:15 UTC the synthetic Keycloak fixture passed 9/9 cases. The exact name was denied on Zot directly and via single sign-on. Ordinary and similarly named users retained access, role denials held and the control client remained unaffected. The test stopped before code redemption and omitted live brokers and registry sessions.

**Broker review and rerun.** The 16:31 UTC operator report recorded 8/9 for the browser-only version. A fresh broker sign-in accepted the reserved name. The revised fixture keeps the browser check for returning users and adds a provider return check requiring both the Zot-only default scope and the exact username. At 16:34:36 UTC the isolated rerun passed 9/9 and matched the operator results byte for byte. The generated configuration checks confirmed scope isolation, the username mapping, both flow bindings and the original role check. The unrelated control client retained its expected behavior.

**16:43 UTC — isolated Zot checks.** The operator reports 14/14 passes twice with Keycloak 26.7.4 and the [held Zot `.2` executable](#registry-evidence-and-recovery). The reviewed result file contains one set of 14 passes. The HTTPS test included code redemption and read-only registry requests. It denied the reserved name on fresh and returning sign-in, preserved ordinary and similar-name access and retained role and second-provider denials. The unrelated client's positive check ended at the authorization callback.

**Limit.** Both broker aliases used one synthetic issuer and prelinked accounts. Empty repositories and synthetic policies cannot establish real Microsoft or Google behavior, first linking, OTP, production email policy, existing registry access or rollback. The test clears neither owner decision.

#### Publisher options for owner review

**The Zot-only exclusion is selected for staging planning only.** The [OpenID Connect uniqueness rules](https://openid.net/specs/openid-connect-core-1_0.html#ClaimStability) give no exclusivity guarantee for `preferred_username`. Every option still requires Registry Operations to account for existing access.

| Option | How it works | Benefit | Cost and stopping condition |
| --- | --- | --- | --- |
| Existing provider reservation | Show that an enforced policy prevents assignment or emission of the name on every relevant identity path, including later changes. | No new software, flow or rollout if already enforced. | Current search and email restrictions cannot prove coverage. Avoid introducing a realm-wide policy for one publisher. |
| Zot-only Keycloak exclusion | Preserve eligibility checks and use a [conditional denial](https://www.keycloak.org/docs/latest/server_admin/) for the exact effective username on this client only. | Keeps the shared profile, other clients and staged Zot image intact. The revised fixture covers synthetic broker return and single sign-on. | Require representative staging proof through the actual broker and return paths, including ordinary and similar names, role restrictions and an unrelated client. Recheck after mapping or flow changes. This cannot clear retained registry access. |
| Local authentication enforced by Zot | Require verified direct local password authentication for this principal at the registry. Deny other or unknown methods for that name. | The registry can enforce origin even if identity-provider mappings change. | Requires trusted method evidence, new server code, a new digest and repeat identity, concurrency, recovery and rollout qualification. Reserve for a demonstrated gap in the provider options. |

Keep access disabled on uncertainty. Require separate authorization before any staging change or live action. Preserve ordinary releases and reads. Do not test a production write.

#### Private review records

Keep the operator records outside Git. SHA-256 identifies each reviewed copy.

- `tenants-publisher-review-20261224T1559Z.md` — `c4ffbdae5e00cc69e54c195ed4fa26d98f36c03485d2853d78b00c8efeb0b25b`. Registry and CI observations only.
- `tenants-zot-keycloak-review-20261224T1609Z.md` — `019b4e281bcb5e82093c30ef071319643b6cc421ceadd9dd050c1341a1a85101`. This supersedes the pending login at 13:49, 15:02 and 15:59 UTC.
- `tenants-zot-identity-fixture-20261224T1615Z.zip` — `28c0651797613bd18d5c440842424654f4ae06496ebcfe3954bee6f8000b3db8`. The packaged report matches the standalone report and the result file records nine passes.
- `tenants-zot-broker-review-20261224T1631Z.zip` — `48d8cfd07932748d670226adce2ce1b0bf2ea79ad6a6321114a85ba0994c16ee`. Operator comparison and revised fixture.
- `backlog-8-zot-fixture-only-20261224T1634Z.zip` — `5fc2aaf9a69c4eb15db7060359655d0fff845522912002c08fd6e855e2fc6e6b`. Reviewed fixture, configuration checks and matching result receipt. Run `run-with-temp bash verify.sh` in the extracted directory.
- `tenants-zot-isolated-20261224T1643Z.zip` — `6de67abb67ebda43902440ae15f60ce39bedce05ea78eae656ea7c4f98479bf8`. Packaged report matches the standalone report. Reviewed the recorded results without rerunning the fixture.
- `tenants-hexalith-staging-20261224T1656Z.md` — `0e55a920ba1ede7ad4d7c9e24a8e0f399ba61354771eb43ee27c58ee2c016566`. Shared realm discovery.
- `tenants-hexalith-staging-platform-handoff.md` — `478f7afcc093f6900ffac9cf74c07b755309bc17910ea55c27b1810b1dcdfee1`. Platform owns provisioning. The current planning approval excludes staging execution.
- `tenants-8-zot-staging-plan-20261224.md` — `02ea369fa4a9aec5901dbb398c6e3bcc2f13bf230141dbcd58ebf91044c757f0`. Staging acceptance and rollback plan.
- `tenants-8-registry-review-20261224T1857Z.md` — `019d3e23748451e17e7a7189e7bae32e2d3be6a7013f34a4cc674a2f66e27f97`. Redacted observations and outstanding operator checks.
- `tenants-8-publisher-identity-review-20261224.md` — `3f18f840dc378c74da19fd686b757c30e91651f8622d70ec8eb62790e55ada7d`. Independent owner decisions outstanding.
- `platform-4-34-executed-checklist-20261224.md` — `fe4cde8bc7d910c6e7539d55096a1340bb5bbc90f109ddc2c6378f1be59f64e7`. Records review at 22:14 UTC, with separate inventory and Zot holds.
- `platform-4-34-read-scope-20261224.md` — `fa0bd6c0a1accc32a6301758456bed8ea56ae65e295e37fb4241fe9d7ccaabda`. Original scope only. [Platform's integrity review](https://github.com/Hexalith/Hexalith.Platform/blob/aa6d3a8ca12186565dcfee98aac73029769ecba8/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/staging-sequence.md#story-434-keycloak-inventory) matched this digest to the first 5,247 bytes of the updated copy. Later console notes fall outside this pin.
- `platform-4-34-kubectl-20261224T2222Z.json` — `ad9f8a5d9a5aff44e8060661f1e246b2d885814a18e223198d4401dd7fef025d`. Platform recorded 13 infrastructure reads at 22:22–22:23 UTC on December 24. Both Keycloak replicas and both database instances were ready. The HTTP loopback binding supplies no private HTTPS proof. No Keycloak request occurred.

### Registry activation order

**Future steps only.** Require separate authorization for each operational change. The 13:49 UTC self-hosted handoff (`zot-self-hosted-handoff.zip`, SHA-256 `83088c54d14a6eead7af893a773a7b5c3ad2200bf723bd6ca16915d6a8e1f0ca`) supersedes the earlier bundles. Use the [identity review](#publisher-identity-review) and [recovery results](#registry-evidence-and-recovery) for the later findings.

<details>
<summary>Historical self-hosting handoff — do not execute with the retired image</summary>

The 13:17 UTC operator handoff in `zot-self-hosted-handoff.zip` (SHA-256 `f54b80caac655d377c502d838bd85cbae362e420fc22e3a1758b8922492dffbf`) supersedes the earlier private GHCR instructions for the **registry server**. It changes nothing about the Tenants API destination. Each live change requires its own authorization.

1. **Resolve the deployment conflict.** The operator recorded a verified upload of the patched server at 13:14:25 UTC. Match the bundle’s `deployment-self-hosted.json` to the [verified manifest](#registry-evidence-and-recovery). CiCd commit `8ae5c616` still proposes GHCR and a pull Secret. Have CiCd reconcile the two patches before rollout. Do not combine them or provision the GHCR binding.
2. **Prove offline recovery.** The stock image started on `node1`. The patched image returned `ErrImageNeverPull` and its subsequent pull was denied. The default SSH login failed. After authorization, the node operator imports the verified archive into containerd’s `k8s.io` namespace under the exact self-hosted reference, retains stock and confirms the runtime sees both digests. The two workstation copies share one failure point. Verify recovery after cache loss from storage independent of the registry.
3. **Prove both images start.** From the handoff bundle run `run-with-temp python3 -I tools/registry/verify_node.py --stock` and `run-with-temp python3 -I tools/registry/verify_node.py` with the approved disposable probes. Require both expected versions under `imagePullPolicy: Never`. Stop on either failure. Archive verification and a server dry run do not prove node readiness.
</details>

1. **Reconcile delivery.** The self-hosted CiCd candidate `bef58fc34c9b3537e6a492f2ac0926d16ae949b6` includes the caller and the matching digest-pinned `deployment-self-hosted.json`. Its complete review patch has SHA-256 `71c6d61daedd29f79b2314adfdfbdf8bc115535504245bd70f2f31ed006839b2`. CiCd main at `3a4969bb` already contains the same caller render and still carries the GHCR template. Reconcile only the outstanding self-hosted changes through CiCd. Do not layer the caller patch, combine deployment paths or provision a GHCR reader.
2. **Retain independent recovery.** Keep both verified server archives and the private data backup off the node. [Offline import and isolated restore](#registry-evidence-and-recovery) passed. Require replacement-node service and authentication evidence with Zot unavailable, capacity for the measured data plus growth, a fresh node cache check and a verified recovery point under an approved write drain.
3. **Isolate the publisher name.** Require both [owner decisions](#publisher-identity-review) before activation.
4. **Protect the registry before granting access.** Reserve the principal across htpasswd and OIDC `preferred_username`, check inherited roles and test provider compatibility. Agree a maintenance window, drain writes and capture a restorable copy of storage, configuration, access bindings and Deployment under operator control. Verify access to the prior image. Require one local writer, keep-all retention, no sync or external index writes. Stop on drift. Use resource-version preconditions and Recreate with the pinned image. Keep the dedicated grant inactive until the protected image is verified. Apply only the reviewed ACL delta, replace the pod for the subPath mount and verify the actual mounted policy, image ID, readiness, OIDC, existing pulls and release paths.
5. **Isolate publication.** Add only `hexalith-tenants-api-backfill` to htpasswd and bind `HEXALITH_TENANTS_API_BACKFILL_PASSWORD` only in Tenants’ protected `hexalith-release` environment. Confirm no same-name repository or organization fallback. Keep the ordinary pair and pull account unchanged. Confirm read and create on the exact root, untagged OCI uploads and only tag `8.2.0`. Deny update, delete, other tags, descendants, domain and unrelated writes. The access policy alone cannot bind untagged uploads to one approved OCI graph. Limit the short-lived binding to the protected publish job and verify the Builds archive and graph checks. Withdraw a partial binding under the approved recovery procedure.
6. **Recheck the [CiCd delivery](#current-tenants-ci).** Match the hosted caller, both Builds pins and the unchanged ordinary release workflow to the reviewed render on the selected main revision. A missing dedicated password must stop publication. Reject the old caller and reruns. Require fresh protected-main CI, independent environment review and the checks in [Handoff](#handoff). Any changed caller requires renewed CiCd review, validation and controlled delivery.

<details>
<summary>Superseded private GHCR preparation — historical evidence only</summary>

At 13:25 UTC on December 24, the restricted module profile returned zero visible non-admin members. `gh api --paginate 'orgs/Hexalith/invitations?per_page=100' --jq '{pendingMemberInvites:([.[]|select(.role=="direct_member")]|length)}'` returned HTTP 403. Package inventory remains unverified. No reader was confirmed or invited. No profile switch occurred. At 13:26 UTC, all 11 CiCd hosting fixture tests passed, including refusal of the retired digest before external calls. Deployment `61811490` retained one ready stock replica.

Use the December 24 operator records in Hexalith.CiCd, `docs/tenants-api-registry-evidence.md` and `docs/tenants-api-backfill.md`. The hosting helper, policy patch and new caller are local candidates. Obtain separate explicit approval before each upload, credential change, deployment or other production change. No step grants approval for the next.

1. **Verify independent hosting first.** Have a Hexalith organization owner confirm private package creation, exclusive first use of `ghcr.io/hexalith/zot:2.1.20-hexalith.1` and the owner and rotation contact for a dedicated non-admin member. Stop on hidden inventory or a name conflict. The restricted profile returned HTTP 403 for package inventory and showed no eligible confirmed reader. The earlier maintainer check had package read scope only. The historical Azure registry was absent from the visible ITANEO inventory. Neither the registry being replaced nor a node cache provides independent recovery.
2. **Stage Zot only.** After authorization, use CiCd’s `tools/registry/host.py` in an approved operator terminal. Recheck the archive and cluster before using a short-lived [package writer](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-container-registry) with no repository or delete scope. Copy once with digest preservation, verify private visibility and remote bytes, then revoke the writer. On interruption inspect the remote state before any retry. Keep credentials out of evidence.
3. **Prove the node can pull.** Give the separate reader Read on this package only and only `read:packages` token scope. Create `registry-distribution/zot-ghcr-pull` once for the registry pod template, leaving the service account untouched. Verify an authenticated pull by digest on the target node with the disposable `Always` probe, no data volumes and the expected patched version. Verify recovery from an empty cache separately. On failure reconcile the Secret and leave the running service alone.
</details>

### Registry evidence and recovery

**Offline rehearsal, 14:56–14:59 UTC.** The corrected and stock archives each imported into a fresh empty containerd store with networking and pulls disabled. Both manifest and layer checks passed and both recovered executables reported the expected versions under chroot. Scheduling, snapshotter operation, full service startup and authentication on a replacement node remain open. Private record `tenants-zot-offline-recovery-20261224T1458Z.md`, SHA-256 `2ba2823a4e9b2c0e311d417efae67b2cae86052a85ad19d1852029da233b63db`.

**Data recovery verified on December 24 at 14:28 UTC.** One approved temporary pod on `node1` mounted only the registry claim read-only, without credentials or a service account token. Admission warned about UID 0. The pod dropped all capabilities. The capture ran from 14:18:08 to 14:21:30 UTC and the pod was removed at 14:21:36. The original stock pod remained ready with its December 19 start time, unchanged Deployment and policy. No ACL or credential changes occurred.

| Verification | Result |
| --- | --- |
| Private operator backup | Recovery directory `data-20261224T141539Z-n8QiXw`, archive `data.tar`, 36,256,798,720 bytes, SHA-256 `ca48943f24b001b406bd46412fbfd3dce8956aba53f87231b2bb12416fdd92b3`. Rechecked before extraction. No data copied to Git. |
| Capture consistency | Source inventories matched before and after the copy. Writers remained online. Preserve later writes and obtain a fresh recovery point at cutover. |
| Storage capacity | 36,267,685,580 unique file bytes exceed the declared 20 GiB claim. Size replacement storage for at least the measured data plus growth. Check hard-link support and space for 45,736,668,906 logical bytes if links expand. |
| Isolated restore | `run-with-temp bash rehearse.sh live-copy` exited 0. Verified 5,332 file entries, 108 directories, 26 OCI layouts and 5,275 reachable descriptors. Both stock and corrected Zot served the original `tenants:8.2.0` and both `infrastructure/zot` manifests by tag and digest. Log SHA-256 `7ddb918a81b3faadb74e2f4e32a698f3cca3942c9406fa4f69bfe0cc2fbc66f6`. |

The rehearsal used disposable storage, network-disabled containers and a test configuration. It did not validate production authentication, metadata service behavior, Kubernetes recovery or a replacement node. The archive excludes separate credential mounts and cluster resources. Keep it private and separate from the server archives. No production restore is authorized.

**Platform hosting, 2026-12-24 at 13:44–13:45 UTC.** The requester confirmed Platform hosting. A direct read of the raw `.2` manifest returned SHA-256 `be2be1bc574f9ce443c39890bdd5db6d07d01f3a01ac0db5eb3d0a981a3be8cf`. This matches the corrected archive and self-hosted Deployment patch. The single ready pod on `node1` still ran stock `95a837a0…` at Deployment resource version `61811490`. ConfigMap `61004838` remained unchanged with no dedicated grant. The hosted caller still used ordinary credentials.

| Check | Evidence |
| --- | --- |
| 13:40 UTC handoff, since revised | `zot-self-hosted-handoff.zip`, SHA-256 `be06ce8abef7787f350c7df9e5dfec45988e4dd8da358a04b65a22a426994dd2`. Its files matched the extracted bundle. |
| Server archive | `zot-v2.1.20-hexalith-a74b2264.oci.tar`, SHA-256 `078be025a439fed285a78af48fdb952e4b82abd32185f0cbd22da26cd0317314`. Verified executable, source patch label, config and 18 layers. Both source patches and the ACL match the CiCd checkout. |
| Isolated qualification | The operator recorded one HTTP 201 and seven HTTP 409 responses in each of three races, covering distinct, mixed and identical writes. Reader bytes matched each winner. Ordinary identical retries passed. |
| Recovery | The operator recorded the upload at 13:37 UTC and both offline version checks on `node1` at 13:38 UTC. Both workstation archive sets passed checksum verification. The live 20 GiB OpenEBS hostpath claim is `registry-distribution/distribution-registry-storage`. No matching Velero backup or pod volume backup was visible. Other methods remain unconfirmed. |

<details>
<summary>Earlier qualification and retirement of the first image</summary>

At 13:16 and 13:20 UTC on December 24, Codex verified one ready stock pod, Deployment `61811490` and ConfigMap `61004838` (raw SHA-256 `8830803f4ce7a06e2b4b43254c44b8f5f63b3c1b28c974fa9fa186cdbfcd128a`). The configured ordinary **and legacy** publishers retain update on both roots and descendants. This conflicts with the [earlier legacy removal receipt](https://github.com/Hexalith/Hexalith.CiCd/blob/a6f3e0f559acc1987888f54daa5d5d92659be3e6/_bmad-output/specs/spec-cicd/evidence/23/tenants-v8-2-0-release-evidence.md#L87-L98). Require Registry Operations to reconcile the effective grants. The dedicated account has no configured grant. The reader has read only and no admin role. These are control-plane observations. Mounted policy and effective publisher binding still require operator evidence.

The December 24 checks at 13:02–13:07 UTC used read-only access and local fixtures. Kubernetes reported permission to patch the Deployment and ConfigMap and create Secrets and probe pods. Those checks authorized no live pull or change.

| Check | Result |
| --- | --- |
| Restricted module profile, `gh api --paginate 'orgs/Hexalith/packages?package_type=container&per_page=100' --jq '{visible:length,zot:[.[]\|select(.name=="zot")\|{name,visibility}]}'` | HTTP 403, resource inaccessible to this token. Inventory remains unknown. No credential switch. |
| `az acr list --subscription ITANEO --query '[].{server:loginServer,provisioning:provisioningState}' -o json` | Empty list. The legacy `itaneo.azurecr.io` setting gives no current hosting authority. |
| Deployment resource version `61811490` | One ready stock pod, ReadWriteOnce hostpath volume, no explicit image pull secret on the pod template or service account. |
| Policy `61004838` | No dedicated principal. Applying the patch in memory reproduced compact sorted SHA-256 `8609da63015b37b419298d5613a45235f6c463efa93250b5be502833bceefdb8`. |
| `zot-v2.1.20-hexalith-cbb58323.oci.tar` | SHA-256 `f7d2973a66e8a9b1be3e022446edbca99a3ae2858d8aef8843d4855446ce40f4`. Config and all 18 layers verified. |
| Stock rollback archive | `zot-v2.1.20-upstream-95a837a0.oci.tar` SHA-256 `620486edea6e2080391ab51ce07f9623741051531527e7c17bef23ac5f2c4916`. Its manifest matches the live `sha256:95a837a0afacf5b7edc0c92493f04beee6891989b8d2fd50a00cf65a1e6d4fd5`. Both archives passed the handoff’s offline `--archive` checks. Neither backs up registry data. |
| Self-hosted Linux amd64 candidate | `registry.hexalith.com/infrastructure/zot@sha256:6c4cdce3cc11f4ba126fd7fbecbe866623c351fcdf7ff9853f56d3a9410d358b` |
| Earlier caller review through 13:07 UTC | Hosted `9f425f4621f29d2f166eaaac00fe392a9d0696b8` used ordinary secrets. Local candidate `c70321f07763ec0ca47cb8e3c3328113acf9d0b1` has since changed. Ordinary release blob `d2e79ae6d1dbf6e17bd0904c7c3a6391f626b2a1` matches. Render parity, actionlint, 58 renderer, nine hosting and five lookup tests passed. |

Require a redacted operator receipt binding the active digest, mounted policy, single writer, effective grants and delivered caller to the isolated results. Stock accepted eight competing writes. The qualified image accepted one and returned seven HTTP 409 responses in each dedicated and mixed race. The reader retrieved the winning bytes. Verify protection of every root API tag against replacement and tagged deletion by ordinary, legacy and admin writers. Preserve new releases, identical ordinary retries, domain and child publication. Use isolated fixtures for write checks. Never test a write on the production target.

**Occupied tag check (REQ-07).** The earlier races used different digests. The December 24 working copy of CiCd’s `docs/tenants-api-backfill.md` reports that overlapping identical backfill writes succeeded on the original image. Its hosting helper now refuses that digest. The earlier qualification record only documents the distinct races. Require the replacement’s isolated evidence to show just one accepted backfill write even with identical bytes. Preserve identical retries for ordinary releases. CiCd’s separate local `create-only.patch` is outside the original archive.

</details>

**Recovery.** On ambiguity freeze API writes, record winning digests and reconcile by digest. Never delete or retag to recover. Revoke the dedicated binding and account before removing its grant on failure or completion. Retain the guard. If binary rollback is essential, keep all API writers suspended, restore the reviewed baseline without losing accepted data, verify service and reads, and keep clearance withheld.

### Evidence reviewed on 2026-12-24

Codex reviewed the following evidence at 12:22–12:24 UTC. This updates the [blocked plan’s December 23 review](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#approval-review-on-2026-12-23) without changing its [OCI-only scope](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#intent).

| Gate | Finding |
| --- | --- |
| Reader | [CiCd attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/51584154792/attempts/1) used the [approved pull identity](https://github.com/Hexalith/Hexalith.CiCd/blob/a6f3e0f559acc1987888f54daa5d5d92659be3e6/tools/check_tenants_api_tag.py). Its authenticated list omitted 8.2.0 and the exact manifest returned HTTP 404 `MANIFEST_UNKNOWN`. Zot policy revision `61004838` remained unchanged across the check. The reader had read access only and no administrator grant. |
| Registry | **Blocked.** The live policy still grants the [documented publisher](https://github.com/Hexalith/Hexalith.CiCd/blob/c17669f0edc44ad86be986d9caf31b857ad45b5a/_bmad-output/specs/spec-cicd/evidence/23/provision-registry.json#L83-L99) read, create and **update** on both `tenants` and `tenants-api` and their subpaths. [Builds refuses an occupied tag](https://github.com/Hexalith/Hexalith.Builds/blob/7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73/Github/lib/container_backfill.py#L369-L374), but another writer can act between [preflight and copy](https://github.com/Hexalith/Hexalith.Builds/blob/7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73/Github/lib/oci_publish.py#L151-L155). Workflow serialization cannot establish [registry immutability](https://zotregistry.dev/v2.1.4/articles/immutable-tags/). |
| Environment | The [release environment](https://api.github.com/repos/Hexalith/Hexalith.Tenants/environments/hexalith-release) requires one reviewer, prevents self-review and disables administrator bypass. Its [only branch policy](https://api.github.com/repos/Hexalith/Hexalith.Tenants/environments/hexalith-release/deployment-branch-policies) allows `main`. Publication needs a dispatcher distinct from the sole reviewer. |
| Other copies | **Confirmed absent by Tenants Release** at 10:11:21 UTC on December 24. The requester confirmed no separately retained API image, archive, digest or build record in `backlog-8-absence-51529516426-confirmed.md`. The [backfill runs](https://github.com/Hexalith/Hexalith.Tenants/actions/workflows/container-backfill.yml) and [backfill archives](https://api.github.com/repos/Hexalith/Hexalith.Tenants/actions/artifacts?name=hexalith-container-backfill) inventories were empty. This closes provenance only. |

### Current Tenants CI

**27 December — local comparison only.** At Tenants `cc98de9f`, the backfill caller and ordinary release workflow match the [CiCd render](https://github.com/Hexalith/Hexalith.CiCd/tree/42c40d695232f76a1421882595e3510c04d0209b/rendered/Hexalith.Tenants/.github/workflows) byte for byte. Both backfill phases pin Builds `f2b7186a`, matching the local gitlink. The December 24 passes apply to earlier revisions. Require reviewed hosted delivery, passing CI on the selected main revision, self-review prevention and a distinct dispatcher and reviewer before any build request.

The [December 24 main CI run](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/51666626103) passed on `73415fba`. Its caller and ordinary release blobs match the reviewed pair below. The separate main update to McpCli 6.0.3 leaves the frozen reader inputs and downstream enrollment hold unchanged.

**Dedicated workflow delivered. [CI passed on `4d460262`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/51638001173).** [CiCd validation and delivery](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/51622020768) succeeded. At 18:58 UTC the [hosted Tenants caller](https://github.com/Hexalith/Hexalith.Tenants/blob/4d460262b5fc404652529b2c42b7802c04987197/.github/workflows/container-backfill.yml) still matched the [CiCd render](https://github.com/Hexalith/Hexalith.CiCd/blob/3a4969bb23a543d8062ac2d2d5d658eb48080965/rendered/Hexalith.Tenants/.github/workflows/container-backfill.yml) byte for byte (`5b0d78db`). The ordinary release workflow remains `d2e79ae6`. The caller fixes the publisher name and uses only the dedicated password for publication. The build receives no publication credentials. Delivery proves neither secret isolation nor registry access.

Reject the earlier caller (`9f425f46`) and reruns. Recheck the exact protected main SHA, green CI and environment protections before any request. Main dependency changes leave the frozen release unchanged.

**24 December, 22:21 UTC — backfill still blocked.** The shared `hexalith-release` environment now allows its sole reviewer to approve [ordinary releases](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/51677467381). Only `main` can deploy and administrator bypass remains disabled. Before requesting the 8.2.0 backfill, restore the self-review restriction and verify that the dispatcher and reviewer use separate accounts.

#### Earlier delivery

[CiCd delivery](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/51555934676) installed the [manual caller](https://github.com/Hexalith/Hexalith.Tenants/blob/f5c1567052cf990b712c142bdabf527d0322ac18/.github/workflows/container-backfill.yml) on Tenants `main` at `f5c1567052cf990b712c142bdabf527d0322ac18`. [CI passed on that revision](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/51559348790). The caller and configuration match the [CiCd rendering](https://github.com/Hexalith/Hexalith.CiCd/tree/144ef51db595c486f67c23ff43e9909d613f44cd/rendered/Hexalith.Tenants/.github) byte for byte.

Both phases and the committed Builds gitlink pin immutable [v6.23.2](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.23.2) at `7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73` ([CI](https://github.com/Hexalith/Hexalith.Builds/actions/runs/51530932839), [Release](https://github.com/Hexalith/Hexalith.Builds/actions/runs/51534036661)). Compared with the [original v6.23.0 delivery](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#delivery-and-access-review-on-2026-12-20) at `2856ebb36645506e580277fee2cbc6fef3a8c3a4` (Builds), only the two caller pins changed. The Builds workflows, actions and [exact API exception](https://github.com/Hexalith/Hexalith.Builds/blob/7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73/Github/lib/tenants-api-backfill.json) are unchanged. All 12 backfill and OCI publication fixture tests passed against v6.23.2. The local Builds checkout now matches the committed v6.23.2 pin.

### Frozen release evidence

The [frozen source tree](https://github.com/Hexalith/Hexalith.Tenants/tree/8e5b12d4081e4c1ce9695d299fd028054745fcda/references) uses the Builds v6.22.1 catalog and EventStore 7.2.0. Preserve that dependency graph. The later Builds pin supplies backfill tooling. The v6.23.2 verifier passed against the live immutable [Tenants v8.2.0 release](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.0) (ID `489324127`), tag and main ancestry. [CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50507449675) and [publication](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/job/155888377148) passed at `8e5b12d4081e4c1ce9695d299fd028054745fcda`. The freshly downloaded [archive](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50511871804/artifacts/17319498101) matched `sha256:1bf8f831f48da9ae18edffc4c00f61b04ab3366907917de6361686172a02e6e2`.

All five archived packages and their NuGet.org counterparts matched the [publication receipt](https://github.com/Hexalith/Hexalith.Tenants/releases/download/v8.2.0/hexalith-package-publication.v1.json). The only image was `tenants`. Its recomputed index, Linux amd64 child digest and source, version and revision labels matched the [Option B1 record](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision). The original ZIP digest cannot identify or approve a new API archive. The [8.2.3 API](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.2.3) cannot substitute for this reader.

### Handoff

**This review authorizes no operations.** Obtain the [owner decisions](#publisher-identity-review) before registry activation. Require separate authorization for any shared identity change, registry maintenance and rollout, access policy, credential binding and subsequent withdrawal. Require proof of the active guard and effective publisher restrictions. The [isolated results](#isolated-identity-evidence) and [earlier artifact exception](story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md#owner-exception) cannot clear these checks.

1. **Before requesting a build**, verify both production controls and recheck the live main SHA, workflow pins, CI, protections and any new owner evidence. For either phase, require the intended job to run on its first attempt. A skipped job supplies no evidence. Separate the dispatcher from the required reviewer. Keep self-review and administrator bypass disabled. Repeat the [hosted lookup](https://github.com/Hexalith/Hexalith.CiCd/blob/a6f3e0f559acc1987888f54daa5d5d92659be3e6/docs/tenants-api-backfill.md#check-the-tag-before-requesting-a-build) immediately before the request. Record UTC time, reviewer and result. If the reader exists, recover its provenance and go directly to step 4. Stop on any inconclusive result or drift.
2. **Build only** — After confirmed absence and passing prerequisites, request explicit approval for one [manual build](https://github.com/Hexalith/Hexalith.CiCd/blob/a6f3e0f559acc1987888f54daa5d5d92659be3e6/docs/tenants-api-backfill.md#two-manual-dispatches) on the reviewed Tenants main SHA. Record the approver, time, scope and decision link before dispatch. Use `phase=build`, leave all three artifact fields empty and supply no publication credentials. Build only the [8.2.0 API host](https://github.com/Hexalith/Hexalith.Tenants/blob/8e5b12d4081e4c1ce9695d299fd028054745fcda/src/Hexalith.Tenants.Api/Hexalith.Tenants.Api.csproj) for `linux-x64`. Compare the project, revision, resolved pins and OCI digests in `backfill-manifest.json` with the approval and archive. Record the successful run, `hexalith-container-backfill` artifact ID, archive SHA-256, index and child digests.
3. **Publication** — Obtain separate approval binding that exact archive to `registry.hexalith.com/tenants-api:8.2.0`. Use `phase=publish` at the same main SHA with `artifact-run`, `artifact-id` and the full `sha256:`-prefixed `artifact-digest`. Require environment review. Stop on main drift, expired evidence or any occupied tag. Compare the release inventory and domain digests before and after.
4. **Reader handoff** — Verify REQ-08 for recovered or newly published bytes. Keep [fixture verification](story-supply-the-matching-tenants-rest-reader.md) blocked until the approved receipt and independent hash check. [Deployment with bootstrap disabled](story-prepare-the-isolated-delegated-bootstrap-deployment.md) and [hosted bootstrap](story-prove-hosted-delegated-authority-and-record-the-receipt.md) each require separate approval.

## Requirements

- **REQ-01** WHEN sourcing the reader, Registry Operations shall record an authenticated read-only lookup of `registry.hexalith.com/tenants-api:8.2.0`.
- **REQ-02** IF a matching reader already exists, THEN Tenants Release shall recover its original provenance without rebuilding it.
- **REQ-03** IF access fails, evidence conflicts or provenance remains incomplete, THEN Tenants Release shall withhold clearance.
- **REQ-04** IF absence is confirmed, THEN Hosted Operations shall use the recorded OCI-only decision.
- **REQ-05** BEFORE building the missing reader, the publishing owner shall obtain explicit build approval limited to the API host, release revision and dependency pins.
- **REQ-06** BEFORE any new publication, the publishing owner shall obtain explicit authorization for the exact artifact and destination.
- **REQ-07** IF the destination tag exists, THEN the publisher shall refuse the write.
- **REQ-08** WHEN approving a reader, Tenants Release shall supply a redacted record binding the retrieved bytes to the approved build.

## Invariants & Boundaries

Preserve [Option B1](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision), the immutable release and tag, the domain image and all five NuGet packages. No version substitution, release rerun, credential switching, local publication, deployment or bootstrap. Backlog/5 owns fixture verification.

## Verification

| Case | Input | Expected result and check |
| --- | --- | --- |
| REQ-01–03 | Approved pull-only identity and exact manifest lookup | Record UTC time, reviewer and redacted result. Check any separately recorded digest or bundle with the publishing owner. Recover a proven match for REQ-08 without a new build or write. A refusal, timeout, conflicting artifact or located reader without build evidence stops the handoff and any write. |
| REQ-04–05 | Confirmed absence and no matching owner record | Require the OCI target, verified protections and explicit build approval. Stop before dispatch if any is missing. Build approval alone never permits publication. |
| REQ-05–07 | [Owner decisions](#publisher-identity-review), deployed registry evidence and [delivered caller](#current-tenants-ci) | Withhold the build request if either verdict is missing, disputed or incomplete. Even with both verdicts, require the active image, mounted policy, single writer and effective grants to match the isolated concurrency and access checks. Verify the protected job limits uploaded bytes to the approved OCI graph. Never probe production with a write. |
| REQ-05 | Tenants 8.2.0 at `8e5b12d4081e4c1ce9695d299fd028054745fcda` | Match dated build approval to the API host and release SHA before dispatch. Require the pinned restore check to pass on every target. Compare the manifest’s `resolvedDependencies` with EventStore Client, Contracts, RestApi.Generators (private) and ServiceDefaults, all 7.2.0. |
| REQ-06–07 | Missing reader, recorded format decision and proposed destination | Keep build credentials separate from publication. Require approval for the specific write and a protected publisher scoped to that destination. Withhold on missing approval. Verify even an identical existing tag stays unchanged. |
| REQ-05–07 | Missing review, unverified registry protections, mismatched SHA or substituted archive | Withhold approval. Require both phases to pin the reviewed Builds revision. Match the completed build on the same main SHA to the unexpired archive ID and digest. |
| REQ-08 | Existing or newly authorized reader | Record approval and run links, immutable reference, retrieved SHA-256, version, revision, resolved dependencies, reviewer and UTC time. For OCI, pull the `linux/amd64` child by digest and compare source, version and full revision labels. Record the index separately. Exclude credentials and raw logs. |

Verify: Have the Backlog/5 reviewer retrieve the exact bytes from the receipt and reproduce the hash. Confirm that an existing match required no new publication and a denied lookup never triggered one.

### Lookup evidence

Only a successful authenticated list omitting 8.2.0 together with HTTP 404 `MANIFEST_UNKNOWN` on the exact manifest establishes absence. A present tag needs a consistent digest and original build evidence. Earlier local authentication errors and administrator reads are historical diagnostics.

## References

- Release — [Option B1 and domain image digests](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision) and [hosted reader exclusion](https://github.com/Hexalith/Hexalith.CiCd/blob/c17669f0edc44ad86be986d9caf31b857ad45b5a/docs/verify-option-b1.md#independent-review)
- Controls — [CiCd recovery procedure](https://github.com/Hexalith/Hexalith.CiCd/blob/a6f3e0f559acc1987888f54daa5d5d92659be3e6/docs/tenants-api-backfill.md), [GitHub environment protection rules](https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments#deployment-protection-rules) and [Builds restore checks](https://github.com/Hexalith/Hexalith.Builds/blob/7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73/Github/lib/container_backfill.py#L85-L109)

## Notes

Decision: 2026-12-20 — Approved the sourcing prerequisite only. The release manifest lists only `tenants`. The [API project](https://github.com/Hexalith/Hexalith.Tenants/blob/8e5b12d4081e4c1ce9695d299fd028054745fcda/src/Hexalith.Tenants.Api/Hexalith.Tenants.Api.csproj) enables SDK containers but lacks release enrollment. The manifest lookup returned HTTP 401, leaving registry existence unresolved.

Decision: 2026-12-20 — The [OCI-only decision and later authenticated lookup](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#intent) supersede the initial format question and inconclusive 401. The tag was absent at lookup time. Preserve Option B1 (Tenants 8.2.0, EventStore SDK 7.2.0, Gateway 7.1.0, Folders 2.7.1), all existing releases and McpCli pins. Later API enrollment and [Backlog/4 clearance](story-verify-option-b1-artifacts-in-the-hosted-lane-plan.md#owner-exception) cannot qualify this reader. Neither image approval has been granted.

Decision: 2026-12-20 — The [delivery and access receipt](story-supply-the-missing-immutable-tenants-8-2-0-api-artifact-plan.md#delivery-and-access-review-on-2026-12-20) supersedes the earlier candidate and enrollment steps. Withhold the build request until the registry and release owners supply the missing evidence. Keep [Folders 5.13 and McpCli 6.1](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#downstream-holds) on hold and leave the [McpCli 6.0.0 pin](https://github.com/Hexalith/Hexalith.Tenants/blob/707c36036932ed7799e8cb9e030e5ce4a0a315bc/Directory.Build.props#L5) unchanged until upstream qualification passes.

High risk because a wrong artifact could misidentify an administrator. As an extra check, compare the original release inventory and domain digest before and after any authorized addition.

Decision: 2026-12-22 — Accept the hosted absence evidence for REQ-01. The main branch’s EventStore alignment concerns current CI only. Preserve the 8.2.0 release’s EventStore 7.2.0 dependencies and all approval boundaries.

Decision: 2026-12-23 — Treat the requester’s “approve” as acceptance of the replan only. No specific build request was open. The reply supplies no release-owner provenance or registry policy evidence. Keep build, publication, deployment and bootstrap subject to separate approvals.

Decision: 2026-12-24 — The delivered workflow satisfies the v6.23.0 tooling prerequisite. Keep Backlog/8 blocked on registry protections and owner-held provenance. Repeat the lookup immediately before any build request. Keep the [McpCli 6.0.0 pin](../../Directory.Build.props#L5) and other McpCli dependency pins unchanged pending [upstream qualification](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#downstream-holds).

Decision: 2026-12-24 — The owner confirmation and `backlog-8-reconciliation-2026-12-24.md` supersede the pending provenance notes in the historical plan and earlier reviews. Retain private Hexalith GHCR for Zot and a separate cluster reader. Keep Backlog/8 blocked on both production controls, followed by Backlog/5 → Backlog/6 → Backlog/7. This replan authorizes no operational action.

Decision: 2026-12-24 — Follow the later self-hosted Zot recovery handoff and reconcile the conflicting GHCR patch before activation. Retain the last successful lookup as time-bounded evidence only. Keep the build request withheld pending both production controls, green CI on the reviewed main revision and a fresh authorized absence result. Keep McpCli pins frozen until upstream qualification passes. No build, publication, deployment or bootstrap is approved.

Decision: 2026-12-24 — The requester approved private GHCR identity preparation, including establishing a separate machine reader if needed. This supersedes the previous pause on identity preparation only. The local CiCd guide and hosting helper retire `6c4cdce3…`. Hold both deployments and retain the existing copy. No image build, upload, package access, credential, node change, delivery, Tenants operation or bootstrap is authorized.

Decision: 2026-12-24 — Follow the requester’s Platform registry clarification and updated operator handoff. End GHCR reader preparation for this path. Preserve independent offline recovery, both production gates, Option B1 and Backlog/8 → Backlog/5 → Backlog/6 → Backlog/7. Hosting confirmation grants no change authority.

Decision: 2026-12-24 — The requester approved a data backup, isolated restore verification and one temporary read-only backup pod on node1 with cleanup. Keep the backup private and outside the repository. This excludes writer drain, registry changes, credential provisioning, CiCd delivery and all Tenants operations.

Decision: 2026-12-24 — Reconcile the operator handoff through the 16:15 UTC identity fixture. Retain Option B1 and withhold the build request. Identity review, registry activation, controlled delivery, build, publication, deployment and bootstrap are separate decisions. Keep [Backlog/5 → 6 → 7 and the downstream holds](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#hosted-qualification-work) in order.

Decision: 2026-12-24 — The owner selected the Zot-only exclusion and limited the revised provider return rule to the isolated fixture. Retain the identity and Registry Operations holds. No shared change or Tenants operation follows from this result.

Decision: 2026-12-24 — The requester approved the Backlog 8 replan and dependency order only. The 16:43 UTC [operator report](#private-review-records) extends isolated coverage through Zot. Online staging remains unidentified and both [owner verdicts](#publisher-identity-review) remain open. Preserve [Option B1](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#release-decision) for isolated qualification only. Follow the December 24 McpCli Story 6.1 owner handoff (local revision `f44b75c3`) and keep the publisher disabled. No staging, access change, build request, publication, deployment or bootstrap is authorized.

Decision: 2026-12-24 — The requester approved 1B and 2B for [staging preparation](#zot-only-staging-plan) and [read-only review](#registry-operations) only. This scope supersedes the earlier handoff's staging permission for this work. Keep Option B1, withhold the build request and leave the publisher disabled. No staging execution, configuration or credential change, build, publication, deployment or bootstrap.

Decision: 2026-12-24 — Keep the publisher disabled and the build request withheld. The [Administrator inventory](#zot-only-staging-plan) and [legacy grant reconciliation](#registry-operations) can proceed independently from existing evidence. Neither clears production access. Preserve Option B1 and the order below. This replan authorizes no operations.

Decision: 2026-12-25 — Retain the [Administrator's attestation and local handoff evidence](#zot-only-staging-plan) within their recorded limits. Preserve Option B1 (Tenants 8.2.0, EventStore SDK 7.2.0, Gateway 7.1.0, Folders 2.7.1) and the existing order. Tenants Release closed the search for retained copies. Keep the publisher disabled and withhold the build request pending both exclusive verdicts, both production controls, protected delivery, passing CI and fresh authenticated pull-only evidence of absence. This review authorizes no live action.

Decision: 2026-12-25 — Record HOLD at private HTTPS verification. The December 25 Administrator follow-up (private copy `08668234712ba0a0`) confirms local HTTP use. The records review made zero new target requests or changes. The owner-authenticated receipt remains outstanding. Keep both publisher verdicts open.

Source conflict: 2026-12-25 — The requester reports the Network owner's route record complete in Platform. The [inventory record](https://github.com/Hexalith/Hexalith.Platform/blob/454c07b48634382ccdfa054b6b110854be6ee08c/_bmad-output/initiative-platform/tickets/epic-publish-retained-releases-and-run-the-isolated-staging-environment/staging-sequence.md#story-434-keycloak-inventory) holds check 1. The shared-address proposal supersedes the separate listener. Private SHA-256 prefixes identify the proposal (`36a097160e80a446`), TLS checks (`d4aa415c35887807`, `21fd3be0ea9b5507`), scoped route inventory (`1cd99c15ed57c6fd`) and activation review (`dc4e387c278cdbbb`). These records establish no authenticated route match. Keep checks 2–4 pending and the publisher disabled.

### Signed Administrator response

Decision: 2026-12-27 — The Administrator's signed reply (private SHA-256 prefix `fb0661dd6d3e875c`, SSH signature verified, owner exception like `B4-H01`, valid until 2027-01-03 or any route, certificate, flow or image change) resolves the December 25 source conflict. Check 1 passes: no public DNS record, a LAN-only source allow-list and TLS passthrough to the Keycloak 26.7.4 replicas recorded in the December 24 inventory. Check 2 passes: the private hostname verifies against the approved private root, superseding both December 25 failures. Check 4 passes: an authenticated Admin REST read returned 404 for `hexalith-staging` while the same session read `master`. **Check 3 fails:** the `master` browser flow and the Administrator account use password and TOTP only, with no WebAuthn credential. Keep HOLD at private HTTPS verification, the publisher disabled and the build request withheld. Passing check 3 needs a separately approved passkey enrollment and flow change with a tested break-glass path. Registry Operations' read-only verdict remains open. Read-only evidence only; no Keycloak or cluster change.

Decision: 2026-12-27 — [Request a separate Administrator MFA decision](#administrator-approval-request) and advance the [Registry Operations records review](#registry-operations) in parallel. Keep the signed findings distinct from Platform’s pending acceptance. Preserve Option B1 and all release gates. No live action, build, publication, deployment or bootstrap is authorized.

Decision: 2026-12-27 — The requester approved the [prepared MFA change request](#administrator-approval-request) with its recovery, verification and stop conditions. This closes the scope decision. The instruction against live changes remains in force. Keep the publisher disabled, the build request withheld and both exclusivity reviews open.

Dropped: 2026-12-27 — Owner superseded Option B1 (`Tenants 8.2.0` + `Gateway 7.1.0` + `Folders 2.7.1`) with **`Tenants 8.3.0` + `EventStore 8.1.0`** (qualifying Tenants and Gateway first, with Folders verified once an EventStore `8.1.0` Folders release lands). Because immutable [`Tenants v8.3.0`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.0) already publishes `registry.hexalith.com/tenants-api:8.3.0` via the ordinary release workflow, this `8.2.0` API backfill story is obsolete. [Backlog/5](story-supply-the-matching-tenants-rest-reader.md) now waits on [Backlog/9](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane.md).

**Dependency order (superseded — see [Backlog/1](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#hosted-qualification-work)).** Remaining work now follows Backlog/9 → [5](story-supply-the-matching-tenants-rest-reader.md) → [6](story-prepare-the-isolated-delegated-bootstrap-deployment.md) → [7](story-prove-hosted-delegated-authority-and-record-the-receipt.md) → [Folders 5.13/5.14 (after an EventStore 8.1.0 Folders release)](story-qualify-tenants-delegated-bootstrap-for-hosted-folders.md#downstream-holds) → McpCli 6.1.

## File List

The December 27 replan records the `Dropped:` note in this story and updates its historical gitlink inventory through `af1710e9` (`v8.3.0`). No backfill build, publication, or dependency change occurred.

### Historical gitlink inventory

The [range audit](../../docs/story-gitlink-ci.md) covers `fb0ceac8` through `af1710e9`, including earlier reference syncs, CiCd Builds deliveries (through `v6.25.0`), and the `v8.3.0` dependency sync (`18365aa8`). These recorded targets authorize no dependency changes.

- `references/Hexalith.AI.Tools`
- `references/Hexalith.Builds`
- `references/Hexalith.CiCd`
- `references/Hexalith.Commons`
- `references/Hexalith.EventStore`
- `references/Hexalith.FrontComposer`
- `references/Hexalith.McpCli`
- `references/Hexalith.Memories`
- `references/Hexalith.Platform`
- `references/Hexalith.PolymorphicSerializations`

| Gitlink | Baseline | Recorded target |
| --- | --- | --- |
| `references/Hexalith.AI.Tools` | `22a9db454b9b6e3a31a4ead2194ac1ce960de731` | `709344a401a184f6c8b7c22073cf72ec957b4886` |
| `references/Hexalith.Builds` | `651ce6b45ea853d3d03bb09c785396b861e60b2d` | `4abb324547789db4f304f0a56fda67b3f90f1866` |
| `references/Hexalith.CiCd` | `3d6b34372186124ef1e0e25d86c622ec2e2c80c8` | `e35be0d4a455a0e338b759aa7295623d631954ce` |
| `references/Hexalith.Commons` | `d4ff44cbd889c142732f8161f2f98ea618b2d1f3` | `80bf9cabb3cdbfef407980dd8daa0a1184e0e135` |
| `references/Hexalith.EventStore` | `713f7c77071133f39b4246d3fc15b7ec63d9880f` | `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` |
| `references/Hexalith.FrontComposer` | `74105034a02ee125c3ad18a2947767c95717823b` | `c5452b1d325d2df32677649a430eb75595533c2b` |
| `references/Hexalith.McpCli` | `b2962ecae7691a0275bda1a092b980ae600384bd` | `ec3c91586d5095e35a9cc12a84879f036ebc9d84` |
| `references/Hexalith.Memories` | `f9cdd3fdd33796254aae4853b7e9429a16bb5829` | `a276183a4dcd3d92202ba6265d991620ff904448` |
| `references/Hexalith.Platform` | `da8857b8c19e0cd40f6c3b9e40ac9b80fd186703` | `576d6c5b7fe237a3176a74459b602c9fd758045d` |
| `references/Hexalith.PolymorphicSerializations` | `42d990413c128f735d73cbffa4382d7a8a617d03` | `16f3f35283bddfb225d780d2a375dfdfc30e562d` |
