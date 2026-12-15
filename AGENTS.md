# AI Assistant Instructions

This is a location-independent baseline. Its normalized text is intentionally
shared by Codex, Claude, Cursor, and GitHub Copilot entry points in the
superproject and its root-declared submodules. It contains shared safeguards
only; repository documentation and configuration remain authoritative for
repository-specific rules.

## Required Hexalith LLM Baseline

Before working in a Hexalith repository, locate, read, and follow
`hexalith-llm-instructions.md`.

- If the current repository contains that file at its root, read that copy.
- Otherwise, use `git rev-parse --show-superproject-working-tree` to locate an
  enclosing superproject. When it returns no path, use the current repository
  root as the workspace. Then read
  `<workspace>/references/Hexalith.AI.Tools/hexalith-llm-instructions.md`.
- Before using that workspace copy, confirm its root `.gitmodules` declares
  `references/Hexalith.AI.Tools` as a root submodule.
- Do not initialize or update a nested submodule to locate this file. If no
  permitted location exists, stop and report the missing baseline as a blocker.

## Working in a Repository

- Work from the repository that owns the change.
- Before changing code, configuration, data, or documentation, inspect the
  relevant tracked repository guidance and configuration, including build files,
  `.editorconfig`, `.gitattributes`, tests, and architecture documentation.
- Preserve user changes. Do not revert, overwrite, clean, stage, commit, push,
  branch, or update dependencies unless the task explicitly requires it.
- Validate changes with the narrowest relevant checks and report any blocker
  with the exact command and result.

## Agent Skills

- A repository-local agent skill is a `SKILL.md` manifest and its supporting
  files.
- Never discover, load, or execute an agent skill located in a repository's
  `references/` directory. This restriction does not prevent reading ordinary
  source files or documentation in that directory when the task requires it.
- If a requested skill is available only from `references/`, explain that it is
  unavailable and use an allowed alternative.

## Git and Submodules

- Before Git work, inspect the current repository's branch, working tree,
  remotes, and recent history.
- Any commit message an assistant creates, suggests, or uses, including Claude,
  Codex, Cursor, GitHub Copilot, and supported Visual Studio Copilot commit-message
  generation, must follow Conventional Commits and satisfy both the owning
  repository's effective commitlint policy and its tracked Git guidance.
- Before presenting or using a message, an assistant capable of running repository tooling must validate the exact full candidate with the owning repository's pinned commitlint CLI and preserve successful validation evidence.
  If validation rejects the candidate, report the rule violations, revise the message, and revalidate it; if the validator cannot run, report the exact command and blocker and do not present or use the candidate until validation succeeds. Never bypass commit validation.
- When repository instructions are enabled, Visual Studio 2026 version 18.6 and later reads `.github/copilot-instructions.md`; older, disabled, or unsupported cases are not controlled by this file.
  These instructions guide generation but cannot execute commitlint or guarantee compliance; the installed commit-message hook and blocking CI commitlint gate remain enforcement layers.
- In an umbrella workspace, initialize or update only dependencies declared by
  the top-level workspace `.gitmodules` file.
- Never initialize or update a submodule's nested submodules unless the user
  explicitly requests that nested work. Never use recursive or remote submodule
  updates by default.
- If nested submodules were initialized accidentally, deinitialize them before
  continuing.

## Shared Entry Points

- `AGENTS.md` is the canonical agent instruction file for this repository; `CLAUDE.md` imports `@AGENTS.md`, and `.github/copilot-instructions.md` carries this shared baseline plus a pointer to `AGENTS.md`.
- Keep the shared Hexalith baseline above `<!-- bmad:context -->` synchronized with `.github/copilot-instructions.md` when intentionally updating the shared baseline.

<!-- bmad:context -->
<!-- Verified 2026-12-04 against 02711fd6. Managed by bmad-project-context; edits inside this block are replaced on refresh. Keep anything you want preserved outside the markers. -->

## Hexalith.Tenants

