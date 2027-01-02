---
title: "Requalify Tenants and EventStore artifacts in the hosted lane"
ticket: 10
status: draft
baseline_revision: "ecd9ccd5bece180e858c4b98e35230fd00cfd8ae"
blocked_at: "2027-01-02"
blocked_reason: "Await Backlog/11 release clearance and release-owner handoff of the forthcoming EventStore 8.2.2-based Tenants successor (latest Hexalith packages) paired with EventStore 8.2.2 (8661a6bb), a matching CiCd verifier revision and fresh pull-only attestation. Both bootstrap flags stay disabled."
---

The [target pair](story-requalify-tenants-and-eventstore-artifacts-in-the-hosted-lane.md#publication-prerequisite) is the forthcoming `EventStore 8.2.2`-based immutable Tenants successor paired with `EventStore 8.2.2` (`8661a6bb`) under the owner's 2 January 2027 latest-packages policy (all consumed Hexalith packages at latest published versions; `v8.3.1` and `v8.4.0` excluded). No hosted dispatch or approval.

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
