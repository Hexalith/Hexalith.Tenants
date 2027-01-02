---
title: "Requalify Tenants and EventStore artifacts in the hosted lane"
ticket: 10
status: draft
baseline_revision: "ecd9ccd5bece180e858c4b98e35230fd00cfd8ae"
blocked_at: "2027-01-02"
blocked_reason: "Backlog/11 closed done (v8.4.1 + EventStore 8.2.2) and Hexalith.CiCd verifier d26a1bd3 verified on main (071301b0). Await fresh Registry Operations pull-only confirmation (REQ-01) before hosted dispatch. Both bootstrap flags stay disabled."
---

The [selected pair](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#publication-prerequisite) is immutable `Hexalith.Tenants v8.4.1` (`da58cfe0`) paired with `Hexalith.EventStore v8.2.2` (`8661a6bb`), handed off via Backlog/11 (`076669e0`, closed `done`) and pinned in `Hexalith.CiCd` verifier revision [`d26a1bd382b6a8f13597a893dcee763d06e6ef14`](https://github.com/Hexalith/Hexalith.CiCd/commit/d26a1bd382b6a8f13597a893dcee763d06e6ef14) (live on `main` at `071301b0`; `v8.3.1` and `v8.4.0` remain excluded). Awaiting only fresh Registry Operations pull-only attestation (`REQ-01`) before hosted dispatch; no hosted dispatch or approval yet.

## Historical file list

Prior repository maintenance from `ecd9ccd5` to `25ce2e27` accounts for the following gitlinks. This replan changes no dependencies.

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

CiCd delivered Builds 6.27.1 separately in `fcf4c3ab`. The December checkout used its EventStore 8.2.0 catalog.

| Gitlink | At `25ce2e27` | At `fcf4c3ab` |
| --- | --- | --- |
| `references/Hexalith.Builds` | `1d72b6423af72badf922eec5fa673f1051e550dd` | `2d3665a65ca6647b57537dffa4351f0e4e8e659d` |