Multi-tenant lifecycle, membership, configuration, and audit domain module for the Hexalith ecosystem. Built on .NET 11 (`net11.0`, SDK `11.0.100`), DAPR, .NET Aspire (`17.0.1`), Hexalith.EventStore, and FrontComposer with Fluent UI Blazor V5. Planning artifacts and stories live in `_bmad-output/planning-artifacts/` and `_bmad-output/implementation-artifacts/`; contract, timing, auth, and operations guides live in `docs/`.

## Policy

- Keep `Hexalith.Tenants` domain-focused, simple, pragmatic, and infrastructure-agnostic; never re-implement capabilities owned by `Hexalith.EventStore`, `Hexalith.Memories`, `Hexalith.FrontComposer`, `Hexalith.Commons`, or `Hexalith.Builds` — consume or extend the owning module instead.
- Keep the published NuGet surface to the five packages in `tools/release-packages.json` (`Contracts`, `Client`, `Server`, `Testing`, `Aspire`); `Hexalith.Tenants`, `Hexalith.Tenants.Api`, and `Hexalith.Tenants.UI` are container hosts, not NuGet packages.
- Never add `SonarAnalyzer`, `StyleCop`, `Roslynator`, or import `Hexalith.Build.props` (omitted intentionally in `Directory.Build.props`); rely on built-in .NET 11 analyzers and `.editorconfig`.
- Never add Dockerfiles for module services; configure .NET SDK container support (`EnableContainer=true`) in `.csproj` and `Directory.Build.targets`.
- Never edit, delete, or rewrite events, projections, or state-store data to fix business state; issue compensating commands through `POST /api/v1/commands` and verify projection evidence (see `docs/compensating-commands.md`).
- Run `python3 scripts/validate-story-gitlinks.py <story-file>` before finishing a story so no `references/` gitlink moves silently; declare intentional bumps in the story File List or revert and commit separately as `build(deps)`.
- Omit copyright/license headers from new source files.
- Consult official DAPR docs (`https://docs.dapr.io/`) and Microsoft Learn (`https://learn.microsoft.com/`) rather than guessing platform APIs.

## Where things are

- Service hosts: `src/Hexalith.Tenants/Program.cs` (internal DAPR domain service: `/process`, `/replay-state`, `/query`, `/project`), `src/Hexalith.Tenants.Api/Program.cs` (source-generated REST API forwarding bearer tokens), `src/Hexalith.Tenants.UI/` (Blazor InteractiveServer + FrontComposer admin UI).
- Domain & test packages: `src/Hexalith.Tenants.Contracts/`, `src/Hexalith.Tenants.Server/` (aggregates, projections, validators), `src/Hexalith.Tenants.Client/`, `src/Hexalith.Tenants.Testing/` (`InMemoryTenantService`, `InMemoryTenantProjection`, `TenantTestHelpers`, `TenantIsolationTestHelpers`), `src/Hexalith.Tenants.Aspire/`.
- Topology & DAPR config: `src/Hexalith.Tenants.AppHost/Program.cs`, `src/Hexalith.Tenants.AppHost/DaprComponents/`, `deploy/dapr/`, `module/hexalith.module-manifest.v2.json`.
- Changing events, idempotency, timing, auth claims, UI config display, or route catalogs? Read `docs/event-contract-reference.md`, `docs/idempotent-event-processing.md`, `docs/cross-aggregate-timing.md`, `docs/production-auth-claim-contract.md`, `docs/tenant-configuration-read-policy.md`, or `docs/development-route-catalog.md` first.

## Running and verifying

