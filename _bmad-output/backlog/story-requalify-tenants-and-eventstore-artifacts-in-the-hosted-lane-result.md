---
title: "Requalify Tenants and EventStore artifacts in the hosted lane"
ticket: 10
status: draft
baseline_revision: "ecd9ccd5bece180e858c4b98e35230fd00cfd8ae"
blocked_at: "2026-12-31"
blocked_reason: "Await Backlog/11 release clearance and selection of the published Tenants successor with EventStore 8.2.2, a matching CiCd verifier and fresh pull-only attestation. Both bootstrap flags stay disabled."
---

The [target pair and file list](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#publication-prerequisite) changed on 2 January 2027. No hosted dispatch or approval.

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
