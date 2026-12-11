# Issue #1498: Uploader API key filter bypassed when ApiKey is unset/empty

Issue: https://github.com/DevBetterCom/DevBetterWeb/issues/1498

`UploaderApiAuthorizationFilter` compares the configured key with the `API_KEY` header using
`string.Equals(..., CurrentCultureIgnoreCase)`. An empty or unset config plus a missing header (`""`)
passes. The repo placeholder `"[api key string goes here]"` also works as a key if prod never overrides it.

## Assumptions

- "Validate at startup" means **log** a warning when the key is missing or still the placeholder,
  and the filter fails closed. Startup does **not** throw: dev, CI and the functional test host all run
  with the placeholder, and throwing could take prod down over a key that only one internal uploader uses.
  Role-based access (the `UploaderApiOrRoleAuthorization` role path) keeps working without a key.
- The repo can't check whether production sets a strong key. The startup warning makes it visible, and the PR
  asks the maintainer to confirm.
- Role matching stays as it is (out of scope).

## Phase 1: Fail-closed key validation
- [x] Add `ApiSettings.PlaceholderApiKey` and `ApiSettings.IsConfigured(string?)` (false for null, whitespace or placeholder)
- [x] Filter: treat the key as valid only when the config is set, the header is non-empty, and the values match
      ordinally and case-sensitively in constant time (compare SHA-256 hashes with `CryptographicOperations.FixedTimeEquals`)
- [x] Otherwise fall through to the role check (unchanged)

## Phase 2: Startup check
- [x] After `builder.Build()`, log a warning if `ApiSettings:ApiKey` isn't configured (API-key access disabled)

## Phase 3: Automated tests (DevBetterWeb.UnitTests/Web/CustomAttributes)
- [x] Empty config + no header → 401
- [x] Empty config + empty header → 401
- [x] Placeholder config + placeholder header → 401
- [x] Valid config + matching header → allowed
- [x] Valid config + header with different case → 401
- [x] Valid config + wrong or missing header → 401
- [x] Valid config + wrong key but user in an allowed role → allowed (role path still works)
- [x] `ApiSettings.IsConfigured` theory

## Phase 4: Independent review
- [x] A separate agent reviews the full diff against the issue. It found no bypass: all 7 endpoints go through the filter, and nothing else checks the key.
- [x] Fix all significant findings, or note here why one was skipped
  - Fixed: the startup message is logged as an **error** in Production and a warning elsewhere.
  - Fixed: the `using` added to Program.cs was out of order.
  - Fixed: added tests for a whitespace header, a duplicated header, and the role path with the placeholder config.
  - Not fixed (deployment, not code): the uploader client lives outside this repo. Before deploying, a maintainer must
    confirm that prod sets a strong, non-placeholder key and that the uploader sends it with the **exact same case**.
    The old comparison ignored case.
  - Not fixed (fails closed anyway): a configured key with leading or trailing whitespace counts as configured but can never match.
  - Not fixed: no key-strength or minimum-length rule (it could break an existing prod key), and no test for the startup log.

## Phase 5: Final verification
- [x] `dotnet BuildTestFormat.cs`: restore and build pass; all 502 tests pass (AppHost 5, Functional 19,
      Testimonials 101, Tests 159, Unit 218).
- [ ] **Format step fails, but the failures were already there:** `dotnet format --verify-no-changes` flags about 486 files
      across the repo that this change doesn't touch (spaces vs tabs, EOL, IMPORTS, IDE0161). None of the flagged lines
      come from this change. `dotnet format --include` on the new and changed files passes, and Program.cs has the same
      31 flagged lines as on `main`, all outside the edited hunks. Fixing the whole repo is out of scope for this PR.