- Require .NET SDK `11.0.100` (`global.json`), Node `^22.14.0 || >=24.10.0` (`package.json`), Docker, and full `dapr init` (not `--slim`, which omits placement/scheduler/Redis needed by Aspire/actor tests).
- Use `Hexalith.Tenants.slnx` for restore/build only (`Hexalith.Tenants.Standalone.slnx` for standalone Release package validation); never create `.sln` files or run solution-level `dotnet test` — run per-project `dotnet test <csproj> --configuration Release` with Microsoft.Testing.Platform flags (`--filter-class`, `--filter-method`, `--fail-skips on`).
- Keep `MSBuild.rsp` and `Directory.Solution.*` serialized (`-m:1`, `BuildInParallel=false`); never re-enable parallel solution restore/build.
- Keep default Debug and Release builds on pinned NuGet packages (`UseNuGetDeps=true`), including FrontComposer in UI; pass `-p:UseHexalithProjectReferences=true` (or `-p:UseNuGetDeps=false`) only for intentional source-debug sessions, and preserve Release package-only consumer validation.
- Restart `aspire run` after any AppHost, DAPR component, topic, or sidecar change (the app model builds at startup). With `EnableKeycloak=false`, supply `Authentication:JwtBearer:SigningKey` (>=32 UTF-8 bytes) — AppHost has no hardcoded default key and owns its own self-hosted DAPR mTLS placement/scheduler plane.
- Maintain CI coverage gates (`scripts/validate-coverage.py`): `>80%` unioned line coverage across `Contracts`, `Client`, `Server`, and `Testing`, plus `100%` branch coverage on `TenantAggregate.cs`, `GlobalAdministratorsAggregate.cs`, `ChangeUserRoleValidator.cs`, and `TenantAuditOwnership.cs` (add new isolation/auth logic to that gate).

## Conventions that differ from defaults

- Treat `TenantId` and `UserId` as caller-supplied strings (never run `Guid.TryParse` or `Ulid.TryParse` on them); construct aggregate identities via `TenantIdentity.ForTenant(id)` / `ForGlobalAdministrators()`, and deduplicate DAPR events on EventStore `MessageId` (never treat `SequenceNumber` as global ordering).
- Keep `TenantAggregate` and `GlobalAdministratorsAggregate` pure: static `Handle(...) -> DomainResult` with no I/O, async, or mutation, changing state only in `Apply(...)`; return structured `IRejectionEvent` records (no prose `Message`/`Reason`/`Detail`, tokens, or stack traces) for business failures and `DomainResult.NoOp()` only for explicitly modeled same-state requests.
- Keep `src/Hexalith.Tenants/` as a domain service (`AddEventStoreDomainService` / `UseEventStoreDomainService`) with in-process `IDomainQueryHandler`s; never call `AddEventStoreServer`, host `AggregateActor`, or reintroduce a projection actor.
- Keep MediatR pipeline order `ValidationBehavior` before `AuthorizationBehavior` and RFC 7807 exception handlers specific-before-generic in `src/Hexalith.Tenants/Program.cs`.
- Keep query cursors opaque via `IQueryCursorCodec` (never parse, expose, or log cursors, ETags, tokens, JWT payloads, or raw EventStore metadata); measure `IReadModelFreshness` from `ProjectedAt` (never `ServedAt`), and keep `Hexalith.Tenants.Client` on its in-memory projection default unless a consumer opts into durable checkpointed storage.
- Update deny-by-default DAPR access-control YAML (`src/Hexalith.Tenants.AppHost/DaprComponents/`, `deploy/dapr/`) and route tests together whenever changing sidecars, app IDs, or topics.
- In `src/Hexalith.Tenants.UI/`: keep command lifecycle truth states distinct (SignalR and HTTP 202 are nudges only — confirm success from projection evidence), hydrate `MemoriesClient.SearchAsync` results through Tenants REST queries (1,000-position budget with authorized-list fallback; never call experimental Memories APIs), enforce FR-6 fail-closed UI configuration display policy without restricting API reads, and keep `TenantsResources.resx` / `.fr.resx` as whole strings with placeholders rather than concatenated fragments.
- In `tests/`: use Shouldly (`ShouldBe`, `ShouldThrow`, `Should.ThrowAsync`) instead of raw `Assert.*`, prefer `Hexalith.Tenants.Testing` fakes for domain tests, derive Fluent bUnit tests from `FluentBunitContext`, and assert persisted read-model, header, or topology end state in integration tests rather than HTTP status alone.

