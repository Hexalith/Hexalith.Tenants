---
title: "Supply the matching Tenants REST reader"
ticket: 5
status: blocked
baseline_revision: "5a4ab8dbf3eb71f5f2d06cb523b9324a3918a7b6"
artifact_clearance: approved
artifact_clearance_scope: "Backlog/5 fixture verification only, run 52170565948, attempt 1, artifact 18000476217"
independent_review: waived_by_owner
reader_handoff: withheld
blocked_at: "2026-12-27"
blocked_reason: "REQ-04 failed. The approved reader returned HTTP 503 for missing read permission and for the wrong platform scope. Handoff withheld."
---

## Owner decision for fixture verification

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

## Remaining gates

Verify `registry.hexalith.com/tenants-api@sha256:0898e35c7fdc06726a4b2f3ff267a22f164187e185399a245ef718bafaf6a64a` on a separate fixture with bootstrap disabled. All [reader checks](story-supply-the-matching-tenants-rest-reader.md#verification) remain pending. Withhold handoff until every check passes and Operations receives the redacted evidence.

[Isolated deployment](story-prepare-the-isolated-delegated-bootstrap-deployment.md#verification) and [bootstrap and independent hosted proof](story-prove-hosted-delegated-authority-and-record-the-receipt.md#verification) retain their own gates. [EventStore #455](https://github.com/Hexalith/Hexalith.EventStore/issues/455) stays open. Folders 5.13/5.14 and McpCli 6.1 remain held for the hosted proof, a separately verified Folders release built on EventStore 8.1.0 and their own approvals.
