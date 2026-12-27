---
title: Use the Builds catalog for Tenants package defaults
source: User report of a stale EventStore default in Tenants
baseline_commit: 96a5af952ecfc96dad3da52c708c0228bb282189
references:
  - _bmad-output/initiative-tenants/architecture-tenants/architecture-tenants.md
  - docs/development-route-catalog.md
---

## Intent & Invariants

Let the imported Hexalith.Builds catalog select the Hexalith package versions for Tenants.

1. INV-1. Tenants shall leave source mappings and explicit qualified overrides intact.
2. INV-2. Tenants shall retain package validation and historical archive compatibility.

Out of scope are dependency upgrades and changes to runtime behavior. The Builds gitlink and CI configuration must stay unchanged.

## Requirements

1. REQ-01. When no override is supplied, Tenants shall take EventStore, McpCli, FrontComposer, Memories and PolymorphicSerializations versions from the selected Builds catalog.
2. REQ-02. When the selected catalog changes, package validation and hosted test setup shall follow the catalog's EventStore and McpCli selections.
3. REQ-03. If the catalog lacks a required version or selects an unsupported version below the recovery floor, package builds shall fail without substituting a local default.

## Verification

- REQ-01 and INV-1. Compare MSBuild properties and package items in standalone and sibling layouts. Run PackageGovernanceTests and the catalog artifact tests.
- REQ-02 and INV-2. Check hosted source selection, build Release packages and run the catalog consumer and pack tests with valid and mismatched versions.
- REQ-03. Exercise missing and below-floor selections in an isolated MSBuild fixture.