## Known pitfalls

- Write breaking-change commits with a space-spelled `BREAKING CHANGE:` footer (never `feat!:` or `BREAKING-CHANGE:`): `.releaserc.json` uses `@semantic-release/commit-analyzer`'s default Angular preset where `feat!:` produces no release bump and `BREAKING-CHANGE:` produces only a patch, even though `commitlint` accepts both.
- Run maintained test lanes via `dotnet test <csproj>` (never substitute direct xUnit assembly runs as lane acceptance evidence), and note MTP deduplicates identical `MemberData` cases compared to direct xUnit execution.
- Use MSBuild root properties (`$(HexalithEventStoreRoot)`, `$(HexalithFrontComposerRoot)`, `$(HexalithMemoriesRoot)`, `$(HexalithMcpCliRoot)`, `$(HexalithCommonsRoot)`, `$(HexalithPlatformRoot)`) instead of hardcoded local paths across submodules.

<!-- /bmad:context -->
<!-- hexalith-cicd:begin -->
CI/CD is owned by Hexalith.CiCd.

Hexalith.CiCd owns `.github/workflows/**`, `.github/hexalith-ci.json`,
`.github/dependabot.yml`, the `references/Hexalith.Builds` gitlink and its
`.gitmodules` section, the delivered CI/CD instruction blocks in `AGENTS.md`,
`CLAUDE.md` and `.github/copilot-instructions.md`, and the required
`permissions.deny` entries in `.claude/settings.json`. Do not edit those owned
files or portions from a module. Propose policy changes in Hexalith.CiCd.
Preserve instructions, settings and submodule sections outside those portions.

At the repository root, the guard forbids release configuration
(`.releaserc*`, `release.config.*`) and commitlint configuration
(`commitlint.config.*`, `.commitlintrc*`). In the root `package.json` it forbids the
top-level `release` and `commitlint` keys and dependency entries for
`semantic-release`, `@semantic-release/*` and `@commitlint/*` under
`dependencies`, `devDependencies`, `optionalDependencies` and
`peerDependencies`. It also forbids commitlint lines in `.husky/commit-msg`
and files matching `**/Directory.Build.rsp` or `**/bmad-testarch-ci/**`
throughout the repository.

When CI fails, fix the product code, tests or dependencies. If the pipeline is
defective, report the failure and run link to Hexalith.CiCd without working
around it. Before every push, run `python3 references/Hexalith.Builds/check.py`
from the module root and require success. Do not disable or suppress dependency
audits, skip or filter out test projects, weaken checks, or add CI skip markers
(including `[skip ci]` variants) or `skip-checks` commit trailers. Do not write
tests that assert workflow YAML text.

Keep product gates: compilation, tests, security and dependency scans, commit
format and package publishing. Module-specific product checks belong in custom
actions enabled through Hexalith.CiCd. Checks of CI itself, agent tooling, story
evidence or workflow YAML do not belong in module CI. Releases follow the
centrally scheduled nightly process.

Start each product branch from current `main`: fetch `origin main` immediately
before creating the branch from `origin/main`. Do not reuse an older base that
predates delivered CI/CD changes. Use the restricted module credential. Report
permission refusals without switching credentials or broadening access.
GitHub permits PR Update branch with the restricted module credential even
when it imports changed workflows. Do not use it to import owned CI/CD changes.
Fetch current `main`, create a new product branch, and reapply only product
changes instead.

Launch Claude Code from the module root. The project-local `Edit` deny rules
protect the whole-owned workflow/config files and Builds subtree while keeping
reads available. File rules cannot target JSON keys or instruction marker
ranges: these instructions and the shared guard protect the owned portions of
settings, instruction files and `.gitmodules`. Never install these denies in
machine-wide settings or work around them through another tool.
<!-- hexalith-cicd:end -->
