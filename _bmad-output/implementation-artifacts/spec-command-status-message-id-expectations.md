---
title: 'Match command status expectations to the Gateway message ID contract'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Two supplemental command API cases expect HTTP 200 when the persisted status record has no message ID or has an ID different from the one requested. The pinned EventStore Gateway returns HTTP 404 in both cases.

**Approach:** Update `CommandStatusContractInvalidProducerProofWithholdsCommittedSequence` in `tests/Hexalith.Tenants.IntegrationTests/CommandApiRuntimeIntegrationTests.cs` to expect 404 for those two inputs. Keep the existing proof assertion and all other expectations. Leave production code and dependency pins unchanged.

</frozen-after-approval>

## Implementation Notes

- At pinned EventStore revision `42b26f35bb92078f1f404ee731b2e0c2605cb83e`, `CommandStatusController.GetStatus` compares the stored and requested message IDs ordinally before returning status. A null or mismatched stored ID falls through to `CommandStatusNotFound`.
- The published EventStore Gateway 5.8.0 still has a direct-record fallback that returns 200 for those two inputs. The existing source-reference build symbol selects the 404 expectation only for the pinned source. All other HTTP expectations are unchanged.
- The existing assertion that invalid proof never supplies a committed event sequence still runs for every case.
- Verification uses `dotnet tests/Hexalith.Tenants.IntegrationTests/bin/Debug/net11.0/Hexalith.Tenants.IntegrationTests.dll -class Hexalith.Tenants.IntegrationTests.CommandApiRuntimeIntegrationTests -nocolor` after each lane's Debug build. The published package lane passed 200/200.
- The first source-lane run passed both corrected cases and returned one unrelated HTTP 500 in `Commands_endpoint_accepts_AddUserToTenant_and_routes_story_payload`. The AddUserToTenant test and all 18 command-status contract cases then passed in a focused run.
- The full pinned-source rerun passed 200/200. The intermittent AddUserToTenant failure did not recur.

## Review Triage Log

- Low, patched. The missing and wrong ID fixtures now verify the Gateway actually reads the seeded status-store key.
- Low, patched. The 404 cases now verify that the UI reports pending without verified command identity.
- Low, patched. The implementation notes distinguish the published Gateway version from the pinned source and record verification separately.
