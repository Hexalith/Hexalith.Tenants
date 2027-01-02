---
title: "Supply the matching Tenants REST reader"
ticket: 5
status: done
interactive: true
review: "medium"
fixture_verification: passed
operations_acceptance: approved
operations_acceptance_reference: B5-OPS-01
operations_independent_review: waived_by_owner
historical_fixture_verification: failed
baseline_revision: "5a4ab8dbf3eb71f5f2d06cb523b9324a3918a7b6"
artifact_clearance: approved
artifact_clearance_scope: "Backlog/5 fixture verification only, Tenants 8.4.1 + EventStore 8.2.2, run 53328115591, attempt 1, artifact 18478136051, tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687"
owner_reference: B5-H02
historical_owner_reference: B5-H01
independent_review: waived_by_owner
reader_handoff: approved
reader_handoff_scope: "Backlog/6 isolated deployment preflight only, Tenants 8.4.1 + EventStore 8.2.2, tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687"
---

## Operations acceptance — v8.4.1 (B5-OPS-01)

**APPROVED · `B5-OPS-01` (sole-contributor exception) · Recorded `2027-01-02T18:02:27Z` · [Run `53328115591`, attempt `1`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1) · [Receipt `18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051)**

Acting as Operations acceptor under a sole-contributor exception, the Release Owner verified both Backlog/5 Operations comparison gates for `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` (`Hexalith.Tenants v8.4.1`, `da58cfe0d6744ffbba12db8b6ef4648bb66fde37`, EventStore SDK `8.2.2`, `/app/Hexalith.EventStore.ServiceDefaults.dll` SHA-256 `ed4fa88d83744445c898d8e22d7b0191b187813e6645fa234718aeb3ff8a3972`), paired with `Hexalith.EventStore v8.2.2` (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`):

