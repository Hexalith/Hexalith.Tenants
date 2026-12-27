---
title: Use the Builds catalog for Tenants package defaults
ticket: ""
source: "_bmad-output/initiative-tenants/spec-catalog-package-defaults.md"
status: built
interactive: true
review: medium
baseline_revision: "96a5af952ecfc96dad3da52c708c0228bb282189"
---

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | Directory.Build.props:4–14 | `dotnet build Hexalith.Tenants.Standalone.slnx -c Release -m:1 -nr:false` and sibling domain build | Standalone selected EventStore 8.0.0 and McpCli 6.0.4 with six CS0618 warnings. Sibling restored 8.1.0 and 6.0.5. Both builds passed. The alternate catalog fixture verified all five package families. |
| REQ-02 | scripts/prepare-bootstrap-compatibility.sh:19–26, scripts/verify-catalog-package-consumer.py:88–112 | `bash scripts/prepare-bootstrap-compatibility.sh --check`, `shipping_runtime_evidence` and `python3 tests/scripts/test_catalog_package_consumer.py` | Matched the catalog producer and four runtime manifests in a disposable copy. All 27 consumer tests passed. |
| REQ-03 | Directory.Build.targets:128–132 | `test_tenants_uses_the_imported_package_catalog` and filtered Release Contracts tests | Rejected missing and obsolete SDK selections. The five .NET cases for the catalog default and local floor passed. |
| INV-1 | Directory.Build.targets:6,38–41,95–99 | `python3 tests/scripts/test_eventstore_cohort_compilation.py`, `python3 tests/scripts/test_hosted_package_profile.py` and `PackageGovernanceTests` | Both compilation tests and both hosted profile tests passed. All 488 governance tests passed with no skips before the final compatibility guard adjustment. The five affected default and floor cases passed again after it. |
| INV-2 | Directory.Build.targets:95–99, scripts/verify-catalog-package-consumer.py:107–113 | `python3 tests/scripts/test_catalog_artifact_guards.py` and `scripts/verify-catalog-package-consumer.py` against fresh Contracts and Server archives | All eight guard tests passed. The isolated consumer found 27 routes, 27 operations and 16 adapters. |

## Review

The independent medium review identified three issues. The compilation test now reads McpCli from Builds. The package guard rejects an explicit EventStore 8.1.0 compatibility selection paired with the standalone McpCli 6.0.4 default. The hosted check still requires a matching EventStore checkout.

Per user direction both gitlinks remain unchanged. The checked-in host at `9a7bdde3` fails `verified_host_revision` for the pinned catalog. In a disposable copy at `2ecaf16c`, the catalog, restored Aspire package, gateway assembly versions and four runtime manifests agreed. Live hosted suites were not run.

A concurrent process committed the product changes, tests, guide and spec as `5c4217fe`. Local verification used working-tree copies. The fresh package receipt records the pre-commit base `ff78c645`. No release was published by this task.
