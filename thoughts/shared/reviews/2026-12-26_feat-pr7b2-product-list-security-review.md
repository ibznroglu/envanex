Verdict: SECURITY_CLEAR
Reviewer: /security-review
Scope: whole branch
Range: 493f2c4a31103930525b9a62be542ffbe5f0d693..c0c15c1af4299c2de0b83fed93ae709ce3b101b9
Head: c0c15c1af4299c2de0b83fed93ae709ce3b101b9

# Security review: feat/pr7b2-product-list (493f2c4..c0c15c1)

**No HIGH or MEDIUM findings.** I found no newly introduced vulnerability that meets the 0.8 confidence bar.

This was a static read of the code. Nothing was built, run or reproduced. With no findings, there was nothing for the false-positive check to filter. Paths below are relative to `C:\projects\envanex\src\`.

## What was examined, and why it is safe

**Page access**
- Both new pages carry `[Authorize(Policy = CanRead)]`: `Envanex.Web/Components/Pages/ProductList.razor:11` and `ProductDetail.razor:9`. The endpoint therefore refuses a full load before anything prerenders.
- All six routable pages have an explicit authorization attribute. This matters because the fallback policy (`Envanex.Web/Program.cs:47`) applies to endpoints, not to navigation inside a circuit.
- `Envanex.Web/Components/Routes.razor` still uses `AuthorizeRouteView`. It checks access on navigation inside the circuit and when the authentication state changes. Its `NotAuthorized` branch shows only `NoAccess`, which holds fixed text and links, on `MessageLayout`.

**Data calls from a circuit**
- `Envanex.Web/UseCases/UseCaseInvoker.cs:73-81` reads the current authentication state on every call. It authorizes against a hard-coded `CanRead` before it creates a scope or resolves a handler.
- All three component calls go through it: `ProductList.razor:235`, `ProductList.razor:285` and `ProductDetail.razor:77`.
- The REST reads for the same data already require `CanRead`, so no privilege boundary moves.

**Session end and reconnect**
- `Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs` (not changed by this PR) turns the state anonymous when a check fails or throws, or when the lifetime cap is reached.
- The router then removes the page, and `UseCaseInvoker` returns `SignedOut`.
- A session revoked elsewhere can keep an open circuit until the next check. `RevalidationInterval` is 15 minutes. That is an existing design choice, not something this PR adds.

**`Program.cs` and `App.razor`**
- The `Program.cs` changes are only service registrations and the seeder call. The fallback policy, middleware order, `UseAntiforgery`, the static asset exemption and the `/_blazor` exemption (`Program.cs:205-225`) are unchanged.
- `/_blazor` is anonymous, as it was before. The anonymous pages opt out of interactive routing (`Login.razor:8`, `Error.razor:6`, `NotFound.razor:7`), so they give an anonymous visitor no interactive root component marker.
- The sign-out form still posts with an antiforgery token (`Envanex.Web/Components/Layout/AccountActions.razor:11-15`).

**Persisted state**
- `[PersistentState]` (`ProductList.razor:152-157`, `ProductDetail.razor:51`) holds only product data that the same user was authorized to read.
- `ProductDetailDto` includes `RowVersion` and `UnitOfMeasureId`. Neither is a secret.
- Integrity in the browser relies on the framework's data protection.

**Query string to SQL**
- `Envanex.Web/Components/Products/ProductListAddress.cs:69-96` parses status, sort, page and currency against fixed or validated sets, and limits the length of the unit code.
- `Envanex.Infrastructure/Persistence/Repositories/ProductReadRepository.cs`, `GetPageAsync`: search and filters are LINQ expressions that EF Core parameterizes. Sorting is a switch over an enum.
- I found no `FromSql`, `ExecuteSql` or dynamic LINQ string under `src/`.
- `GetProductListQueryHandler` enforces the skip and take limits again.

**HTML and URL output**
- Product and query values are rendered through Razor's encoding. There is no `MarkupString` or `AddMarkupContent` under `src/`.
- `ToUri()` (`ProductListAddress.cs:121-141`) returns an empty string or an encoded query string, so a user value cannot choose the scheme, host or path.
- The skip link is prefixed with `./` (`Envanex.Web/Components/Layout/MainLayout.razor:64`).

**`app.js`**
- `Envanex.Web/wwwroot/app.js` has no `innerHTML`, `eval` or string-built markup.
- Copied text goes to the clipboard API or a textarea's `value`. Status text uses `textContent`. Carried-over input uses `.value`.

**Login notice and redirects**
- `Login.razor:80-85` maps the parameter to one of two constant sentences. Unknown values show nothing.
- `Envanex.Web/Authentication/EnvanexAuthenticationEvents.cs:109-117` appends a constant to the framework's own redirect address.
- Login always navigates to `/` (`Login.razor:100`, `:127`) and never reads a return URL, so there is no open redirect.

**Logging**
- `UseCaseInvoker.cs:158-180` logs the query type name, a signed-in flag, the deadline and exceptions. It does not log the query object or the search text.
- `EnableSensitiveDataLogging` is not used anywhere under `src/`.

**Sample catalogue seeder**
- It is off in the options class (`Envanex.Infrastructure/Persistence/SampleData/SampleCatalogueOptions.cs`) and in `Envanex.Web/appsettings.json`. Only host configuration can turn it on.
- It adds missing constant catalogue rows. It creates no accounts, roles or credentials, and does not change existing rows.

## Not examined or not verified
- **Runtime behaviour:** prerendering, reconnect, resume and session end were judged from the code and known framework behaviour, not observed.
- **Radzen.Blazor internals:** its compiled code and script were not read. No column passes it raw HTML: columns use Razor templates, apart from the unit name column, which relies on Radzen's default text rendering.
- **ASP.NET Core internals:** component marker and persisted-state protection were taken as working as designed.
- **Deployment configuration:** production environment variables, including `SampleCatalogue__Enabled` and TLS settings, are not in the files I read.
- **Tests and documents:** only listed by name, not reviewed. The PR changes no file under `.github/` or `db/`.
