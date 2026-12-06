# Issue 203: Add new Shipping Address form to Profile

https://github.com/DevBetterCom/DevBetterWeb/issues/203

Acceptance criteria (from the issue, no comments):

- Shipping address is its own separately saved item, mapped to `Member.ShippingAddress`.
- Country is required and chosen from the `ISO3166` NuGet package.
- City and Country are required; Street, State and Postal Code may be empty.
- Help text: "City, State (optional), and Country are used for map location." (with "map" linked to the member map) and "Full shipping address is only visible to admins and is used for shipping books and other packages to members from time to time."

Status at start: the member Personal page (`/User/MyProfile/Personal`) edits the shipping address inline with name, email and so on, using free-text Country and requiring Street and Postal Code. The admin User page shares `UserPersonalUpdateModel` and its address rules (#1422).

Assumptions:

- New page `/User/MyProfile/ShippingAddress`, following the one-page-per-section pattern of Links, Books and Billing. The Personal page no longer shows or saves the address; the My Profile index gets its own Shipping Address card with an Edit button.
- Country is stored as the ISO 3166 short name (e.g. "United States of America"), not a code, because the map geocoder reads `ToCityStateCountryString()` and existing rows hold names. A stored legacy value that matches a country's name or 2/3-letter code (case-insensitive) is preselected; anything else shows "Select a country" so the member must choose.
- The map link points to the member's own map page (`/User/Map/{userId}`); the GUID in the issue is an example user id.
- Blank optional fields are stored as empty strings, not null, because EF reads a fully/partially null owned type back as null (see #1422 notes).
- The legacy `Member.Address` string is kept in sync with Street, as the Personal page did, so the existing Discord admin notification still fires.
- The admin User page is out of scope and keeps its current fields and rules.

## Phase 1: Package and country list

- [x] Add `ISO3166` to `Directory.Packages.props` (CPM) and reference it from `DevBetterWeb.Web`.
- [x] `CountryOptions` helper in Web: ordered `SelectListItem`s by name, `IsValid(name)`, and `Normalize(stored)` mapping legacy names/codes to the ISO name.

## Phase 2: Shipping address page

- [x] `UserShippingAddressUpdateModel`: Street (≤500), City (required, ≤100), State (≤100), PostalCode (≤12), Country (required, must be an ISO3166 country name).
- [x] `MyProfile/ShippingAddress.cshtml(.cs)`: GET loads/registers the member; POST validates, redisplays on error, saves via `Member.UpdateShippingAddress` + `UpdateAddress`, then redirects to My Profile.
- [x] Country `<select>` with placeholder; help text and map link from the issue; validation scripts partial.

## Phase 3: Remove the address from the Personal form

- [x] Remove the address inputs from `Personal.cshtml`.
- [x] `Personal.cshtml.cs` POST: drop address model-state errors and stop updating the address.
- [x] `MyProfile/Index.cshtml`: separate Shipping Address card linking to the new page, with the new help text.

## Phase 4: Tests (`tests/DevBetterWeb.Tests/Pages`)

- [x] `UserShippingAddressUpdateModelTests`: required City/Country, optional Street/State/PostalCode, length limits, rejects a non-ISO country.
- [x] `CountryOptionsTests`: list is non-empty and sorted; legacy names/codes normalize; unknown values return null.
- [x] `MyProfileShippingAddressModelTests`: GET maps the stored address (normalizing country); POST saves to `Member.ShippingAddress` with blank optional fields as empty strings and redirects; invalid POST does not save.
- [x] `MyProfilePersonalModelTests`: POST saves personal info without any address fields and leaves the shipping address untouched.

## Phase 5: Review

- [x] Independent review of the full diff by a separate agent (correctness, acceptance criteria, security, performance, accessibility); address significant findings.
  - Fixed: `Member.UpdateShippingAddress` passed the already-updated address as the event's `OldAddress`, so the Core geocoding handler always saw no change and never moved the map pin. It now passes a copy of the previous address. Also fixed the handler parsing longitude from the latitude value. Both are pre-existing, but the new help text promises map location, so they are fixed here (unit tests added).
  - Fixed: saving with a blank street set the legacy `Member.Address` to "", raising a spurious admin "home address" notice and a geocode call with an empty query. A blank street now stores null.
  - Fixed: accessibility. "(optional)" is now inside the labels, and City and Country carry `required`/`aria-required` plus a visual marker.
  - Fixed: test gaps for the event payload, the blank-street legacy sync, and POST without a member record.
  - Not addressed (follow-up): the admin User page still requires Street and Postal Code when an admin edits an address and still takes a free-text country. It was deliberately left out of this issue.
  - Not addressed (follow-up): the Infrastructure `MemberAddressUpdatedHandler` geocodes the legacy `Member.Address` and never saves the result. It is pre-existing and does not affect the Core handler that sets `CityLocation`.
  - Accepted: countries are stored by ISO short name (some contain commas, e.g. "Korea, Republic of"). Names match existing stored data and are what the geocoder reads; switching to stored codes would need a data migration.
  - Accepted: a legacy free-text address over 500 characters prefilled into Street fails validation until shortened. This is unlikely, and the error is shown inline.

## Phase 6: Verification

- [x] Build and all 480 tests pass via `dotnet ./BuildTestFormat.cs`.
- [ ] The format step does not run clean. It already fails across the repo on main (524 files). Every new file in this change is format-clean; the 3 edited files it flags (Index.cshtml.cs, Personal.cshtml.cs, MemberUpdateAddress.cs) were already flagged on main and keep their existing style.