1. **Tested digest match:** Confirmed that [Backlog/10 receipt artifact `18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051) (`tenants-gateway.json` SHA-256 `c36ce7cb2ca280ebcab8813135a85c66f35e43da92e96b768420251effb88583`) binds parent OCI index `sha256:8055b3adfcc2d55de0e2d13dcd8b17802b6eecc1273e0347cfa9321608f56a97` to the tested unmodified `linux/amd64` reader `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` and its EventStore `8.2.2` `ServiceDefaults.dll`.
2. **Two-page current vs. changed-version traversal comparison:** Confirmed from both independent redacted fixture logs (`f8a736b9c5aa85239ac4fd3fb455954c3a43dc5151ad6701129db7f685bf2a3f` and corroborating `b58a41b818f477bab4918a76ba1b64bba38600bc0add02605ca71742d05f5bdd`) and the independent medium two-pass review that the two-page current traversal (`ProjectionBacked`, single nonempty `X-Hexalith-Projection-Version`, `Current`, `X-Hexalith-Is-Stale=false`) confirmed exact membership (`exit 0`, 2 dispatches), whereas the identical two-page traversal whose final page changed projection version left membership unconfirmed (`exit 1`, 2 dispatches) for both page-1 and page-2 matches.

As sole contributor, the owner explicitly waived separate human Operations review for this exact reader artifact alone and accepted the risk of self-acceptance. This decision lifts `reader_handoff` to `approved` strictly for [Backlog/6 isolated deployment preflight](story-prepare-the-isolated-delegated-bootstrap-deployment.md) on `tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` and closes Backlog/5 as `done`. It does not transfer to any other digest, attempt, or release combination; preserves the historical `8.3.0 / B5-H01` failure record verbatim; keeps `Tenants:BootstrapGlobalAdminEnabled=false` and `Tenants:BootstrapBoundWorkloadEnabled=false`; and grants no authorization for [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md) bootstrap execution, [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) posting, Folders 5.13/5.14, or McpCli 6.1.

## Owner decision for v8.4.1 fixture verification (run 53328115591)

**[Fixture checks passed and Operations acceptance `B5-OPS-01` recorded; reader handoff APPROVED for Backlog/6 preflight only](#operations-acceptance--v841-b5-ops-01).**

**APPROVED FOR FIXTURE USE ONLY · `B5-H02` · Recorded `2027-01-02T17:14:43Z` · [Attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1) · [Receipt 18478136051](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051)**

Building on [Backlog/10 artifact-only clearance `B10-H01`](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane-result.md#owner-clearance-for-run-53328115591), the Release Owner separately confirmed fixture-use approval (`B5-H02`) strictly for `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` (`Hexalith.Tenants v8.4.1`, `da58cfe0d6744ffbba12db8b6ef4648bb66fde37`, EventStore SDK `8.2.2`, `ServiceDefaults` SHA-256 `ed4fa88d83744445c898d8e22d7b0191b187813e6645fa234718aeb3ff8a3972`) paired with `Hexalith.EventStore v8.2.2` (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`) from [Hexalith.CiCd run `53328115591`, attempt `1`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1), [artifact `18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051) (ZIP SHA-256 `b7137f15ab5bb836364678bffaf7862cb5832fdcf42d89959c85740e107599aa`, extracted `tenants-gateway.json` SHA-256 `c36ce7cb2ca280ebcab8813135a85c66f35e43da92e96b768420251effb88583`).

- **Scope & invariants:** Separate disposable fixture verification only; `Tenants:BootstrapGlobalAdminEnabled=false`, `Tenants:BootstrapBoundWorkloadEnabled=false`, zero commands sent, no rebuilding or patching of the reviewed `tenants-api` child.
- **Pending verification & downstream holds:** All Backlog/5 reader checks (`REQ-01`–`REQ-07`) remain pending on `tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687`, and `reader_handoff` remains `withheld` until every check and Operations acceptance pass on that exact digest. [Backlog/6](story-prepare-the-isolated-delegated-bootstrap-deployment.md), [Backlog/7](story-prove-hosted-delegated-authority-and-record-the-receipt.md), Folders, and McpCli retain their own separate gates.
- **Preserved historical 8.3.0 receipt:** The failed `8.3.0` fixture attempt (`B5-H01`, run `52170565948`, artifact `18000476217`) is preserved verbatim below without modification.

## Fixture verification receipt — v8.4.1 (B5-H02)

**FIXTURE CHECKS PASSED · READER HANDOFF WITHHELD PENDING OPERATIONS ACCEPTANCE · `2027-01-02T17:24:26Z–17:24:50Z` · Fixture reviewer Antigravity (automated; Operations acceptance pending).**

All isolated fixture checks (`REQ-01`, `REQ-02`, `REQ-04`, `REQ-05`, `REQ-06`) passed against the exact unmodified `linux/amd64` reader `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` authorized by `B5-H02` and [Backlog/10 `B10-H01`](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane-result.md#owner-clearance-for-run-53328115591). Unlike the historical `8.3.0` failure, both previously failing `REQ-04` controls (missing `global-administrators:read` and wrong scope `platform:tenants`) now return HTTP `403` with `0` gateway dispatches, while unavailable catalog authority and declaration drift each return HTTP `503` with `0` gateway dispatches. Reader handoff (`REQ-03`/`REQ-07`) remains **WITHHELD** until Operations compares the tested digest and the current two-page vs. changed-version traversals and records acceptance.

### Provenance & artifact verification (REQ-01)

| Verification item | Verified value |
| --- | --- |
| Owner approvals & hosted receipt | `B5-H02` (fixture-only) · Backlog/10 `B10-H01` · [CiCd run `53328115591`, attempt `1`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/attempts/1) · [Artifact `18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051) |
| Artifact `18478136051` ZIP / JSON SHA-256 | ZIP `b7137f15ab5bb836364678bffaf7862cb5832fdcf42d89959c85740e107599aa` · `tenants-gateway.json` `c36ce7cb2ca280ebcab8813135a85c66f35e43da92e96b768420251effb88583` |
| `Hexalith.Tenants v8.4.1` release & payload | Tag [`v8.4.1`](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.4.1) (`da58cfe0d6744ffbba12db8b6ef4648bb66fde37`) · Release [`53311668236`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53311668236) · Audited ZIP [`18472625640`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53311668236/artifacts/18472625640) `sha256:21d8c914e6bbd0c848f6aeb1ec26d79faf6e27345d3e8794e9da4151ff1f9343` · `containers/container-2.tar` |
| `Hexalith.EventStore v8.2.2` release & payload | Tag [`v8.2.2`](https://github.com/Hexalith/Hexalith.EventStore/releases/tag/v8.2.2) (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`) · Release [`53121516237`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/53121516237) · Audited ZIP [`18395430881`](https://github.com/Hexalith/Hexalith.EventStore/actions/runs/53121516237/artifacts/18395430881) `sha256:3cb19c561900d60d4095858545027236d6601d0746175e4d6c44e047b96cb7b0` |
| Parent OCI index & pulled/running child (`linux/amd64`) | Parent `sha256:8055b3adfcc2d55de0e2d13dcd8b17802b6eecc1273e0347cfa9321608f56a97` · Pulled & running `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` (7 layers, config `sha256:a6538a2b...`) |
| OCI labels & entrypoint | `source=https://github.com/Hexalith/Hexalith.Tenants` · `version=8.4.1` · `revision=da58cfe0d6744ffbba12db8b6ef4648bb66fde37` · Entrypoint `["dotnet", "/app/Hexalith.Tenants.Api.dll"]` |
| Running container assemblies & deps | `/app/Hexalith.EventStore.ServiceDefaults.dll` `ed4fa88d83744445c898d8e22d7b0191b187813e6645fa234718aeb3ff8a3972` (exact match to NuGet `Hexalith.EventStore.ServiceDefaults 8.2.2` nupkg `8bcf6794...`); `/app/Hexalith.EventStore.Client.dll` `0d8067cf...`; `/app/Hexalith.EventStore.Contracts.dll` `c708185c...`; `/app/Hexalith.Tenants.Api.dll` `b72b5a74...`; `/app/Hexalith.Tenants.Api.deps.json` `51fc082a...` (EventStore `Client`/`Contracts`/`ServiceDefaults` `8.2.2`, Tenants `Contracts` `8.4.1`) |
| Fixture isolation & bootstrap flags | `Tenants:BootstrapGlobalAdminEnabled=false`, `Tenants:BootstrapBoundWorkloadEnabled=false`, isolated Docker bridge network, zero commands sent (`0`), byte-matched EventStore `8.2.2` (`eventstore@sha256:2e189dfc...`) and Tenants `8.4.1` (`tenants@sha256:0326df0f...`) gateway/handler assemblies, fixture torn down after verification |
| Redacted verification log SHA-256 | `f8a736b9c5aa85239ac4fd3fb455954c3a43dc5151ad6701129db7f685bf2a3f` (zero credentials, PII, payloads, raw metadata, ETags, or cursors) |

### Fixture topology

The exact unmodified `tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` container ran on an isolated Docker bridge network with both Tenants bootstrap flags explicitly `false` and `EventStore:RouteCatalog:HostObservationReuseWindow=00:00:00`. A disposable companion container (`mcr.microsoft.com/dotnet/aspnet:11.0-alpine`) hosted a simulated DAPR state/invocation sidecar, the `Development` route-catalog coordinator (registering `eventstore` auxiliary `api/v1/queries` and `ready` operations), and the byte-matched EventStore `8.2.2` `QueriesController`/`SubmitQueryHandler`/`HandlerAwareQueryRouter` and Tenants `8.4.1` `GetGlobalAdministratorsQueryHandler`/`TenantsGlobalAdministratorAuthority` assemblies extracted from `eventstore@sha256:2e189dfc3d9945dec5df35877429e8450471a21869c2ba0b599b33fba4827bca` and `tenants@sha256:0326df0ff8b83ffa86b9b60df5ca5005a8436776498cca00f531ca8355261171`. Both containers committed the schema-v3 route catalog and the reader's `/ready` returned HTTP `200` (`route-catalog`, `jwt-contract`, and `dependency-1` all `Healthy`). The companion verified synthetic native administrator events through `TenantsGlobalAdministratorAuthority` (`GlobalAdministratorsState.Apply` + `NativeSourceProofCodec`) and served a separate 101-member synthetic read model. No commands endpoint was registered; all containers and the network were removed after verification.

### Verification & AC Proof — B5-H02 (v8.4.1 + EventStore 8.2.2)

| ID | Implementation / Surface | Executed Verification | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | [Backlog/10 receipt](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane-result.md#hosted-verification-receipt) & running `b5-h02-reader` | `gh api`, `docker buildx imagetools inspect --raw`, `docker pull --platform linux/amd64` by child digest, `docker inspect`, `docker exec sha256sum`, NuGet `8.2.2` package comparison | **PASS.** Artifact `18478136051` ZIP/JSON hashes, both immutable releases and payload ZIPs, parent OCI index `sha256:8055b3ad...`, pulled and running `linux/amd64` child `sha256:2dcc86bd...`, OCI labels, 7 layers, entrypoint, `deps.json` (`8.2.2`), and running `Hexalith.EventStore.ServiceDefaults.dll` SHA-256 `ed4fa88d...` all matched byte-for-byte. |
| REQ-02 | [API forwarding](../../src/Hexalith.Tenants.Api/Program.cs#L103-L105) & [handler](../../src/Hexalith.Tenants/Queries/Handlers/GetGlobalAdministratorsQueryHandler.cs#L70) | Authorized `GET /api/global-administrators` with `global-administrators:read`, `X-Hexalith-Scope: platform:global-administrators`, and `eventstore:surface=ui` at `pageSize=100` (2 pages) and `pageSize=50` (3 pages) | **PASS.** Every page routed `get-global-administrators` through EventStore `8.2.2` (`QueriesController` -> `SubmitQueryHandler` -> `HandlerAwareQueryRouter` -> `GetGlobalAdministratorsQueryHandler`). Both 2-page (`100` + `1`) and 3-page (`50` + `50` + `1`) opaque-cursor traversals ended with `hasMore=false` and matched all 101 ordered fixture `items[].userId` entries with `0` command dispatches. |
| REQ-04 | [SDK filter (`8.2.2`)](https://github.com/Hexalith/Hexalith.EventStore/blob/8661a6bb00d325b47e5790bdee3bf254c1a3d1ea/src/Hexalith.EventStore.ServiceDefaults/Routing/GeneratedRouteCatalogFilter.cs#L173-L178) & [`ValidateTenant`](https://github.com/Hexalith/Hexalith.EventStore/blob/8661a6bb00d325b47e5790bdee3bf254c1a3d1ea/src/Hexalith.EventStore.ServiceDefaults/Routing/GeneratedRouteCatalogFilter.cs#L319-L335) | Two complete interleaved single-factor denial passes sandwiched between passing `REQ-02` 2-page reads | **PASS.** Both passes produced identical results with zero roster disclosure: no bearer -> `401` (`0` dispatches); missing `global-administrators:read` -> `403` (`0` dispatches); wrong scope `platform:tenants` -> `403` (`0` dispatches); hinted nonmember -> `403` after authoritative native verification (`1` dispatch, `1` authority replay); 4 malformed-scope controls (missing, invalid syntax, reserved `system`, mixed tenant+scope) -> `400` (`0` dispatches); unavailable catalog authority -> `503` (`0` dispatches); declaration drift -> `503` (`0` dispatches); missing route -> `404` (`0` dispatches, distinct from authorization refusal). |
| REQ-05 | [Membership helper](../../docs/quickstart.md#L253-L320) & [`test_bootstrap_handoff.py`](../../tests/scripts/test_bootstrap_handoff.py) | Executed documented `has_admin_membership` directly against unmodified `tenants-api` (10 controls) and through a loopback fault relay over live 2-page reader responses (16 controls); ran `python3 -B tests/scripts/test_bootstrap_handoff.py` | **PASS.** All 26 live fixture controls (and 26/26 supporting script unit tests) matched fail-closed expectations: exact page-2 subject confirmed across 2 current pages (`ProjectionBacked`, one nonempty `X-Hexalith-Projection-Version`, `Current`, `X-Hexalith-Is-Stale=false`), plus compatibility passes for explicit `X-Hexalith-Is-Degraded=false` and absent lifecycle with `X-Hexalith-Is-Stale=false`. Missing subject, case variants, stale page 1 (stopped after 1 dispatch), stale page 2 after page-1 match, final-page projection version change after page-1 or page-2 match, degraded page 2, missing/blank/stray cursors, missing/blank/duplicate version, missing/wrong/duplicate provenance, duplicate lifecycle/stale, absent lifecycle+stale, and contradictory `Current`+`Is-Stale=true` all left membership unconfirmed. Full current vs. stale traversals returned identical 101 entries, with only current confirming membership. |
| REQ-06 | Running `ReceiverSurface` & reflected `/app/Hexalith.Tenants.Api.dll` | Inspected running reader `tenants-api.observation.json` endpoints/operations and reflected `TenantsRestController` actions from `/app/Hexalith.Tenants.Api.dll` without sending any command | **PASS.** Running inventory exposed 30 endpoints (7 generated GET reads, 14 generated command actions, 3 anonymous health probes, 6 internal route-catalog control endpoints) matching the 21 reflected controller actions. `global-administrators-bootstrap-global-admin` remained `ingress: "internal"` with `0` public bootstrap routes and `0` commands sent. |
| REQ-03 & REQ-07 | [Handoff gate](story-supply-the-matching-tenants-rest-reader.md#verification) | Recorded redacted receipt, validated gitlinks (`python3 scripts/validate-story-gitlinks.py` on Backlog/5 story and result), and recorded Operations acceptance [`B5-OPS-01`](#operations-acceptance--v841-b5-ops-01) (`2027-01-02T18:02:27Z`, sole-contributor exception) | **PASS (`reader_handoff: approved`).** Operations verified the tested digest match and the current two-page vs. final-page changed-version traversal comparison under `B5-OPS-01`, lifting reader handoff strictly for Backlog/6 preflight on `tenants-api@sha256:2dcc86bd...` and closing Backlog/5 `done`. |
| Invariants & Boundaries | [Fixture boundaries](story-supply-the-matching-tenants-rest-reader.md#invariants--boundaries) | Verified container image ID, bootstrap flags, zero command count, zero CI/CD or submodule edits, historical `8.3.0 / B5-H01` preserved verbatim, fixture torn down | **PASS.** Isolated Backlog/5 fixture verification only; no Backlog/6 deployment, Backlog/7 bootstrap execution, Folders, or McpCli authorization. |

### Operations acceptance handoff comparison (accepted — B5-OPS-01)

Operations independently confirmed both comparison items below under [`B5-OPS-01`](#operations-acceptance--v841-b5-ops-01) (`2027-01-02T18:02:27Z`, sole-contributor exception), lifting `reader_handoff` to `approved` strictly for Backlog/6 preflight on `tenants-api@sha256:2dcc86bd...`:

1. **Tested digest match:** Receipt artifact [`18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051) (`tenants-gateway.json` SHA-256 `c36ce7cb2ca280ebcab8813135a85c66f35e43da92e96b768420251effb88583`) binds parent OCI index `sha256:8055b3adfcc2d55de0e2d13dcd8b17802b6eecc1273e0347cfa9321608f56a97` to the tested `linux/amd64` reader `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` carrying EventStore `8.2.2` `ServiceDefaults.dll` SHA-256 `ed4fa88d83744445c898d8e22d7b0191b187813e6645fa234718aeb3ff8a3972`.
2. **Two-page current vs. changed-version traversal comparison:** Against the unmodified tested reader, the two-page current traversal (`100` + `1` entries, single nonempty projection version, `ProjectionBacked`, `Current`, `X-Hexalith-Is-Stale=false`, redacted log `f8a736b9c5aa85239ac4fd3fb455954c3a43dc5151ad6701129db7f685bf2a3f`; independently reproduced in corroborating log `b58a41b818f477bab4918a76ba1b64bba38600bc0add02605ca71742d05f5bdd`) confirmed exact membership (`exit 0`, 2 dispatches), whereas the identical two-page traversal whose final page changed projection version left membership unconfirmed (`exit 1`, 2 dispatches) for both page-1 and page-2 matches. Only the first confirms fixture membership.

### Corroborating internal-network fixture verification — v8.4.1 (B5-H02)

**CORROBORATING FIXTURE CHECKS PASSED · READER HANDOFF REMAINS WITHHELD PENDING OPERATIONS ACCEPTANCE · `2027-01-02T17:41:35Z–17:43:12Z` · Fixture reviewer Amelia (`bmad-agent-dev`, automated; Operations acceptance pending).**

An independent disposable-fixture run reproduced every check (`REQ-01`, `REQ-02`, `REQ-04`, `REQ-05`, `REQ-06`) against the exact unmodified `registry.hexalith.com/tenants-api@sha256:2dcc86bd867ed511ed056f79bf0fc316e64d641a019ae1660cbd5a56f6341687` container attached strictly to a Docker `--internal` network (zero external egress, zero published ports on the reader) with `Tenants:BootstrapGlobalAdminEnabled=false`, `Tenants:BootstrapBoundWorkloadEnabled=false`, and `0` commands dispatched. A disposable companion container (`mcr.microsoft.com/dotnet/sdk@sha256:d50f6bd1a60bcc7a16eb0ea542e5663a7ddba5308a35f106c53e5c4465873831`, UID `1654`) ran simulated DAPR state/invocation (`dapr-app-id: eventstore` and `/v1.0/invoke` forms), the `Development` schema-v3 route-catalog coordinator, and byte-matched EventStore `8.2.2` (`eventstore@sha256:2e189dfc...`) and Tenants `8.4.1` (`tenants@sha256:0326df0f...`) assemblies (`65/65` shared DLLs byte-identical; `3/3` EventStore runtime DLLs in `tenants-api` byte-identical to NuGet.org `8.2.2` packages and `eventstore`). All disposable containers, networks, and temp staging directories were removed after the run. Redacted verification log SHA-256: `b58a41b818f477bab4918a76ba1b64bba38600bc0add02605ca71742d05f5bdd` (excludes credentials, personal identifiers, payloads, raw metadata, ETags, and cursors).

| ID | Corroborating Check | Observed Result |
| --- | --- | --- |
| REQ-01 | Fresh download of artifact [`18478136051`](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/53328115591/artifacts/18478136051) and audited payload [`18472625640`](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/53311668236/artifacts/18472625640) (`containers/container-2.tar`), `docker buildx imagetools inspect --raw`, `docker pull --platform linux/amd64`, `docker exec sha256sum` on the running reader, and fresh NuGet.org `8.2.2` downloads (`ServiceDefaults` `8bcf6794...`, `Client` `ee882e15...`, `Contracts` `aeb28aa6...`) | **PASS.** Matched ZIP `b7137f15...`, JSON `c36ce7cb...`, payload `21d8c914...`, `containers/container-2.tar` index `sha256:8055b3ad...` and child `sha256:2dcc86bd...` (7 layers, entrypoint `dotnet /app/Hexalith.Tenants.Api.dll`, `v8.4.1` / `da58cfe0...`), running `/app/Hexalith.EventStore.ServiceDefaults.dll` `ed4fa88d...`, `Client.dll` `0d8067cf...`, `Contracts.dll` `c708185c...`, `Hexalith.Tenants.Api.dll` `b72b5a74...`, and `deps.json` `51fc082a...`. |
| REQ-02 | Authorized `GET /api/global-administrators?pageSize=100` through the `--internal`-network reader with `global-administrators:read`, `eventstore:surface=ui`, `X-Hexalith-Scope: platform:global-administrators` | **PASS.** Routed `get-global-administrators` (`2` dispatches, `2` handler calls, `2` native authority replays and `2` final observations, `0` command dispatches); two `200` pages (`100` + `1`) with opaque non-plaintext continuation ending at `hasMore=false` matched all `101` ordered fixture entries. |
| REQ-04 | `19/19` single-factor controls across two interleaved cycles bracketed by passing `200` reads, plus malformed-scope, unavailable-catalog, and declaration-drift checks with recovery reads | **PASS (`19/19`).** Zero roster disclosure across every refusal. Both cycles: no bearer `401` (`0` dispatches); missing permission `403` (`0`); wrong permission `tenants:read` `403` (`0`); wrong-case permission `Global-Administrators:Read` `403` (`0`); wrong surface `agent` `403` (`0`); wrong scope `platform:tenants` `403` (`0`); hinted nonmember `403` (`1` dispatch, `1` native authority replay + `1` final observation). Malformed scopes (non-platform, missing header, combined `X-Hexalith-Scope` + `X-Hexalith-Tenant`) `400` (`0`); unavailable catalog state store `503` (`0`); sealed generation-2 declaration drift (`global-administrators:read-drifted`) `503` (`0`). |
| REQ-05 | Documented `docs/quickstart.md` Bash `has_admin_membership` driven through a loopback relay against the running `--internal`-network reader (`26` live controls), plus `run-with-temp python3 -B tests/scripts/test_bootstrap_handoff.py` (`26/26` passed) | **PASS (`26/26` live + `26/26` script tests).** Exact page-2 and page-1 matches confirmed (`2` pages); absent and case-only subjects unconfirmed (`2` pages); stale fixture with identical `101` entries unconfirmed (`1` page); handler-emitted final-page version change unconfirmed for page-1 and page-2 matches (`2` pages); handler-emitted stale page 2 unconfirmed (`2` pages); compatibility controls (absent lifecycle with `X-Hexalith-Is-Stale=false`, explicit `X-Hexalith-Is-Degraded=false`) confirmed (`2` pages); all `14` relay fault controls after page-1 match (missing continuation, degraded flag/lifecycle, missing/wrong provenance, missing/blank version, duplicate version/provenance/lifecycle/is-stale/is-degraded, absent lifecycle+stale, contradictory `Current`+`Is-Stale=true`) unconfirmed. |
| REQ-06 | Compared running `tenants-api-1.observation.json` (`ReceiverSurface` + `Operations`) against `ilspycmd` decompilation of `/app/Hexalith.Tenants.Api.dll` | **PASS.** `30` runtime endpoints (`7` admitted generated GET reads, `14` generated command actions, `6` internal route-catalog controls, `3` health probes); `0` public routes map to `BootstrapGlobalAdmin` (`ingress: "internal"` in catalog operations); `0` commands dispatched total. |
| REQ-03 & REQ-07 | Gate enforcement, redacted recording, and gitlink validation | **WITHHELD PENDING OPERATIONS ACCEPTANCE.** Both independent runs (`f8a736b9...` and `b58a41b8...`) confirm every technical check on `tenants-api@sha256:2dcc86bd...`; `reader_handoff` stays `withheld` and Backlog/6, Backlog/7, Folders, and McpCli holds remain intact until Operations records acceptance. |

### Independent medium two-pass review — v8.4.1 (B5-H02)

An independent medium two-pass review (fresh read-only subagent on the session model; no external `review_model` override) audited the `B5-H02` result changes (`c8e2a18e` through working tree), Backlog/10 receipt bindings, `docs/quickstart.md`, `tests/scripts/test_bootstrap_handoff.py`, `src/Hexalith.Tenants.Api/Program.cs`, `src/Hexalith.Tenants/Queries/Handlers/GetGlobalAdministratorsQueryHandler.cs`, pinned EventStore `8.2.2` `GeneratedRouteCatalogFilter.cs`, the corroborating fixture harness (`verify_b5_v841.py`, `Program.cs`, `FixtureGateway.csproj`), and redacted log `b58a41b818f477bab4918a76ba1b64bba38600bc0add02605ca71742d05f5bdd`. It verified all `REQ-01`–`REQ-07` coverage, SHA-256 bindings, redaction, bootstrap/network invariants, and verbatim preservation of the historical `8.3.0 / B5-H01` record, and raised three documentation findings (one Medium, two Low), all confirmed and resolved in one pass with zero findings rejected:

1. **Medium (resolved):** Corrected four source/doc line-number citations in `Verification & AC Proof — B5-H02` (`Program.cs#L103-L105`, `GeneratedRouteCatalogFilter.cs#L173-L178` & `#L319-L335`, and `docs/quickstart.md#L253-L320`).
2. **Low (resolved):** Promoted the historical boundary marker to level-2 (`## Historical 8.3.0 / B5-H01 record (preserved verbatim)`) and separated the current `## File List` below a horizontal-rule current-record divider.
3. **Low (resolved):** Added a one-line leading status pointer under `## Owner decision for v8.4.1 fixture verification (run 53328115591)` while keeping the recorded `2027-01-02T17:14:43Z` `B5-H02` decision body intact.

*Coverage limits:* As a read-only diff review, the reviewer did not re-execute live Docker/OCI pulls, GitHub/NuGet downloads, `verify_b5_v841.py`, or `test_bootstrap_handoff.py`; the earlier `34343cb1` run's disposable script/log (`f8a736b9...`) was outside the workspace; the `65/65` shared-DLL count was verified in build output rather than serialized in `b58a41b8...`; and Operations acceptance (`REQ-03`/`REQ-07`), hosted deployment (`Backlog/6`), hosted proof (`Backlog/7`), and full module CI remain `NOT VERIFIED` for this fixture-only change.

---

## Historical 8.3.0 / B5-H01 record (preserved verbatim)

## Owner decision for fixture verification

**[Reader handoff remains blocked](#fixture-verdict).** After approval, the reader returned 503 for two required access checks.

**2026-12-27 21:25 UTC · B5-H01 · Approved for Backlog/5 fixture verification only.** The sole contributor who dispatched [CiCd run 52170565948, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52170565948/attempts/1) approved the eight passing checks in [artifact 18000476217](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52170565948/artifacts/18000476217), waived independent Release Operations review for this attempt alone and accepted the risk of self-approval. No independent human review occurred. This exception excludes every other attempt and any changed artifact.

The owner separately confirmed that Registry Operations verified pull-only access to `tenants`, `tenants-api` and `eventstore` for this attempt, with no write or admin grants. The [CiCd receipt](https://github.com/Hexalith/Hexalith.CiCd/blob/9c061566a2a9912abfdaf37f5677615a68140e68/_bmad-output/initiative-cicd/verify-tenants-gateway-result.md) records the dispatch attestation. The uploaded JSON still reports `clearance: withheld` and `reviewer: pending independent review`.

## Comparison with Backlog/9

The [earlier owner exception B9-H01](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#owner-sign-off-and-sole-contributor-exception) remains limited to [run 52169746311, attempt 1](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52169746311/attempts/1) and [artifact 18000490618](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/52169746311/artifacts/18000490618).

Both ZIP hashes matched GitHub. The earlier ZIP and JSON hashes matched Backlog/9. The new receipt at 2026-12-27 20:59:57 UTC has the following SHA-256 values.

| File | SHA-256 |
| --- | --- |
| Artifact 18000476217 ZIP | `d344f48173f8b58d1c3b770573229221645f22a4550a3bc26f59c3e563d20b85` |
| `tenants-gateway.json` | `b320d73abf11b895d3cb1352c84ceb8c0a1a534abafd545d97782e8a2bb965bf` |

Only the run URL, UTC timestamps and workflow revision changed in the JSON. The [corrected verifier](https://github.com/Hexalith/Hexalith.CiCd/compare/2e01877aec76f386a281b0f2f5ab60d6ec62e7a8...fe7385f62d6ff57f85a897351d2d49b9c56fd7bf) also rejects missing, duplicate or conflicting release declarations. Both immutable releases matched their source commits, CI and publication runs, payload IDs and hashes, and exact container lists.

All eight results match the [Backlog/9 evidence](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#hosted-verification-receipt). They cover both releases, Tenants 8.3.0 Contracts and Server package hashes and commits, the restore resolving all five EventStore dependencies to 8.1.0, and all three `linux/amd64` images, including parent and child digests, labels, entrypoints and 21 layers.

## Fixture verdict

**WITHHELD · REQ-04 failed · 2026-12-27 21:53:18–21:54:27 UTC · Fixture reviewer Codex.** The same authorized reader returned HTTP 503 without read permission and for the wrong platform scope. Neither response contained roster data. Both failures repeated between successful reads. The [verification criteria](story-supply-the-matching-tenants-rest-reader.md#verification) exclude service failures as evidence of denial.

The [owner decision](#owner-decision-for-fixture-verification) and [Backlog/9 receipt](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#owner-approval-for-run-52170565948) identify the same artifact. A fresh download matched both hashes above. [Tenants v8.3.0](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.3.0), [CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52153999707) and [publication](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151/job/161293150669) matched revision `af1710e947f07d5ce9246f918215cc526302d271`. [Payload 17996026881](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/52159776151/artifacts/17996026881) matched SHA-256 `aac4641ff2251e45c2348a5ac6663b21e328683f64e5c0a5647506974e946b24` and the receipt maps the API to `containers/container-2.tar`.

- The raw OCI index SHA-256 was `ea8159b6f469b7ea3bb7b365ec41494b24e80fbfb2c59c7171df13c889d9b308`. The pull and running container matched `registry.hexalith.com/tenants-api@sha256:0898e35c7fdc06726a4b2f3ff267a22f164187e185399a245ef718bafaf6a64a` on `linux/amd64`.
- OCI source `https://github.com/Hexalith/Hexalith.Tenants`, version `8.3.0`, full revision, seven layers and entrypoint `dotnet /app/Hexalith.Tenants.Api.dll` matched. The API dependency manifest lists EventStore Client, Contracts and ServiceDefaults at `8.1.0`. All five EventStore dependencies in the hosted restore resolved to `8.1.0`.

The unmodified reader ran on an internal Docker network with both Tenants bootstrap flags false. The disposable fixture used a development route catalog, simulated Dapr transport and catalog storage, and byte-matched assemblies from the approved EventStore and Tenants children. It reloaded a synthetic grant list and separate projection from fixture files for each query. The released authority replayed synthetic events and checked the final observation. This tests reader behavior only. An initial setup omitted the gateway query destination and returned 500. The measured runs used a fresh catalog with that operation registered.

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | [Hosted images](story-verify-tenants-8-3-0-and-eventstore-8-1-0-artifacts-in-the-hosted-lane-result.md#hosted-container-verification-req-01-req-04-req-05) | `gh api`, `docker buildx imagetools inspect --raw`, `docker pull --platform linux/amd64` by child digest, `docker inspect`, `python3 -Bu compare.py` | **PASS.** Receipt, release, index, runtime child, labels and SDK matched. |
| REQ-02 | [API forwarding](../../src/Hexalith.Tenants.Api/Program.cs#L100) and [handler](../../src/Hexalith.Tenants/Queries/Handlers/GetGlobalAdministratorsQueryHandler.cs#L70) | `python3 -Bu verify.py` sent `GET /api/global-administrators` with `global-administrators:read` and `X-Hexalith-Scope: platform:global-administrators` | **PASS.** EventStore received `get-global-administrators` at `POST /api/v1/queries`. Its controller, submit handler and router reached the domain handler. Two 200 pages matched all 101 ordered entries, 100 then one, using the opaque continuation through terminal `hasMore=false`. |
| REQ-03 | [Handoff rule](story-supply-the-matching-tenants-rest-reader.md#requirements) | Applied the gate to the failing run | **PASS.** Withheld. Domain image, packages, tag alone, local builds and mismatched or unverified inputs cannot qualify. No missing publication or digest mismatch found. |
| REQ-04 | [SDK filter](https://github.com/Hexalith/Hexalith.EventStore/blob/9a7bdde3d0a35aca1f08101754628cdf54eaeacf/src/Hexalith.EventStore.ServiceDefaults/Routing/GeneratedRouteCatalogFilter.cs#L304-L313) and [generated action](https://github.com/Hexalith/Hexalith.EventStore/blob/9a7bdde3d0a35aca1f08101754628cdf54eaeacf/src/Hexalith.EventStore.RestApi.Generators/RestApiControllerEmitter.cs#L1067-L1075) | Two refusal sequences and a separate gateway count comparison | **FAIL.** An unauthenticated GET returned 401. Missing read permission and `platform:tenants` each gave 503 before gateway dispatch. The filter returns false for either mismatch and the generated action maps false to 503. The hinted nonmember gave 403 after one authority replay. All four responses excluded roster data. |
| REQ-05 | [Membership helper](../../docs/quickstart.md#L289) | Ran the documented helper through a loopback relay against the reader. Compared current, stale and changed-version fixture responses. | **PASS.** All 17 controls agreed with expected membership. See below. |
| REQ-06 | [Runtime endpoint mapping](../../src/Hexalith.Tenants.Api/Program.cs#L133) | Compared the running catalog receiver inventory with the pulled DLL via `ilspycmd` | **PASS.** 30 endpoints included seven generated reads and 14 command actions. No public mapping to `BootstrapGlobalAdmin`. No command sent. |
| REQ-07 | [Receipt conditions](story-supply-the-matching-tenants-rest-reader.md#verification) | Recompared the running hash and two-page results | **WITHHELD.** Redacted failure record only. Operations acceptance and independent comparison remain unverified. |
| Invariants & Boundaries | [Fixture boundaries](story-supply-the-matching-tenants-rest-reader.md#invariants--boundaries) | Checked effective flags, image identities, unchanged synthetic source and command count. Removed the fixture. | **PASS for fixture isolation.** No hosted deployment, bootstrap, release, package or workflow changes by this verification. |

### Membership controls

The current roster confirmed the exact page-two subject with `ProjectionBacked`, one nonempty version, `Current` and stale false. Full current and stale traversals yielded identical entries. A stale first page stopped confirmation immediately. A changed final version or stale final page invalidated a page-one match. A missing subject and a case-only variant each failed after both pages.

The relay varied otherwise valid responses to test consumer behavior. A missing continuation, degraded flag, absent or blank version, duplicate version, missing or different provenance, missing lifecycle with no stale flag, and a stale flag contradicting current lifecycle each prevented confirmation. Explicit degradation false and absent lifecycle with stale false both passed.

### Verification limits

The disposable `verify.py` exited 1 on REQ-04. The separate count check in `compare.py` exited 0 after reproducing the failures. Redacted log `tenants-b5-52170565948-1-fixture.log` SHA-256 is `e7aa33d34b94a2c057b52341369b80d4a8f02d81cec7f39522b89d9396079780`. The supporting `run-with-temp python3 -B tests/scripts/test_bootstrap_handoff.py` passed 24 tests.

`skopeo inspect --raw docker://registry.hexalith.com/tenants-api:8.3.0` returned `authentication required`. Docker, which had already pulled the child, retrieved both raw manifests with `docker buildx imagetools inspect --raw`. Their SHA-256 values matched the approved index and child. No credential changes were made.

`python3 scripts/validate-story-gitlinks.py _bmad-output/backlog/story-supply-the-matching-tenants-rest-reader.md` failed with six misstated targets after concurrent changes to Builds, CiCd, EventStore, FrontComposer, Memories and Platform. Running the same command on `_bmad-output/backlog/story-supply-the-matching-tenants-rest-reader-result.md` reported those six changes as undeclared. Both files passed with `--ref 21bf1c3f` at the starting commit. The verification left the concurrent changes untouched.

## Corroborating Kestrel probe verification

**2026-12-27 21:51 UTC · BLOCKED · REQ-04.** An independent Kestrel probe decision supersedes the pending checks in the story’s December 27 fixture note and reproduced the same REQ-04 failure: the reader returned HTTP 503 for a persisted administrator without read permission and for the same administrator with the wrong canonical platform scope. Neither request reached the loopback gateway or returned roster data. A service failure cannot establish denial.

| Verified input | SHA-256 |
| --- | --- |
| Release ZIP | `aac4641ff2251e45c2348a5ac6663b21e328683f64e5c0a5647506974e946b24` |
| Reader index | `ea8159b6f469b7ea3bb7b365ec41494b24e80fbfb2c59c7171df13c889d9b308` |
| Reader linux/amd64 | `registry.hexalith.com/tenants-api@sha256:0898e35c7fdc06726a4b2f3ff267a22f164187e185399a245ef718bafaf6a64a` |
| Loaded Hexalith.Tenants.Api.dll | `efaba247790a955d5aca1200a2d8af31e40cfe2d147c9c73240ced666df20f48` |
| Redacted probe outcomes | `882acf6acab8cf599e93475bc85ee2beccf3e2ed31be63fa0b04954ef1232901` |
| Replay bundle | `245efd6555ccf439ab2e0afc1d1499b2584a2b018a872501038efede3d103213` |

### Fixture and diagnosis

The disposable .NET 11 Kestrel probe used the release child application files. All 49 reader DLLs matched the fixture output byte for byte. Only the probe was compiled. The Development fixture registered the SDK GeneratedRouteCatalogFilter with the isolated authority (Probe.cs lines 82–96), following TenantsApiGeneratedControllerTests.cs. It supplied an isolated catalog, signed test identities, an independent native event stream and a read-only projection. A loopback HTTP endpoint replaced Dapr transport. It used the real EventStore 8.1.0 query controller, handler-aware router and Tenants handler. The probe did not start a domain host, enable bootstrap, send a command or access shared state. This check covers the application binaries on the local runtime. It does not establish hosted reachability or live membership.

The pinned [EventStore filter](https://github.com/Hexalith/Hexalith.EventStore/blob/9a7bdde3d0a35aca1f08101754628cdf54eaeacf/src/Hexalith.EventStore.ServiceDefaults/Routing/GeneratedRouteCatalogFilter.cs#L304-L320) returns false on a platform namespace or permission mismatch. The [generated action](https://github.com/Hexalith/Hexalith.EventStore/blob/9a7bdde3d0a35aca1f08101754628cdf54eaeacf/src/Hexalith.EventStore.RestApi.Generators/RestApiControllerEmitter.cs#L1067-L1075) maps false to 503. The surface-policy refusal marker is set only after those checks.

### Probe verification & AC proof

Probe line references identify the separate tenants-reader-830-replay.zip bundle. Running `run-with-temp bash replay.sh /path/to/tenants.zip` reproduced the same two failures and outcome hash. The probe exited 1. The repository command `python3 -B tests/scripts/test_bootstrap_handoff.py` passed 24 tests.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | Probe.cs:23 and release records above | SHA-256, OCI descriptor and label checks, dependency and loaded-file comparisons | PASS. Release, parent, child, seven layers, source, full revision, version and host match. |
| REQ-02 | Probe.cs:40,111 | Scoped GET /api/global-administrators with global-administrators:read and X-Hexalith-Scope platform:global-administrators | PASS. Two get-global-administrators dispatches returned 100 then 1 exact entries with opaque continuation and terminal hasMore=false. |
| REQ-03 | This result, line 4 | `tickets.py mark` and decision review | BLOCKED. No artifact substitution or handoff. |
| REQ-04 | Probe.cs:135 | Four single-factor HTTP controls | FAIL. No bearer 401. Missing permission 503. Wrong scope platform:tenants 503. Hinted nonmember 403 after a native read. No roster in any response. |
| REQ-05 | docs/quickstart.md:253, tests/scripts/test_bootstrap_handoff.py:288,310,329,334 and Probe.cs:147 | Bash membership helper against Kestrel and loopback fault tests | PASS. Exact last-page match confirmed on current, projection-backed pages sharing one version. Case variant, absence, stale roster, changed final version with either match position, missing continuation, degraded, missing and duplicate headers all failed closed. |
| REQ-06 | Probe.cs:101 | Enumerate EndpointDataSource and inspect route patterns, actions and contract types | PASS. 24 endpoints, 21 controller actions, no bootstrap mapping. |
| REQ-07 | This result, line 11 | Review release decision | WITHHELD. This is a failure record. Operations comparison and acceptance remain NOT VERIFIED. |
| Invariants & Boundaries | Probe.cs:27 and git diff | Inspect isolated fixture and changed paths | Bootstrap disabled. No release, package, workflow or gitlink changes. |

## Review

The medium two-pass AI review of the container fixture confirmed the hold against the pinned SDK, fixture log, membership helper and hosted receipts. One low finding concerned the historical pending status in the story. The linked owner decision now leads with the current verdict. No findings rejected. The reviewer did not repeat the live pulls or inspect the disposable fixture, registry grants or Operations acceptance.

The medium two-pass technical reviewer of the Kestrel probe also confirmed both 503 responses, the pinned source paths, 49 application DLL comparisons and the evidence hashes, and found no pagination regression. This review grants no release authority. The reviewer requested clearer fixture registration and a current status note; this result records both because the ticket text stays immutable, and no findings were rejected. The new seven second-page cases in `tests/scripts/test_bootstrap_handoff.py` all failed against a disposable copy that returned success on the first match while the unmodified helper passed. The story and result passed `python3 -B scripts/validate-story-gitlinks.py` on that branch and the change passed `git diff --check`. Hosted deployment and full module CI remain NOT VERIFIED for this fixture change.

## Remaining gates

EventStore owns the generated response mapping. The release owner and EventStore maintainer must resolve the two refusal responses, require explicit access refusals for both failing controls, and repeat all reader checks before Operations handoff. Any replacement cohort needs an explicit owner decision and repeat provenance and fixture verification. Keep the reader handoff withheld until every check passes and Operations compares the tested digest and the current and changed-version runs.

[Isolated deployment](story-prepare-the-isolated-delegated-bootstrap-deployment.md#verification) and [bootstrap and independent hosted proof](story-prove-hosted-delegated-authority-and-record-the-receipt.md#verification) retain their own gates. [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) stays open. Folders 5.13/5.14 and McpCli 6.1 remain held for the hosted proof, a separately verified Folders release built on EventStore 8.1.0 and their own approvals.

---

<!-- Current Backlog/5 gitlink inventory through 425f6d1a (end of preserved historical 8.3.0 / B5-H01 record above). -->

## File List

Backlog/5 changes no submodule pointers. Separate repository maintenance, CiCd deliveries, and the `425f6d1a` non-pinned submodule sync moved all ten pointers from `5a4ab8db` to current `main` (`425f6d1a`), keeping `references/Hexalith.Builds` at `v6.28.1` (`53d21932`) and `references/Hexalith.EventStore` at `v8.2.2` (`8661a6bb`).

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

| Gitlink | At `5a4ab8db` | At `425f6d1a` |
| --- | --- | --- |
| `references/Hexalith.AI.Tools` | `709344a401a184f6c8b7c22073cf72ec957b4886` | `f133fbbb8c3b1467ec6addb23c977284c4e47fea` |
| `references/Hexalith.Builds` | `4abb324547789db4f304f0a56fda67b3f90f1866` | `53d21932f6253cf6ce6c85e779bed23add91091d` |
| `references/Hexalith.CiCd` | `e35be0d4a455a0e338b759aa7295623d631954ce` | `dfc3c571962978d931941543751da7069167bb5e` |
| `references/Hexalith.Commons` | `80bf9cabb3cdbfef407980dd8daa0a1184e0e135` | `5b85e3d7f7058a20a8ecb1ab5cdd79ae066faa4b` |
| `references/Hexalith.EventStore` | `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` |
| `references/Hexalith.FrontComposer` | `c5452b1d325d2df32677649a430eb75595533c2b` | `dec50e3b3a7e38a3855bfa5e65584552f5c7aa90` |
| `references/Hexalith.McpCli` | `ec3c91586d5095e35a9cc12a84879f036ebc9d84` | `f031186f5d0d8ebbb24d4b50b81fcb99c3f2701b` |
| `references/Hexalith.Memories` | `a276183a4dcd3d92202ba6265d991620ff904448` | `b5a8548e486399bd58efdb18177dcf0a8f97443c` |
| `references/Hexalith.Platform` | `576d6c5b7fe237a3176a74459b602c9fd758045d` | `4f54bc9b4f61267154c8bcd17875194ef3d3cdd9` |
| `references/Hexalith.PolymorphicSerializations` | `16f3f35283bddfb225d780d2a375dfdfc30e562d` | `2d74cc1a934e916cc8a86fa8e60602d37d7bae06` |
