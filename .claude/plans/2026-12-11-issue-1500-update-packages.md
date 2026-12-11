# Issue #1500 — Update vulnerable Identity packages (and all other packages)

Issue: https://github.com/DevBetterCom/DevBetterWeb/issues/1500

`Microsoft.Extensions.Identity.Core` / `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 11.0.0 have
GHSA-fq9x-gv3c-8fxr (high) and GHSA-47j5-f64q-w7xc (moderate). With TreatWarningsAsErrors, NuGet restore fails.
The user also asked to update **all** packages in the same PR.

## Assumptions

- Stay within current major versions where a major bump would require code changes beyond this scope,
  unless the bump builds and tests clean.
- `Stripe.net` stays pinned at `[52.2.0]` (see the comment in Directory.Packages.props: tied to the webhook API version).
- Stable releases only, no previews.

## Phase 1 — Inventory
- [x] Get the latest stable version of every package in `Directory.Packages.props` from NuGet
- [x] Note any major-version bumps and check their release notes for breaking changes

## Phase 2 — Update
- [x] Bump the ASP.NET Core / EF Core / Extensions 11.0.x packages to the latest patch (fixes the advisories)
- [x] Bump the remaining packages
- [x] `dotnet list package --vulnerable --include-transitive` reports nothing

## Phase 3 — Tests
- [x] No new behavior, so no new tests. The existing unit, integration and functional suites cover the regression risk.
      Fix any breaking-change fallout without weakening tests.

## Phase 4 — Independent review
- [x] A separate agent reviews the diff: version choices, pins, risky major bumps
- [x] Address significant findings (or record why not)

## Phase 5 — Verification
- [x] `dotnet BuildTestFormat.cs` runs clean (build, tests, format)

## Outcomes / notes
- 34 packages bumped. Aspire 13.6.5 -> 17.0.1 meant migrating the AppHost from the obsolete `Aspire.AppHost.Sdk` to
  `Microsoft.NET.Sdk` + `Aspire.Hosting.AppHost`/`Aspire.Hosting.Dotnet`, and from `AddProject<T>` to `AddDotnetProject`.
- Aspire 17 pulls transitive `Microsoft.Bcl.Cryptography` 10.0.15 (GHSA-jhxf-6qff-p2jg); pinned to 11.0.1 in the AppHost.
- Added test `WebUsesDevLaunchProfileEndpoints` (mutation-checked: fails when the launch profile name changes).
- Review findings addressed: stale csproj comment/NoWarn removed, README updated, launch-profile test added.
- Not addressed (by design): CI now downloads the Aspire CLI bundle via `dnx` at AppHost build time; watch the first CI run.
  Dependabot ignore rules for future Ardalis majors are left for a separate decision.
- `dotnet BuildTestFormat.cs`: build OK, 481/481 tests pass. `dotnet format --verify-no-changes` fails on 524
  existing files (whitespace/imports/charset) that this PR doesn't touch. CI doesn't run format. Left out of scope.

## Phase 6 — PR
- [x] Open the PR with `Fixes #1500`
