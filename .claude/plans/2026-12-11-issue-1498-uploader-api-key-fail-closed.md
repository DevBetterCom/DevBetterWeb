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
- [ ] A separate agent reviews the full diff against the issue
- [ ] Fix all significant findings, or note here why one was skipped

## Phase 5: Final verification
- [ ] `dotnet BuildTestFormat.cs` runs clean (build, all tests, format)
