Verdict: SECURITY_CLEAR
Reviewer: /security-review
Scope: whole branch
Range: 493f2c4a31103930525b9a62be542ffbe5f0d693..8e914b69a2543963828d956a34c24a5626c8998d
Head: 8e914b69a2543963828d956a34c24a5626c8998d

# Security review: feat/pr7b2-product-list (493f2c4..8e914b6)

**No HIGH or MEDIUM findings. No candidate reached the reporting threshold (confidence 8/10).**

This was a read-only review of the code. Nothing was run, so every runtime statement below is from reading. With no finding to check, no false-positive sub-task ran.

## What was traced, and why it is safe

**Authorization inside the circuit**
- Both new pages carry `[Authorize(Policy = CanRead)]`: `Components/Pages/ProductList.razor:11` and `ProductDetail.razor:9`. The deleted `Home.razor` had the same policy, so access to `/` is not weaker.
- A full load is checked at the endpoint. Navigation inside a circuit is checked by `AuthorizeRouteView` (`Components/Routes.razor:12`), whose `NotAuthorized` content replaces the page.
- `UseCases/UseCaseInvoker.cs:73-81` reads the current authentication state and evaluates `CanRead` on every call, before it creates a scope or handler. The policy is hardcoded, so a caller cannot weaken it. The product pages have no other route to data.
- `RevalidatingIdentityAuthenticationStateProvider` (unchanged) publishes an anonymous state when a session ends or its check fails. After that the invoker returns `SignedOut`. The delay before a revoked session is noticed is the existing 15-minute setting, not new here.
- `/_blazor` is still anonymous (`Program.cs:207-225`), and this is unchanged. The anonymous pages (Login, Error, NotFound) opt out of interactive routing, and `App.razor:54` gives them no render mode, so they emit no interactive root component. A circuit without a valid user still meets the two checks above.

**Session and login changes**
- `Authentication/EnvanexAuthenticationEvents.cs:109-117` only adds a constant `notice=session-ended` to the framework's redirect. The cookie value is tested for presence only; it is not logged or reflected.
- `Login.razor:80-85` maps `notice` to fixed sentences, and unknown values show nothing. The return URL is still not used: login goes to the literal `/` (`Login.razor:100`, `:127`), so there is no open redirect.
- The login rate-limit policy, the antiforgery fields and the POST-only sign-out are unchanged. `[ExcludeFromInteractiveRouting]` on Login and SignOut keeps the cookie writes on real requests.

**SQL and input handling**
- `ProductReadRepository.cs:46-123` is LINQ only. Search, unit and currency are EF Core parameters, and there is no raw SQL under `src/` (searched for `FromSql` and `ExecuteSql`).
- Sorting goes through the `ProductSortField` enum and a closed switch (`ProductReadRepository.cs:88-96`, `ProductListAddress.ReadSort`), so no client text becomes a property name or expression.
- `GetProductListQueryHandler` refuses skip and take values out of range, and validates the currency code.
- The product detail route is constrained to a GUID. Every user with `CanRead` may read every product, so there is no per-owner boundary to bypass.

**XSS and URLs**
- There is no `MarkupString`, `AddMarkupContent`, `innerHTML` or `eval` under `src/`. Product names, codes, units and the query-string filter values are rendered by Razor's encoding, including the unknown unit and currency options in `ProductFilters.razor`.
- `wwwroot/app.js` uses `textContent`, `value` and `dataset` only. It builds no HTML and no selectors from data.
- Dynamic links have a fixed shape: `products/{guid}`, a query string from `QueryBuilder` (`ProductListAddress.ToUri`), and the skip link, which starts with `./` (`MainLayout.razor`). None can become a `javascript:` or off-site URL.
- `ShelfLabel.razor` encodes its text values. The barcode path comes from `Code128`, which this branch does not change.

**Data exposure**
- `[PersistentState]` on the two pages carries only product data that the same authorized response already renders.
- `UseCaseInvoker` logs the query type name, a signed-in flag and exceptions. There is no `EnableSensitiveDataLogging` and no `DetailedErrors` setting under `src/`. Users see fixed Turkish sentences, not exception text.
- Each call has its own dependency scope, and `ProductListNavigation` is scoped to the circuit, so no state is shared between users.

**Sample catalogue and configuration**
- `SampleCatalogue:Enabled` is `false` in `appsettings.json`. The seeder inserts constants, creates no account and is not reachable from a request.
- The changes add no secrets. The new packages (Playwright, axe) are listed under test infrastructure, and the new `InternalsVisibleTo` entries name the test project only.

## Not read, or read in part
- **Tests:** everything under `tests/` was not read (excluded category). That includes the two refresh-token test files; no refresh-token service file is in the diff.
- **Documents:** `docs/` and `thoughts/` were not read, including the earlier security review. The `CLAUDE.md` diff was read.
- **Read only as diff hunks:** `ResultExtensions.cs`, `TurkishErrorMessages.cs`, the two `DependencyInjection.cs` files, the two `.csproj` files, `app.css` and the other changed stylesheets.
- **Not opened:** the two binary fonts, `Code128.cs`, and the unchanged session classes `SessionVerdictService`, `SessionCookieValidator` and `CookieSignInService`.
- **Third-party code:** Radzen's own source was not inspected. The statement that cell text is encoded rests on Razor's default behaviour. The one column without a template, the unit name, relies on Radzen's default cell rendering.
