# Research: PR 7 UI and data architecture (topic 3 of 3)

## Question

Roadmap PR 7 (docs/roadmap.md:62, :68-78) is the first public deploy and starts with a design phase
(docs/roadmap.md:73-78). This file covers topic 3 of 3, UI and data architecture: questions U1 to U11
(render mode, the invoker, DbContext lifetime, the grid's query contract, the datasource gaps, seed
data, accessibility and the shell, the login card, Playwright and CSP acceptance, Radzen in this app,
tokens and responsive behaviour). Topics 1 and 2 are cited, not repeated. No option is chosen, no
price is stated, no code is proposed, and the visual design is left to the design phase.

**Evidence conventions.**

- `path:line` = committed file at HEAD 4999564 (branch chore/pr7-research, which adds research and note
  files only). The researcher has no shell: no test, build, browser or command was run for this file.
- `T1:N` = line N of thoughts/shared/research/2026-11-03_pr7-hosting-and-deploy.md. `C-n` = section n of
  thoughts/shared/research/2026-11-03_pr7-hosting-and-deploy-corrections.md, which prevails over T1.
- `R2:N` or a bare topic-2 item name (S1, L2, E1, H1 ...) = thoughts/shared/research/2026-11-05_pr7-security-architecture.md.
  `AR-Cn`, `AR-Kn` = items of thoughts/shared/notes/2026-11-05_pr7-security-architecture-advisor-record.md,
  which prevails where it confirms or corrects R2.
- `Provider :N` = src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs:N.
- `[Nn]` = a Microsoft Learn page; each URL is in the Learn source list under "## Relevant files". `[Mn]` =
  R2's Learn list. The tools show no "Last updated" date, so none is marked.
- `RZn`, `BRn`, `PWn` = advisor items, copied verbatim under "## Constraints received". Recorded as provided
  by the advisor, with the advisor's sources, not verified by the researcher.
- UNVERIFIED = not established here; each one says what would settle it.
- "By reading" = deduced from committed code and the cited sources, not observed at run time.

## Constraints received

Decided by the human. Treat these as constraints, not questions:
1. (2026-10-23) Lockout triggered by failed sign-ins does not end existing sessions; the requirement that it must is revised. The design records how lockout differs from administrative disable, deletion and revoking open sessions. Management features that PR 7 does not have are not built now. The formal record, the human's ADR and the change to docs/roadmap.md:175, is made in the session PR. Identity has no separate "disabled" concept and an administrative lock usually uses LockoutEnd, so the design names which one it means. This is a security and usability trade-off, and the test expectations follow it. Reason, for context: lockout is triggered by unauthenticated failed attempts, so if it ended live sessions, anyone who knows a user's email could sign that user out about every 15 minutes, with no protective value, since the attacker holds no session.
2. (2026-10-23) The global rate limiter is in PR 7's research, and its fix scope follows the research.
3. (2026-10-23) ProblemDetails behaviour for API exceptions and for bodiless 4xx responses is an acceptance criterion of the error-handling phase.
4. (2026-10-23) Every operation uses the circuit's current authentication state; a principal is never read once and kept. The CanRead check, and losing access after revalidation, are preserved. This does not mean a database check of the user on every operation: the chosen revalidation interval is the latency bound, and the record says so explicitly.
5. (2026-11-03) CSP is evaluated in this research; its scope and acceptance criteria are decided with the results.
6. (2026-11-03) Hosting is not decided. Two candidates are kept: (a) App Service B1 on Linux with Azure SQL Basic (DTU model, no auto-pause); (b) App Service F1 with the Azure SQL free offer (serverless, pausing). Where an answer depends on the candidate, or on Linux versus Windows, answer per case. No paid resource is created; every paid resource is the human's decision.
7. Recorded decisions: the UI stays Blazor Server (docs/roadmap.md:149-152); Envanex.Web is the single host (CLAUDE.md:55-56); authorization is policy-based with CanRead and CanWrite (docs/roadmap.md:161-165); ADR 0008's fallback policy, two authentication schemes selected by path, and read-only demo account stand.
8. Recorded in CLAUDE.md: Radzen Blazor Components are the UI library, and RadzenDataGrid is the standard grid, paged on the server through LoadData, never by loading a full table (CLAUDE.md:11-12, :78-79). Blazor components never touch EF or a DbContext; they call Application use cases (CLAUDE.md:76-77). User-facing strings are Turkish with correct characters (CLAUDE.md:84-86).

Scope set by the human for this topic (2026-11-05). These are part of the questions below:
- Design tokens and responsive behaviour stay explicitly in scope.
- Within the invoker, cover bypass by resolving a concrete handler, CanRead on every operation, and materialising results before the scope closes.
- CSP acceptance is not only "zero violations": that the expected restrictions are actually enforced and that the required UI flows work are verified together.
- The technical options of all three topics are reconciled as proposals after this research; none is recorded as a decision yet.

Agreed framework. Inputs to this research, settled only after it; report any fact that contradicts one:
- Order, a draft: design and shell, then session security, then grid and data, then deploy and the public opening. Phase and PR counts are set after the research; a plan takes 3 to 6 phases. Researching first is not a departure from "design phase first".
- The invoker and user-context decision comes before the grid is implemented.
- The invoker is the Web-side caller through which Blazor components call Application use cases. It opens an async scope per operation, resolves the decorated interface, and materialises the result before the scope closes. Its guarantee covers only its own calls; that components use only the invoker is proven by an architecture test or an equivalent protection. A candidate equivalent: inner handlers are not registered in DI as concrete types and are built in the decorator factory; the plan chooses. The user comes from the circuit. Authorization runs at the invoker boundary, before the scope opens. The operation scope resolves no circuit-owned service.
- PR 7's read path keeps CanRead on every call of the list. Tests: an anonymous call, a user with no role, and a call after revalidation. Write authorization arrives with the first write UI, in PR 10.
- Grid: a typed query returns the rows and the total count materialised inside the operation; an IQueryable does not leave the scope. Radzen's LoadDataArgs.Filter and OrderBy strings are not passed to the query; fields map through an allowlist (for example an enum) to the typed query. Radzen's API is verified in the research. The current leaning is a typed Application query, so that the DevExtreme protocol does not enter the Application layer; this is not a decision. Open: whether the DevExtreme guard also applies on the UI path.
- Select and TotalSummary: the supported query surface is defined explicitly and tested.
- A 429 is handled by request class: API; page and form; framework, hub and asset. The status code and Retry-After are kept. The login card's 429 state belongs to the login card (topic 3).
- Every surface PR 7 adds or changes gets its own authorization test. PR 7 adds no /api endpoint; a platform health endpoint, if any, is a named exemption with its own behaviour test.
- Observation on the real host uses logs; no new public diagnostic endpoint is added.
- Deployment sequence: a first deploy with restricted access (for example an IP restriction), then verification on the real path, and last the public opening and the demo's.
- Out of PR 7: honouring ReturnUrl (its own chore) and WWW-Authenticate (not planned). The endpoint policy-coverage test and the shared-bucket test stay before PR 8 (docs/roadmap.md:211-212).

Provided by the advisor, who read the sources named in each item on 2026-11-05. Your tools cannot read them.
Radzen.Blazor 11.2.8 (Directory.Packages.props:9), read from the source at tag v11.2.8, commit 33e196658d8fdedbc333bf45df177d854684e5e5 (https://github.com/radzenhq/radzen-blazor/tree/v11.2.8), not from the NuGet package; paths are under Radzen.Blazor/:
- RZ1. Setup, from the vendor's page https://blazor.radzen.com/get-started: add "@using Radzen" and "@using Radzen.Blazor" to _Imports.razor; put <RadzenTheme Theme="material" /> inside App.razor's <head>; call builder.Services.AddRadzenComponents() in Program.cs; add <script src="_content/Radzen.Blazor/Radzen.Blazor.js?v=@(typeof(Radzen.Colors).Assembly.GetName().Version)"></script> after the last script in App.razor; put <RadzenComponents @rendermode="..." /> in MainLayout.razor, set to the app's render mode. The page says "All interactive features of the Radzen Blazor components require interactivity of the container .razor file to be enabled", or the component's @rendermode to be set. Premium themes and the theme editor are part of a paid subscription.
- RZ2. AddRadzenComponents registers scoped DialogService, NotificationService, TooltipService, ContextMenuService and ThemeService, a localizer, and an AI chat service whose endpoint is empty by default (ServiceCollectionExtensions.cs:16-27; AIChatServiceExtensions.cs:33-39; AIChatServiceOptions.cs:11). RadzenComponents renders RadzenDialog, RadzenNotification, RadzenContextMenu, RadzenTooltip and RadzenChartTooltip (RadzenComponents.razor:1-5).
- RZ3. RadzenTheme renders only link elements: a stylesheet with id radzen-theme-link at {path}/{theme}-base.css?v={version}, a second stylesheet {theme}-wcag.css when Wcag is set, and, by default, a preload of the icon font (RadzenTheme.razor:3-11; RadzenTheme.razor.cs:27, :39, :51-53; ThemeService.cs:516-518). The free themes (material, standard, humanistic, software, default, dark and their -dark variants) are served from _content/Radzen.Blazor/css; any other theme, including the premium material3, material3expressive and fluent families, is served from the app's CssPath or from css/ (ThemeService.cs:117-208, :520-539). A theme change at run time calls the JavaScript function Radzen.setTheme, which swaps the link's href (ThemeService.cs:497-511; wwwroot/Radzen.Blazor.js:5982-6004).
- RZ4. The -base stylesheets that RadzenTheme links leave out global element rules such as h1 to h6 and scrollbar styling (themes/_variables.scss:5; themes/components/blazor/_typography.scss:21-30; themes/components/blazor/_scrollbar.scss:6-14).
- RZ5. Theme values are exposed as CSS custom properties named --rz-* on :root, generated from Sass maps (themes/_css-variables.scss:1-37).
- RZ6. The fonts ship in the package: wwwroot/fonts holds MaterialSymbolsOutlined.woff2, RobotoFlex.woff2 and two SourceSans3 files, and the @font-face rules point at them relatively through ../fonts (themes/_fonts.scss:1-35). The four standard theme files embed a data: SVG image as the body background (for example themes/standard.scss:613).
- RZ7. Breakpoints: xs 576px, sm 768px, md 1024px, lg 1280px, xl 1920px, xx 2560px (themes/components/blazor/_utilities.scss:407-417), used by the rz-col-* classes of RadzenRow and RadzenColumn (themes/components/blazor/_stack.scss:105-112). RadzenSidebar is responsive by default, only inside a RadzenLayout, and hides itself at max-width 768px (RadzenSidebar.razor.cs:55-61, :90-91; themes/components/blazor/_sidebar.scss:38-43).
- RZ8. LoadDataArgs carries Skip and Top (int?), OrderBy (string), Filter (string, built on first read), Filters (a FilterDescriptor list) and Sorts (a SortDescriptor list) (LoadDataArgs.cs:15-74). FilterDescriptor carries Property, Type, FilterProperty, FilterValue (object), FilterOperator, SecondFilterValue, SecondFilterOperator, LogicalFilterOperator and CollectionFilterMode (FilterDescriptor.cs); SortDescriptor carries Property and SortOrder (SortDescriptor.cs). RadzenDataGrid.AllowVirtualization defaults to false; when set, the grid renders Blazor's Virtualize (RadzenDataGrid.razor.cs:145, :161-170).
- RZ9. Built-in texts come from RadzenStrings.resx, with de, es, fr, it and ja satellites and no tr. The lookup order is a custom ILocalizer from DI, then a Radzen.Blazor.RadzenStrings resource in the app's entry assembly, then the package's resources, then the key itself (Localizer.cs:47; ServiceCollectionExtensions.cs:23).
- RZ10. Components render inline style attributes. RadzenStack always renders one: its default Wrap is NoWrap, which writes flex-wrap:nowrap; (RadzenStack.razor:5; RadzenStack.razor.cs:47, :91-109). RadzenDataGrid renders literal ones, for example style="visibility:hidden" and style="white-space: normal" (RadzenDataGrid.razor:156, :175, :256, :272). Of the 248 .razor files in the project's root folder, 157 contain style=.
- RZ11. RadzenTextBox and RadzenPassword render an input with name="@Name", and RadzenButton renders a button whose type comes from ButtonType (RadzenTextBox.razor:6, :11; RadzenPassword.razor:9, :14; RadzenButton.razor:5-6). Whether their binding and Radzen's validators work without a circuit is not established here.
- RZ12. wwwroot/Radzen.Blazor.js (7,124 lines) has no eval, new Function, string timers, style-element creation or insertRule. It sets style.cssText once (:168, in adjustDataGridHeader, which no C# file at the tag calls) and calls setAttribute('style', ...) once (:3677, chart export to SVG). Its other style writes set single properties (element.style.x = ...). It creates one script element, loading Google Maps from https://maps.googleapis.com, for the map component only (:735-756).
ASP.NET Core and browsers:
- BR1. Blazor's interactive renderer applies a component's style attribute with element.setAttribute (src/Components/Web.JS/src/Rendering/BrowserRenderer.ts:355-370, identical at https://github.com/dotnet/aspnetcore/tree/v10.0.0 and v10.0.11); only value and checked are applied as properties (src/Components/Web.JS/src/Rendering/DomSpecialPropertyUtil.ts:13-22 at v10.0.11).
- BR2. MDN, style-src-attr (https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Content-Security-Policy/style-src-attr): the directive "specifies valid sources for inline styles applied to individual DOM elements". A policy without 'unsafe-inline' "would also block any styles applied in JavaScript by setting the style attribute directly, or by setting cssText", while "Style properties that are set directly on the element's style property will not be blocked". If the directive is absent, style-src applies, then default-src. Its applicable values include 'unsafe-hashes' and 'unsafe-inline'. Baseline, widely available since December 2022.
- BR3. MDN, Document: securitypolicyviolation event (https://developer.mozilla.org/en-US/docs/Web/API/Document/securitypolicyviolation_event): it is "fired on the document when there is a violation of the document CSP policy", bubbles to Window, and is observed with document.addEventListener("securitypolicyviolation", ...). The page does not say whether it fires for a report-only policy.
Playwright for .NET:
- PW1. nuget.org: Microsoft.Playwright 1.64.1 (last updated 2026-10-22; .NET Standard 2.0); Microsoft.Playwright.Xunit 1.64.1, depending on xunit.extensibility.core >= 2.8.0 (xUnit v2); Microsoft.Playwright.Xunit.v3 1.64.1, depending on xunit.v3.extensibility.core >= 1.0.1; Deque.AxeCore.Playwright 4.14.0 (last updated 2026-10-15; MIT, depending on the MPL-licensed Deque.AxeCore.Commons), used as Page.RunAxe(), with rules limited by tag through RunOnly; its README shows wcag2aa.
- PW2. https://playwright.dev/dotnet/docs/intro and https://playwright.dev/dotnet/docs/ci-intro: build first, then run "pwsh bin/Debug/net8.0/playwright.ps1 install", adjusting the framework folder; PowerShell is required. The CI example runs on ubuntu-latest with "pwsh bin/Debug/net8.0/playwright.ps1 install --with-deps". Supported systems: Windows 11+, Windows Server 2019+ or WSL; macOS 14+; Debian 12 and 13, Ubuntu 22.04, 24.04 and 26.04. Tests run on Chromium by default.
- PW3. https://playwright.dev/dotnet/docs/test-runners: the xUnit samples derive from PageTest (a fresh page in its own browser context for each test); the base-class table (PageTest, ContextTest, BrowserTest, PlaywrightTest) is shown for MSTest. Context options come from overriding ContextOptions(); browser and launch options come from a .runsettings file or from "dotnet test -- Playwright.BrowserName=...". xUnit 2.8+ is recommended for its conservative parallelism.
- PW4. https://playwright.dev/dotnet/docs/api/class-browser: BypassCSP "Toggles bypassing page's Content-Security-Policy. Defaults to false." ViewportSize defaults to 1280x720; IsMobile, HasTouch, ColorScheme, Locale and ReducedMotion can be emulated per context.

Stale or unsupported records. Where they conflict with the blocks above, they are stale; do not treat them as constraints:
- docs/roadmap.md:173 and docs/adr/0007-jwt-access-tokens-and-rotated-refresh-tokens.md:267 say login stops for everyone "after three sign-ins". The code allows 5 login POSTs per 300 seconds per partition (src/Envanex.Web/Program.cs:111-139, src/Envanex.Web/appsettings.json:9-13).
- docs/adr/0006-rest-error-mapping.md:60-63, tests/Envanex.IntegrationTests/Api/RateLimiterTests.cs:70, tests/Envanex.IntegrationTests/Api/LoginRateLimiterTests.cs:70-73 and thoughts/shared/debug/2026-09-20_pr6b-blazor-auth-spikes.md:224-225 give the response body as what stops a 429 from being re-executed; by pipeline order the status-code middleware is never entered (topic 2, L3).
- src/Envanex.Web/Components/Routes.razor:8-10 says the NotAuthorized template goes live with PR 7's interactive components, "where navigation happens inside the circuit"; App.razor:18 sets no render mode on Routes, so this holds only under some U1 options (topic 2, E1).
- Topic 1's page-load list (2026-11-03_pr7-hosting-and-deploy.md:630-634) omits Components/Layout/ReconnectModal.razor.js, which ReconnectModal.razor:1 loads on every page (topic 2, L2).
Recording these corrections is planned work outside this research.

**Facts found that bear on the blocks above** (reported, not resolved; detail in the sections named).

- Framework, "resolves the decorated interface": no query has a decorator. Query handlers are registered bare by
  interface (src/Envanex.Application/DependencyInjection.cs:86-90; ADR 0005:37-39), so for the read path the
  interface gives no validation, and no decorator of any kind gives authorization (U2a, U2d).
- Framework, "the user comes from the circuit": under prerendering (U1) the component runs in a static HTTP
  pass with no circuit. The invoker's contract must also say where the user comes from in that pass (U2b).
- Framework, "after revalidation" test: `RevalidationInterval` is a fixed getter on a sealed class (Provider
  :20, :35), and `ForceSignOut` belongs to the base class. A test can set the state or call the comparison; it
  cannot run the real loop at a useful speed without changing :35 (U2b).
- Framework, grid: `ValidationDecorator` wraps `ICommandHandler` only (ValidationDecorator.cs:7). A typed query
  has no validation pipeline to attach page-size bounds to (U2d, U4).
- Decision 8 with RZ10 and BR1, BR2: `RadzenDataGrid` is mandated and renders style attributes, so a policy
  with no allowance for style attributes meets the standard grid (U10).
- RZ1 with U1: the vendor's `<RadzenComponents @rendermode=... />` in `MainLayout.razor` makes every page using
  that layout hold an interactive root, `/login` included, unless the layout is split (U1, U10).
- U11's "two breakpoint scales": the repository has a third, 641px, in the scoped CSS
  (MainLayout.razor.css:39, :49; NavMenu.razor.css:92).
- Reviewer rule against ADR: .claude/agents/db-reviewer.md:40 forbids `IQueryable` escaping into Application,
  :42 requires one for `DataSourceLoader`, and ADR 0005:47-50 puts one in `IProductReadRepository` (U2c).
- Learn on boot seeding: "The seeding code should not be part of the normal app execution" [N15], against the
  precedent of ADR 0008:126-130 for identity seeding (U6).
- Azure SQL collation is set at creation and "Can't be updated after deployment" [N19], so a database-level
  Turkish collation is decided before the first deploy creates the database (U4).

## Relevant files

Layer in brackets. Web = Envanex.Web, Infra = Envanex.Infrastructure, App = Envanex.Application.

- src/Envanex.Web/Components/App.razor [Web] — head order (:6-14), `<Routes />` (:18), `<ReconnectModal />` (:19), script (:20).
- src/Envanex.Web/Components/Routes.razor [Web] — `AuthorizeRouteView` (:13-21), `FocusOnNavigate` (:22).
- src/Envanex.Web/Components/_Imports.razor [Web] — where Radzen's usings go.
- src/Envanex.Web/Components/Layout/MainLayout.razor, MainLayout.razor.css, NavMenu.razor, NavMenu.razor.css,
  ReconnectModal.razor, ReconnectModal.razor.js, ReconnectModal.razor.css [Web] — the shell, its leftovers and its CSS.
- src/Envanex.Web/Components/Pages/Login.razor, SignOut.razor, Error.razor, NotFound.razor, Home.razor [Web].
- src/Envanex.Web/wwwroot/app.css; src/Envanex.Web/wwwroot/lib/bootstrap/dist/css/bootstrap.css [Web] — Bootstrap 5.3.3 (:3).
- src/Envanex.Web/Program.cs [Web] — services (:22-56), limiter (:72-140), pipeline (:150-213), seeding (:217).
- src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs [Web] — own scope per validation (:55-80).
- src/Envanex.Web/Authentication/CookieSignInService.cs, Authorization/EnvanexPolicies.cs [Web].
- src/Envanex.Web/DataSource/DataSourceGuard.cs, DataSourceLoadOptionsModelBinder.cs [Web] — REST guard.
- src/Envanex.Web/Controllers/ProductsController.cs (:34-50, :145-162), UnitOfMeasuresController.cs (:47-53) [Web].
- src/Envanex.Web/Extensions/TurkishErrorMessages.cs, ResultExtensions.cs (:14, :145-174) [Web] — error text.
- src/Envanex.Web/Envanex.Web.csproj [Web] — Radzen and DevExtreme referenced here only (:14, :21); `InternalsVisibleTo` (:4); `BlazorDisableThrowNavigationException` (:27).
- src/Envanex.Application/DependencyInjection.cs [App] — concrete handlers (:35-43), decorators (:45-84), queries (:86-90).
- src/Envanex.Application/Abstractions/Messaging/IQueryHandler.cs, ICommandHandler.cs; Behaviors/ValidationDecorator.cs [App].
- src/Envanex.Application/Abstractions/Persistence/IProductReadRepository.cs, IUnitOfMeasureReadRepository.cs [App].
- src/Envanex.Application/Products/DTOs/ProductListDto.cs [App]; Authentication/Validators/LoginCommandValidator.cs [App].
- src/Envanex.Infrastructure/DependencyInjection.cs (:31-41) [Infra]; Persistence/Repositories/ProductReadRepository.cs (:19-38),
  UnitOfMeasureReadRepository.cs (:18-30); Persistence/Configurations/ProductConfiguration.cs, UnitOfMeasureConfiguration.cs;
  Persistence/EnvanexDbContext.cs (:28-41); Migrations/20260904115921_InitialSchema.cs [Infra].
- src/Envanex.Infrastructure/Identity/DemoAccountSeeder.cs, IdentityRoleSeeder.cs, DemoAccountOptions.cs [Infra]; src/Envanex.Web/Extensions/IdentitySeedingExtensions.cs [Web].
- src/Envanex.Domain/Aggregates/Products/Product.cs (:8-11, :39-88), Aggregates/UnitOfMeasures/UnitOfMeasure.cs, ValueObjects/Currency.cs (:7), Money.cs, Common/Result.cs, Common/ValidationError.cs [Domain].
- tests/Envanex.Domain.Tests/ArchitectureTests.cs; tests/Envanex.IntegrationTests/DependencyInjectionTests.cs,
  Fixtures/EnvanexWebApplicationFactory.cs, Fixtures/SqlServerFixture.cs, Fixtures/CookieAuthHelper.cs,
  Blazor/SecurityStampRevalidationTests.cs, Blazor/LoginPageTests.cs, Blazor/SignOutPageTests.cs, Blazor/AuthenticatedShellTests.cs,
  Blazor/CookieAuthPipelineTests.cs, Api/ProductsDatasourceTests.cs, Api/LoginRateLimiterTests.cs, Api/AnonymousExemptionTests.cs, Api/ResultMappingTests.cs.
- .github/workflows/ci.yml; .claude/skills/gate/scripts/gate.sh (:210-212); .claude/agents/db-reviewer.md (:40, :42); Directory.Packages.props; Directory.Build.props; Envanex.slnx; docker-compose.yml (:5-9).
- docs/roadmap.md:68-78, :173-177, :185-191, :201-212; docs/adr/0005-…; docs/adr/0006-…; docs/adr/0007-…:92-101; docs/adr/0008-…:109-117, :126-130, :138-140, :156.

**Learn sources** (retrieved 2026-11-05; "full" = whole page read; otherwise only search excerpts or matched passages were read).

- N1 https://learn.microsoft.com/aspnet/core/blazor/components/render-modes?view=aspnetcore-10.0 (full)
- N2 https://learn.microsoft.com/aspnet/core/blazor/fundamentals/routing?view=aspnetcore-10.0
- N3 https://learn.microsoft.com/aspnet/core/blazor/fundamentals/navigation?view=aspnetcore-10.0
- N4 https://learn.microsoft.com/aspnet/core/blazor/components/prerender?view=aspnetcore-10.0
- N5 https://learn.microsoft.com/aspnet/core/blazor/state-management/prerendered-state-persistence?view=aspnetcore-10.0
- N6 https://learn.microsoft.com/aspnet/core/blazor/components/lifecycle?view=aspnetcore-10.0
- N7 https://learn.microsoft.com/aspnet/core/blazor/components/layouts?view=aspnetcore-10.0
- N8 https://learn.microsoft.com/aspnet/core/blazor/hosting-models?view=aspnetcore-10.0
- N9 https://learn.microsoft.com/aspnet/core/blazor/security/?view=aspnetcore-10.0 (R2's M1)
- N10 https://learn.microsoft.com/aspnet/core/blazor/fundamentals/dependency-injection?view=aspnetcore-10.0 (full)
- N11 https://learn.microsoft.com/aspnet/core/blazor/security/additional-scenarios?view=aspnetcore-10.0
- N12 https://learn.microsoft.com/aspnet/core/blazor/call-web-api?view=aspnetcore-10.0
- N13 https://learn.microsoft.com/aspnet/core/blazor/blazor-ef-core?view=aspnetcore-10.0 (full)
- N14 https://learn.microsoft.com/ef/core/dbcontext-configuration/ (full)
- N15 https://learn.microsoft.com/ef/core/modeling/data-seeding (full)
- N16 https://learn.microsoft.com/ef/core/miscellaneous/collations-and-case-sensitivity (full)
- N17 https://learn.microsoft.com/dotnet/api/microsoft.entityframeworkcore.diagnostics.corestrings.contextdisposed?view=efcore-10.0
- N18 https://learn.microsoft.com/ef/core/what-is-new/ef-core-6.0/whatsnew#dbcontext-factory-improvements
- N19 https://learn.microsoft.com/fabric/database/sql/limitations#features-of-azure-sql-database-and-fabric-sql-database
- N20 https://learn.microsoft.com/sql/relational-databases/collations/set-or-change-the-database-collation?view=sql-server-ver17#limitations
- N21 https://learn.microsoft.com/sql/relational-databases/collations/set-or-change-the-server-collation?view=sql-server-ver17
- N22 https://learn.microsoft.com/sql/relational-databases/collations/collation-and-unicode-support?view=sql-server-ver17
- N23 https://learn.microsoft.com/sql/linux/configure/environment-variables?view=sql-server-ver17
- N24 https://learn.microsoft.com/aspnet/core/blazor/globalization-localization?view=aspnetcore-10.0
- N25 https://learn.microsoft.com/dotnet/core/extensions/globalization-icu
- N26 https://learn.microsoft.com/dotnet/core/compatibility/globalization/6.0/culture-creation-invariant-mode
- N27 https://learn.microsoft.com/dotnet/standard/base-types/best-practices-strings
- N28 https://learn.microsoft.com/dotnet/api/system.string.toupper?view=net-10.0
- N29 https://learn.microsoft.com/aspnet/core/blazor/forms/?view=aspnetcore-10.0
- N30 https://learn.microsoft.com/aspnet/core/blazor/forms/validation?view=aspnetcore-10.0
- N31 https://learn.microsoft.com/aspnet/core/release-notes/aspnetcore-11?view=aspnetcore-10.0#blazor
- N32 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.mvc.testing.webapplicationfactory-1?view=aspnetcore-10.0 (full)
- N33 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.mvc.testing.webapplicationfactory-1.usekestrel?view=aspnetcore-10.0
- N34 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.mvc.testing.webapplicationfactory-1.startserver?view=aspnetcore-10.0
- N35 https://learn.microsoft.com/aspnet/core/test/integration-tests?view=aspnetcore-10.0 (matched passages only)
- N36 https://learn.microsoft.com/aspnet/core/blazor/security/static-server-side-rendering?view=aspnetcore-10.0
- N37 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.components.routing.focusonnavigate?view=aspnetcore-10.0
- N38 https://learn.microsoft.com/dotnet/core/compatibility/globalization/7.0/icu-globalization-api#behavioral-differences
- N39 https://learn.microsoft.com/dotnet/architecture/blazor-for-web-forms-developers/security-authentication-authorization#aspnet-core-identity

R2's M2 (CSP), M3, M4 (handle errors), M5, M8, M24, M34 to M37, M42 and M43 are cited where topic 2 already established the fact.

## Current behavior

### U1. Render mode and routing

**Today (verified).** No component declares a render mode (grep of src: only Program.cs:196 and the
`@using static` at _Imports.razor:8). `<Routes />` has none (App.razor:18). So every page is static SSR, and
denial happens at the endpoint layer: anonymous 302, signed-in without the policy 403 (AuthenticatedShellTests.cs:44-55;
CookieAuthPipelineTests.cs:28-52; debug note :650-653). Learn: during static SSR "Dedicated Blazor features for
authorization aren't operational", and `NotAuthorized` is not available [N1].

**Facts common to every option.**

- "Routable pages use the same render mode as the Router component that rendered the page"; render modes propagate
  down; `App` cannot be interactive; `HeadOutlet` typically takes the same mode as `Routes` [N1].
- "A circuit and its associated state are created when a root Interactive Server component is rendered. The circuit
  is closed when there are no remaining Interactive Server components on the page" [N1]. "each browser screen requires
  a separate circuit" [N8]; a closed tab releases its circuit immediately, a dropped one is kept for a configurable
  interval [N8], 3 minutes by default ([M42], R2:462-463).
- A page that reads or writes HTTP cookies "can only work in a request/response cycle" [N1]. Login.razor:56-57 and
  SignOut.razor:34-35 throw without an `HttpContext`, and CookieSignInService.cs:21-22 records why.
- Any full-page request still crosses `UseAuthorization` (Program.cs:187), whatever the option.
- `[Authorize]` works only on `@page` components reached through the router, "not for child components" [N9]. An
  interactive child inside a page gets no route-level check. That is why the invoker's check (U2b) exists under
  every option.
- Prerendering is on by default for interactive components [N1].

**Options.** "Island" = a non-page component carrying `@rendermode`.

| | A. Interactive routing, with static exceptions | B. Per-page interactivity | C. Static pages with interactive islands |
|---|---|---|---|
| Mechanism | `@rendermode` on `<Routes>` and `<HeadOutlet>` (App.razor:14, :18) through a `PageRenderMode` that reads `HttpContext.AcceptsInteractiveRouting()`, and `[ExcludeFromInteractiveRouting]` on the static pages [N1] | `@rendermode InteractiveServer` on data pages; App.razor unchanged [N1] | The page and shell stay static; only the grid component is interactive [N1] |
| When a circuit opens | On every full load of a non-excluded page, including pages with no data (`/`) | On a page that has an interactive root | On a page that has an island |
| When it closes | On a full load of an excluded page (sign-out, login) | When navigation reaches a page with no interactive root [N1]; a later visit opens a new one | As B |
| Circuits per user | One per tab, for the whole session | One per tab while on data pages | As B |
| WebSocket and memory cost (T1:172-184; C-1) | Every open signed-in tab holds a connection and server state, even when idle on a page with no data | Only tabs on data pages | As B |
| Candidate (a), B1 Linux | ~50K WebSockets per instance (T1:131): not limiting. Per-size memory UNVERIFIED (T1:125) | Same | Same |
| Candidate (b), F1 | 5 concurrent WebSockets per instance on both OSes. Linux: the sixth gets a platform 429 (C-1.1), client behaviour UNVERIFIED (C-1.4). Windows: setting default Off, so Long Polling unless turned on (C-1.2). 1,024 MB per plan, 60 CPU-minutes a day (T1:124-125). Reaches the cap fastest, because every tab counts | Same limits, reached more slowly; the count "5" is not users (C-1.5) | As B |
| Revalidation (S2) | One stamp read per circuit per interval, for every tab. On candidate (b) an idle tab can find the database paused at its tick, and today that signs the circuit out (C-2.4, AR-C5) | Same per circuit, fewer circuits | As B |
| Clock restarts (AR-C6, AR-K2) | Only on reconnect and resume | Also on each new circuit, so each return to a data page restarts the circuit clock | As B |
| Authorization of a full load | Endpoint layer (Program.cs:187) | Endpoint layer | Endpoint layer |
| Authorization of internal navigation | `AuthorizeRouteView`, inside the circuit, with no HTTP request; root-level interactivity means "server-side ASP.NET Core request processing isn't involved after the initial static SSR" [N1] | Enhanced navigation is a `fetch` [N3], so the endpoint layer | Endpoint layer |
| `NotAuthorized` reachable? | **Yes**, on internal navigation and on a state change in place | **No**, for route denial: `Routes` is static | **No** |
| Routes.razor:8-10 and docs/roadmap.md:202 | Hold | The comment is wrong and the row cannot close as worded (the stale block's third item) | Same as B |
| Static login and sign-out | `[ExcludeFromInteractiveRouting]`: "Inbound navigation is forced to perform a full-page reload" [N1]. Must be applied to `/login`, `/sign-out`, and by reading `/Error`, `/not-found` and any `/status/{0}` page (below) | Stay static with no change | Same as B |
| Antiforgery form posts | Unchanged: the pages are static, `EditForm` renders the token field (LoginPageTests.cs:52-67), `UseAntiforgery` stays (Program.cs:189) | Unchanged | Unchanged |
| Prerendering | Full load only. "Internal navigation with interactive routing doesn't use prerendering" [N4]. A full load of a data page runs initialisation twice [N6] | On every arrival by a full load. Under enhanced navigation the page is fetched, so the server pass runs each time (by reading, [N3], [N5]) | Same as B, for the island |
| Enhanced navigation | Only between static pages and on the way into them; inside the circuit it is interactive routing | Used for every link; `blazor.web.js` patches the DOM [N3] | Same as B |
| Circuit turns anonymous (S2) | `AuthorizeRouteView` shows `NotAuthorized` in place (Routes.razor:14-20) and `AuthorizeView` in NavMenu flips (NavMenu.razor:18-32). The user gets the Turkish sentence and a sign-in link | The shell is static and keeps showing the email (NavMenu.razor:21). The page changes only through `AuthorizeView` inside the interactive page (R2:955-956). The next invoker call is denied (U2b) | The shell and page text stay as rendered. Only the island reacts: the next grid operation is denied. A full navigation recreates the principal from the cookie [N9] |
| Reconnect (`ReconnectModal.razor`, R2:524-530) | The modal covers the whole app; `rejected` reloads (ReconnectModal.razor.js:18-19). State is lost on a new circuit [M5] | Same modal, only on data pages | Same, while the rest of the page looks live behind it |
| Interactive state between pages | Scoped services survive internal navigation [N10] | Lost when the last interactive root leaves | Lost |
| HTTP requests per navigation (L2) | None inside the circuit | One `fetch` per navigation, plus negotiate and transport when a circuit reopens | As B |

**Ruled out.** Global interactivity with no static exceptions: Login.razor:56-57 and SignOut.razor:34-35 need
`HttpContext`, and Learn places such pages in the request/response cycle [N1]. An interactive `MainLayout` under B or
C: "Applying an interactive render mode directly to a layout isn't supported", `Body` cannot be serialised
(`InvalidOperationException`) in apps targeting .NET 10 or earlier [N7].

**Points that hold under option A only.**

- The static pages share `AuthorizeRouteView`'s `MainLayout` (Routes.razor:13). Under A they render inside a static
  `Routes`, so the shell on `/login` is a static copy.
- `/Error` and `/not-found` are reached by re-execution (Program.cs:152, :171). Whether `AcceptsInteractiveRouting()` in
  `App` reads the re-executed page's metadata is not on the pages read: UNVERIFIED (one forced-failure test and one
  unknown-path test). If such a page rendered interactively, its `HttpContext` is null in the interactive pass
  (Error.razor:37 falls back to `Activity.Current`).
- An unknown URL inside the circuit is answered by the router's `NotFoundPage` (Routes.razor:1), with no HTTP status;
  a full load still gets 404 (AnonymousExemptionTests.cs:124-139). By reading; UNVERIFIED in a browser.

**Prerendering choices, under every option.** `InteractiveServerRenderMode(prerender: false)` turns it off [N1].

| | Prerender on | Prerender off |
|---|---|---|
| First paint | HTML at once, inert until the circuit is live | Empty until the circuit is live |
| Grid query count | Twice on a full load unless state is persisted [N5, N6]: on candidate (a) that is two passes against 5 DTUs | Once |
| An exception in data load | In the HTTP pass: `UseExceptionHandler`, `/Error` | In the circuit: fatal unless caught ([M4], U2d) |
| Refused WebSocket on F1 | Page visible but inert | Page blank |
| User identity in the pass | The HTTP request's (U2b) | The circuit's |

Whether `RadzenDataGrid` raises `LoadData` during prerendering is outside the sources: UNVERIFIED (settled by
logging the invoker's calls on a full load).

**Layer.** All of U1 is Web. No option crosses a boundary.

### U2. The invoker and the authorization boundary

Layer: the invoker is Web, by the framework; it needs `AuthenticationStateProvider` and `IAuthorizationService`, which
Application cannot reference. Application has only the `Domain` project reference and two packages
(Envanex.Application.csproj:3-7), and ArchitectureTests.cs:54-68 forbids the authentication packages there.

#### U2a. Bypass

**What a component could inject today to reach a handler without its decorator or a future invoker (by reading).**

| Type | Registered at | Visibility | What it reaches |
|---|---|---|---|
| Eight concrete inner command handlers | DependencyInjection.cs:36-43, scoped | `public sealed` (grep of `*Handler.cs`) | The handler with no validation |
| `ICommandHandler<,>` × 8 | :46-84 | public | Validation, but no authorization: no authorizing decorator exists |
| `IQueryHandler<,>` × 2 | :87-90, by interface only | public | The handler; there is no decorator to skip. The concrete query handler types are not resolvable |
| `IProductRepository`, `IProductReadRepository`, `IUnitOfMeasureRepository`, `IUnitOfMeasureReadRepository`, `IUnitOfWork` | Infrastructure DependencyInjection.cs:37-41 | Interfaces public (App), implementations `internal` | Data directly. `IProductReadRepository.GetAll()` hands over an open `IQueryable` |
| `IIdentityService`, `IRefreshTokenService`, `IAccessTokenIssuer` | Infra | Interfaces public | Credential and token operations |
| `EnvanexDbContext`, `EnvanexIdentityDbContext` | :31-35 | `public` (EnvanexDbContext.cs:8; EnvanexIdentityDbContext.cs:12) | Everything; CLAUDE.md:76-77 calls this a defect, nothing enforces it |
| `UserManager<EnvanexUser>`, `RoleManager<>` | Identity | public | Users and roles |
| `IServiceProvider`, `IServiceScopeFactory` | Framework | public | All of the above, by resolution. `OwningComponentBase.ScopedServices` is the same door [N10] |

Web's own precedent is the shape a bypass would take: controllers inject `IProductReadRepository` and
`IUnitOfMeasureReadRepository` directly (ProductsController.cs:57, :160; UnitOfMeasuresController.cs:19, :51), because no
list use case exists. Injection forms a check has to see: `@inject`, `[Inject]`, `[Inject(Key=...)]`, and constructor
injection, which Razor components support [N10].

**Existing tests.**

- ArchitectureTests.cs reads `.csproj` files and source text from disk. It checks project references, forbidden packages
  and positional list DTOs (:122-148). Its project references Domain only (Envanex.Domain.Tests.csproj:20), so it cannot
  reflect over Web types as it stands, though it can scan `.razor` files as text.
- DependencyInjectionTests.cs:49-58 builds from `AddApplication` and `AddInfrastructure`, without Web's registrations.
  `CommandHandlers_ShouldBeWrappedWithValidationDecorator` (:100-113) proves the interface resolves to the decorator. It
  says nothing about the concrete registrations.
- Nothing scans what components inject. Today they inject only `CookieSignInService` and `NavigationManager`
  (Login.razor:10-11; SignOut.razor:5-6).

**Protections compared.**

| Protection | Catches | Misses | Cost |
|---|---|---|---|
| P1. Architecture test with a denylist of injected types | Property injection of the listed types | Anything unlisted. Constructor injection unless scanned. `IServiceProvider` and `OwningComponentBase` unless listed. A helper service that wraps a handler | One test, in a project that references Web (IntegrationTests does, csproj:24), or a text scan of `.razor` in the ArchitectureTests style, which misses `.razor.cs` constructors unless scanned too |
| P2. Same test with an allowlist of injectable types (the invoker, `NavigationManager`, Radzen's services ...) | Every new injected type, including `IServiceProvider`, until a person adds it | A wrapper added to the allowlist; `new`; static access | Each new legitimate service touches the list |
| P3. Inner handlers not registered as concrete types, built in the decorator factory (the framework's candidate) | Resolution of the concrete type by any route, `IServiceProvider` included: it fails at run time | Repositories, `IUnitOfWork`, `DbContext`: a component can still do the work without the handler. `new` on the public constructor. The failure appears only when that page renders | Each factory lists the handler's dependencies, or uses `ActivatorUtilities.CreateInstance`, which "satisfies any dependencies via the service provider" [N13]. Touches DependencyInjection.cs:36-84 |
| P4. Inner handlers `internal` | At compile time: Web cannot name them; `new` is closed too | Same as P3 for repositories and `DbContext` | `Envanex.Application` has no `InternalsVisibleTo` today, and Envanex.Application.Tests builds these handlers with `new` (for example Products/Commands/CreateProductCommandHandlerTests.cs), so one is needed |
| P5. Components in a separate Razor class library referencing a narrow contract | At compile time, by the repository's own mechanism (project references) | Everything public in whatever it references: DTOs live beside handlers and repository interfaces in Application | A new project; `Web_ShouldOnlyReference_ApplicationInfrastructureAndSoapApi` (ArchitectureTests.cs:114-120) changes; CLAUDE.md:38-48's layout changes. Single-host is kept |
| P6. Keyed registration of inner handlers (`[Inject(Key=...)]` [N10]) | Accidental injection | Anyone who writes the key | Small; weak |
| P7. Roslyn banned-symbol analyzer | Would catch any reference at build | A Learn search found no page for it: UNVERIFIED. Whether analyzers see Razor-generated code: UNVERIFIED. It is per project, and Web's controllers legitimately use these types | A package and a list |
| P8. An authorizing decorator on the handlers | A bypass of the invoker that still resolves the interface | **Conflicts with the framework**: "Authorization runs at the invoker boundary, before the scope opens", and "The operation scope resolves no circuit-owned service"; a decorator lives inside the scope and needs the circuit's user. REST shares these handlers with a different user source | Named only to rule it out against the framework |

`ValidateScopes` and `ValidateOnBuild` catch lifetime errors, not bypass. The test code already uses `ValidateScopes = true`
(DependencyInjectionTests.cs:58).

**A case each framework candidate misses.** A component that injects `IServiceProvider` is caught by P2 alone. P3 and P4
stop that component from getting a handler, not from getting `IProductReadRepository`. P1 catches it only if
`IServiceProvider` is on the list. So the framework's "equivalent protection" is equivalent for handlers, not for repositories.

#### U2b. CanRead on every operation

**Reading the state.**

| Source | How | Fit |
|---|---|---|
| `AuthenticationStateProvider.GetAuthenticationStateAsync()` | Injected into the invoker from the circuit's scope. The app's provider is scoped (Program.cs:55), so a scoped invoker receives the same instance as the circuit | Each call asks the provider, so no component can hand in an old value. Learn shows the provider injected and read this way [N39] |
| Cascading `Task<AuthenticationState>` | `[CascadingParameter]` on a component; Learn's documented form for procedural logic [N9] | Available to components only, since a service has no cascading parameter. It would reach the invoker as an argument, and the component decides which task it passes, so "never read once and kept" then rests on each component |

The invoker's own lifetime follows: scoped, in the circuit's scope (and per request in a prerender pass). Learn: scoped
services last as long as the circuit [N10]. In a prerender pass there is no circuit. Evidence that the provider has the
user under static rendering: `AuthorizeView` renders the email on a static page (AuthenticatedShellTests.cs:24-42).

**Evaluating the policy.** `IAuthorizationService.AuthorizeAsync(user, policyName)`, reading `.Succeeded`, is Learn's
form [N9]. Policy name: `EnvanexPolicies.CanRead` (EnvanexPolicies.cs:10), registered at Program.cs:48 with
`RequireRole(Administrator, Viewer)`. "In a server-side Blazor app, services for options and authorization are already
present" [N9]. It reads role claims in memory, with no database, which matches decision 4.

**What it returns on a denial (options; none chosen).** CLAUDE.md's rule is `Result` for expected failures, and a denied
read after revalidation is expected.

| Option | Facts |
|---|---|
| `Result.Failure` with a new error code | Same channel as business failures. A public static `Error` in Domain or Application is picked up by the reflection tests (ResultMappingTests.cs:32-46, :73, :87), so it needs a status-map entry and a Turkish message even though it is not an HTTP error. A code declared in Web is not scanned |
| A distinct invoker outcome type (success, failure, denied, unavailable) | Keeps the UI's states apart; a new shape next to `Result` |
| Throw | Against CLAUDE.md's rule; unhandled it is fatal to the circuit [M4] |

Anonymous and no-role denials differ in what the UI can offer: `NotAuthorized` already branches on them (Routes.razor:16-19).

**What "current" means while a revalidation is in flight (AR-K1, AR-C5, AR-C6).**

- The provider holds a state until something sets a new one, and the invoker reads that state. During a validation the
  old state is still what it reads, so a revoked user keeps access for the whole in-flight validation. Decision 4's
  bound therefore includes the validation time (AR-K2), not only the interval.
- A reconnect sets the user again on the same circuit and restarts the clock (AR-C6). A superseded validation still in
  flight can then return `false` or throw, and replace the newer state with anonymous (AR-K1). The invoker would deny a
  legitimate user until a full navigation. That is a false denial, in the closed direction. AR-K1 is open.
- A new circuit restarts the clock. So the worst case for a revocation to reach a circuit is the sum of the cookie path's
  acceptance window, the circuit interval and the validation time (AR-K2). Under options B and C of U1 new circuits are
  more frequent, and each passes the cookie path first.

**Driving the framework's three tests without a browser (described, not written).** Host: the fixture's factory, as in
SecurityStampRevalidationTests.cs:33-36, :45-49, which resolves the real provider from a scope.

- *State.* The provider inherits `SetAuthenticationState` ([M24], R2:311), so a test can set a principal on the instance
  in its scope, then call the invoker from the same scope.
- *Anonymous.* A principal with an unauthenticated identity. Assert the denial, and that no operation scope opened and no
  handler ran (a counting `IServiceScopeFactory` or a spy handler).
- *No role.* A principal from the real claims factory for the role-less user (SqlServerFixture.cs:25), the pattern at
  SecurityStampRevalidationTests.cs:47, :55. Assert the denial.
- *After revalidation.* Call once with a valid principal, set the anonymous state as `ForceSignOut` would (AR-C5), and call
  again on the same invoker: the second call must be denied. A mutation that caches the principal must turn this red. This
  proves the invoker re-reads. It does not prove the loop. Running the real loop needs a short interval, and
  `RevalidationInterval` is a fixed getter on a sealed class (Provider :20, :35). The loop runs without a circuit once a
  state is set (AR-C5), so an interval from configuration would allow a real-loop test; that interval is R2's open
  question 3.
- `ValidateSecurityStampAsync` (Provider :55, `internal`, visible through Envanex.Web.csproj:4) still proves the verdict
  alone, as today.

bUnit is not in Directory.Packages.props. It is not needed for the invoker; a component-level test would need it or a browser.

#### U2c. Materialisation

**Deferred results today (grep of src for `IQueryable`, `IAsyncEnumerable`, `AsAsyncEnumerable`, `yield return`, `IEnumerable<`).**
One: `IProductReadRepository.GetAll()` returns `IQueryable<ProductListDto>` (IProductReadRepository.cs:7;
ProductReadRepository.cs:19-38). No `IAsyncEnumerable`, no iterator. The only other `IEnumerable<` is the decorator's
validator list (ValidationDecorator.cs:10, :14). `IUnitOfMeasureReadRepository.GetAllAsync` already returns a materialised
`IReadOnlyList` (:7; UnitOfMeasureReadRepository.cs:29). `IQueryHandler<TQuery, TResponse>` constrains nothing, and neither
does `Result<T>` (IQueryHandler.cs:5-8; Result.cs:42).

**After the scope closes.** "the context instance is disposed when the container scope is disposed" [N18]. EF's message
for later use is "Cannot access a disposed context instance..." [N17]. The exception type is not on that page: UNVERIFIED
as a type on this page; a test settles it. So an `IQueryable` returned out of an operation fails on its first enumeration.
A lazy sequence built over a materialised list does not fail, and a type check alone does not tell them apart.

**Records in tension.** ADR 0005:47-50 and ADR 0006:88-91 rejected returning `IReadOnlyList` from the product read
repository because the grid would then page in memory. A typed query that takes paging arguments and returns one page
does not page in memory, so that rejection does not reach it. .claude/agents/db-reviewer.md:40 ("No `IQueryable` escaping
the repository into Application or the UI") contradicts `GetAll()` as it stands, and :42 requires one for `DataSourceLoader`.
ADR 0005:116-121 records the boundary as "held by discipline".

**Making "materialised inside the scope" checkable.**

| Means | What it establishes | Limit |
|---|---|---|
| A concrete return type: `IReadOnlyList<T>` items plus a total, as the framework asks | Readers see the contract; no `IQueryable` in the signature | `IReadOnlyList<T>` can be implemented lazily; C# cannot constrain a generic to exclude `IQueryable` |
| Reflection test over `IQueryHandler<,>` closed types and their DTO properties, failing on `IQueryable`, `IAsyncEnumerable` or a bare `IEnumerable` | Shape, for every registered query; the ArchitectureTests pattern (:122-148), derived from the registrations rather than restated | Type shape only; hand registration means it must read the service collection |
| Run-time guard in the invoker on the result's type | Catches a deferred top-level value on the path that runs | Top level only; a cost on every call |
| Behavioural test: run the real operation, let the scope close, then read every row | The real thing, against a real context; a mutation removing `ToListAsync` must turn it red | One test per query |
| Analyzer | UNVERIFIED (as P7) | |

#### U2d. Failures

| Failure | How it arrives | Facts for the invoker's contract |
|---|---|---|
| Business failure | `Result.Failure`, `Error` with `Code` and `Message` | Precedent for text: `TurkishErrorMessages.GetMessage(code, fallback)` called from a component (Login.razor:70). Public, in Web |
| Validation | `ValidationError` with `Failures` of `(PropertyName, ErrorCode)` (ValidationError.cs:3-14) | Only commands pass `ValidationDecorator` (:7). The field-to-text mapping today is private to the REST path (ResultExtensions.cs:145-174), with `GenericValidationFallback` `internal` (:14). A component-side mapping is new. A query has no validation stage at all |
| Authorization denial | Decided at the invoker, before any scope (U2b) | Must be distinguishable from an empty page of rows |
| Cancellation | `OperationCanceledException` or `TaskCanceledException`, when the caller's token fires | Radzen's `LoadDataArgs` carries no token in the members RZ8 lists, so a token has to come from the component (one that it cancels on disposal or on a newer load) |
| Transient database error (E2) | Under the default strategy, wrapped ([M43]); under a retrying strategy, `RetryLimitExceededException` after the budget ([M36]). Under the default retry settings the budget is 56 to 88.6 s of delay (AR-C8) | A filter on `SqlException` alone misses both (R2:337-340). The grid can sit in its loading state for the whole budget, and EF bounds attempts, not time (AR-K2). On candidate (b) a resume is the expected case; on (a) reconfiguration and 10928 |
| Unexpected exception | Anything else | "fatal to the app's circuit"; the user continues by reloading [M4]. `ErrorBoundary` does not cover exceptions outside it (R2:969). So whatever the invoker does not catch reaches the circuit |

Handled failures are silent unless logged. The framework relies on logs, and `LoggerMessage` is the repo's pattern
(R2:1128-1129). The invoker's options for exceptions: catch a named class of transient errors and return an "unavailable"
outcome; catch everything and return a generic outcome after logging (which also hides bugs from the circuit, against
CLAUDE.md's "exceptions are for bugs"); or let them propagate to an `ErrorBoundary` around the page, which leaves
exceptions in event handlers to the rule above.

Order of results: two `LoadData` calls in flight can complete out of order. Under a scope per operation both succeed (U3),
so the component must discard a superseded result. That is the component's or the invoker's job, not EF's.

### U3. DbContext lifetime in the circuit

**Today.** `AddDbContext` for both contexts and `AddScoped` for repositories and `IUnitOfWork`
(Infrastructure DependencyInjection.cs:31-41). "only one scoped DbContext instance is available per user circuit if the
default injection scope is used" [N14]. Blazor's scope "lasts for the duration of the circuit" [N10].

**Learn's guidance.** `DbContext` "isn't thread safe"; each default lifetime is inappropriate: Scoped "poses a similar issue
between components for the same user" [N13]. Recommendations: "Consider using one context per operation"; a flag to prevent
concurrent operations; a factory where threads may overlap; a component-lifetime context for longer change-tracked work
[N13]. EF: "a single unit-of-work"; "Some application types (e.g. ASP.NET Core Blazor) ... do not create a service scope
that aligns with the desired DbContext lifetime" [N14]; parallel use needs separate instances, by "creating scopes (using
`IServiceScopeFactory`) for each thread" or a factory [N14]. An `InvalidOperationException` from EF "can put the context into
an unrecoverable state" [N14].

| Option | How it fits CLAUDE.md:76-77 | How it fits the invoker's scope per operation | Two operations in flight on one circuit |
|---|---|---|---|
| Inject scoped services into components (today's registrations, no scope) | Fits the letter only through handlers; the context is circuit-long | Does not: no operation scope | Same `DbContext`. EF throws "A second operation started on this context before a previous operation completed", or undetected, "undefined behavior, application crashes and data corruption" [N14]. Tracking also accumulates for the circuit, though the read path is `AsNoTracking` (ProductReadRepository.cs:22) |
| A `Loading` flag per component [N13] | Fits | Additive | Prevented inside one component, not across components; the second request is dropped rather than queued |
| `OwningComponentBase` [N10] | The component holds a provider: `ScopedServices` is `IServiceProvider`, the bypass of U2a; `OwningComponentBase<AppDbContext>` is Learn's own sample and a CLAUDE.md defect | Scope per component, not per operation. Two loads in one component still share the context | Same as the first row within a component; separate between components |
| `IDbContextFactory<T>` with `AddDbContextFactory` | A component injecting it is a CLAUDE.md defect; only the Infrastructure side may use it | Repositories take the context by constructor (ProductReadRepository.cs:14) and `UnitOfWork` shares it within a scope, so all of Infrastructure's read and write classes would change. "DbContext instances created in this way are **not** managed by the application's service provider", so disposal becomes the code's [N14] | Independent contexts |
| Scope per operation through `IServiceScopeFactory` | Fits: the component sees the invoker only | Is the framework's design. All registrations stay as they are, and REST and UI share them. "The context is designed for fast, low overhead instantiation" [N13] | Independent scopes and contexts; both succeed. Ordering of results is U2d's |

`AddDbContextFactory` also registers the context as scoped [N18], so the factory could be added without removing today's
registration. No option needs a schema change. All are Web or Infrastructure; none crosses a boundary.

**Precedent.** Provider :55-80: `await using var scope = _scopeFactory.CreateAsyncScope()` at :62, `UserManager` resolved from
it at :63, with the reason at :52-53 ("a `UserManager` held across revalidations would serve a stale entity").
`DemoAccountSeeder.cs:53-54` and `IdentityRoleSeeder.cs:24-25` do the same from the root provider.
`ct.ThrowIfCancellationRequested` before the scope is the provider's cancellation point (:59-60); AR-K1 shows the limit of
observing the token only there.

**What the operation scope must not resolve.** `AuthenticationStateProvider` (Program.cs:55), `NavigationManager` and
`IJSRuntime` (both scoped server-side [N10]), `CookieSignInService` (Program.cs:56), Radzen's `DialogService`,
`NotificationService`, `TooltipService`, `ContextMenuService`, `ThemeService` (RZ2), and any `CircuitHandler`-scoped service.

- A new scope gets new instances, not the circuit's. Learn, on a handler created in a separate DI scope: it "doesn't have
  access to the service from the Blazor circuit" [N12]. For this host, an `AuthenticationStateProvider` from a new scope is a
  fresh `RevalidatingIdentityAuthenticationStateProvider` with no state set. What reading it returns or throws is UNVERIFIED
  (one test). That is why the framework places authorization before the scope.
- Learn's `CircuitServicesAccessor` [N10] reaches circuit services from another scope through an `AsyncLocal` and a
  `CircuitHandler`. It is the documented way across, and the framework's rule excludes it.
- By construction Application and Infrastructure cannot depend on these types: their `.csproj` files list no components
  package, and ArchitectureTests.cs:20-34 pins their project references. So the rule's only exposure is a Web-registered
  service resolved in the operation scope.
- Learn also warns that disposable transient services injected into components are held "for the lifetime of the circuit"
  [N10], so the invoker's own dependencies must not be disposable transients.

### U4. The grid's query contract

**Layers.** Radzen types stay in Web (Envanex.Web.csproj:21 is the only reference). A typed query, its handler, its result
and any field enum are Application. Its implementation is Infrastructure, on `IProductReadRepository` or beside it. The
mapping from `LoadDataArgs` is Web. Nothing crosses the dependency rule. No list use case exists today: there is no
`Products/Queries` type for a list (the folder holds `GetProductByIdQuery*`), and `IQueryHandler` has two registrations.

**Typed path from `LoadDataArgs` (RZ8).**

| Need | Typed member | Notes |
|---|---|---|
| Page | `Skip`, `Top` (`int?`) | Null handling is the mapper's. Radzen's page-size options: UNVERIFIED |
| Sort | `Sorts`: `SortDescriptor.Property`, `SortOrder` | Replaces `OrderBy`. Whether `SortOrder` is nullable, and multi-column sort order: UNVERIFIED |
| Filter | `Filters`: `FilterDescriptor.Property`, `FilterProperty`, `FilterValue` (`object`), `FilterOperator`, `SecondFilterValue`, `SecondFilterOperator`, `LogicalFilterOperator`, `CollectionFilterMode`, `Type` | Replaces `Filter`. `FilterValue` is `object`: the mapper converts per field (text, decimal, bool). Which of `Property` and `FilterProperty` the grid fills, and the enum's values: UNVERIFIED (a test logging `args` for each column and operator) |
| Not to use | `OrderBy`, `Filter` (strings) | The framework's rule. RZ8: `Filter` is "built on first read", so reading it has a cost as well |

Groups are not among the members RZ8 lists; whether `LoadData` carries any is UNVERIFIED.

**Allowlist.** The field names available are `ProductListDto`'s (ProductListDto.cs:11-18). The REST allowlist is
`Code`, `Name`, `UnitOfMeasureName`, `ListPriceAmount`, `IsActive` (ProductsController.cs:34-35); tests derive from it
(ProductsDatasourceTests.cs:219-228). An enum in Application plus a map from the column's `Property` string in Web is the
framework's example. Facts for it:

- `Property` values are the C# names the page gives its columns (PascalCase by convention), so roadmap:188's mismatch does
  not arise here (U5).
- ADR 0006:134-137 records that nothing checks an allowlist against its DTO. A test can enumerate the enum against the DTO.
- `ListPriceCurrency` and `ReorderPoint`: the REST exclusion comes from `DataSourceLoader` composing over the projection
  (ADR 0006:97-109). A typed query composes its own expression, and can order before the projection, on the entity's
  property rather than on `.Value` or `.Currency.Code`. Whether EF translates that for `Quantity` and `Currency` is
  UNVERIFIED; the precedent for proving it is `ToQueryString()` (ProductsDatasourceTests.cs:188-211).

**Order and tiebreaker.** `Code` is the default sort and the tiebreaker, appended unless already present, ascending
(DataSourceGuard.cs:135, :149-167; ProductsController.cs:48). It makes the order total because `IX_Products_Code` is unique
(ProductConfiguration.cs:16; ADR 0006:153-162). Test precedent: `Datasource_SortingByNonUniqueField_ShouldReturnStablePagesAcrossOffsets`
(ProductsDatasourceTests.cs:398-438). The same rule has to exist on the typed path; it does not come for free, since it
lives in the guard.

**Page-size bounds.** REST: default 20, maximum 100, skip maximum 10,000, negative refused, and `Take == 0` means default
(ProductsController.cs:45-50; DataSourceGuard.cs:23, :48-70, :121-124). The REST rule is refuse, not clamp (ADR 0006:47-53,
:84-86). On the UI path the values come from the grid, not a hostile query string, although in Blazor Server the browser
sends the events. Options: the same constants shared; a clamp in the mapper (against ADR 0006's reasoning, which concerns a
client told its request was honoured); or a refusal surfaced as a failure. Which values a `RadzenDataGrid` can produce is
UNVERIFIED.

**Total count and its cost.** A separate statement over the same predicate, in the same operation, sequentially on the one
context (U3). The projection is an inner join on a required FK (ProductReadRepository.cs:23-27); whether EF drops the join
for a count is UNVERIFIED (`ToQueryString`). Every grid interaction is then two statements. Options: count on every load;
count only when the filter changes (the component holds the last total, with a stale-total risk in a read-mostly demo); or
let the page size decide. Cost depends on seed volume and on the candidate: 5 DTUs on Basic (C-3.1), vCore-seconds on the
free offer (T1:193). C-3.6's measurement covers it.

**A filter the allowlist does not support.** Three shapes:

| Case | Options |
|---|---|
| A column that should not filter or sort | Turn the feature off on that column: the parameter names are outside the advisor items, UNVERIFIED |
| A field with no map entry reaches the mapper | Refuse with a failure and keep the previous rows; precedent ADR 0006:47-53. Silently dropping a filter shows wrong data as if filtered |
| A supported field with an unsupported operator | Same refusal; or restrict the column's operators (UNVERIFIED parameter). The tested set of operators per field type is what the framework's "defined explicitly" asks |

A null `Property` must be a refusal, not a throw (compare U5's sort entry).

**Turkish text, collation and culture (grep of src, tests, docs: no `UseCollation`, `Collation`, `UseRequestLocalization`,
`AddLocalization`, `InvariantGlobalization`, `DefaultThreadCurrentCulture`, `CurrentCulture`. `CultureInfo` appears once,
InvariantCulture for a header value, Program.cs:84. `COLLATE DATABASE_DEFAULT` appears in one schema test,
RefreshTokenSchemaTests.cs:161-165).**

- Filtering and sorting run in SQL, so the database collation decides them, not .NET's culture. C# `==` becomes SQL
  equality; `string.Equals` with a `StringComparison` is not translated and throws [N16].
- Collation in force: per environment.

| Where | Collation | Source |
|---|---|---|
| Local (docker-compose.yml:5-9) and tests (SqlServerFixture.cs:42) | No `MSSQL_COLLATION` or `MSSQL_LCID` is set, so the image's default; `MSSQL_COLLATION` "overrides the default mapping of language ID (LCID) to collation" [N23]. "If no collation is specified, the database is assigned the server collation" [N22]. Exact value UNVERIFIED (`SELECT SERVERPROPERTY('collation')`) | Repository; [N22], [N23] |
| Azure SQL, both candidates | "By default, `SQL_Latin1_General_CP1_CI_AS`. Set on database creation. Can't be updated after deployment. Collations on individual columns are supported." [N19]. `ALTER DATABASE COLLATE` "is not supported on Azure SQL Database" [N20] | [N19], [N20] |

- Learn: "`i` and `I` represent different letters in Turkish", and a collation also defines order [N16]. Turkish casing: "İ"
  is the capital of "i", and "ı" capitalises to "I" [N27]. How `SQL_Latin1_General_CP1_CI_AS` treats `ı`, `İ`, `ş`, `ğ` in
  comparison and order is not on the pages read: UNVERIFIED (a test with seeded names in the container, and the same on the
  restricted deploy). The practical cases to pin: searching `ı` against `I`, `i` against `İ`, and the position of `Ç`, `Ğ`,
  `İ`, `Ö`, `Ş`, `Ü` in a sorted page.

**Options for collation.**

| Option | Facts |
|---|---|
| Keep the default | No change; Turkish order and matching as UNVERIFIED above |
| Database-level Turkish collation | Must be set when the database is created; not changeable after [N19]. Whether `modelBuilder.UseCollation` can apply it on an existing Azure database: it would need the `ALTER` that N20 refuses; how EF emits it is UNVERIFIED. The local and test databases would need it too, or they stop matching production. It also applies to `auth.*` text columns, so identity lookups change with it; effect UNVERIFIED |
| Column-level `UseCollation` on `Name` columns [N16] | A migration on `dbo.Products`, `dbo.UnitOfMeasures`, with a db-reviewer pass. Collations on individual columns are supported on Azure SQL [N19]. Indexes "implicitly inherit the collation of their column" [N16]. Touching `Code` changes what the unique indexes consider equal |
| `EF.Functions.Collate` in the query | "will generally prevent that query from using an index" [N16]; EF type in Infrastructure only |

**Interaction with `Code` normalisation.** `Product.Create` stores `code.Trim().ToUpperInvariant()` (Product.cs:83), likewise
`UnitOfMeasure.Create` (UnitOfMeasure.cs:57). Non-Turkish casing gives `I` for `i`, where Turkish gives `İ` (N28's sample,
en-US against tr-TR). The invariant result for `ş` and `ı` is not on the pages read: UNVERIFIED (one test). So a code typed as
`şişe` is stored with `I`. Under a case-insensitive Latin collation a filter on `i` still finds it. Under a Turkish
case-insensitive collation, `i` and `I` are different letters [N16], so the same filter would miss it. By reading; test before
any `Code` collation change. Learn recommends `ToUpperInvariant` for normalising identifiers [N27], so the code is not wrong
for a key; the issue is only searching it as Turkish text.

**Formatting with no culture set.** Blazor formats numbers and dates by the current culture [N24]. What that is on each host
is not on the pages read: UNVERIFIED (settled by logging `CultureInfo.CurrentCulture.Name` on the restricted deploy; Linux and
Windows may differ). So `ListPriceAmount` (decimal(18,4)) and `ReorderPoint` (decimal(18,6)) render with whatever separators the
host gives. The Turkish messages hard-code Turkish grouping (TurkishErrorMessages.cs:32-33, :53). `ListPriceCurrency` is a code
from three values (Currency.cs:7), so a culture's currency format alone cannot serve a mixed list; in ICU "a currency is a
property of a country or region, not a language" [N38]. Options:

| Option | Facts |
|---|---|
| `AddLocalization` plus `app.UseRequestLocalization("tr-TR")`, "immediately before `MapRazorComponents`" [N24] | Learn's static server-side culture. Applies to Interactive Server components [N24]. A pipeline change at Program.cs:189-195. Static SSR pages get it through the same middleware (by reading). Whether it reaches an error re-execution is UNVERIFIED |
| Explicit `CultureInfo` at each format call | No pipeline change; every call site must remember |
| `CultureInfo.DefaultThreadCurrentCulture` | Learn shows it for the client-side case [N24]; for a server it would be process-wide. Fit on the server: UNVERIFIED |

Host dependency for `tr-TR`: on Linux .NET loads ICU and "the process terminates" if it is missing, unless invariant mode is on
[N25]. In invariant mode creating a non-invariant culture throws `CultureNotFoundException` [N26], and that mode is "enabled by
default on some Docker containers, for example, Alpine" [N26]. The repository does not set `InvariantGlobalization`. Whether
App Service's Linux stack (candidate a, or candidate b on Linux) has ICU or sets invariant mode is UNVERIFIED (one boot with a
`tr-TR` culture on the restricted deploy). A container deploy (T1 H4) depends on the base image chosen. Windows always has
NLS as a fallback [N25]. Radzen's culture parameters: UNVERIFIED. Filter values typed into a numeric column follow the same
culture on the way in (by reading; UNVERIFIED for Radzen).

**What the typed query must return.** A materialised page: rows as a concrete list of `ProductListDto` (or a new row DTO) and
the total count as an `int`, with no `IQueryable`, no lazy sequence, no entity and no context reference (U2c). `ProductListDto`
is flat and holds only strings, a `Guid`, decimals and a bool, so it carries nothing deferred. A result type named `*ListDto.cs`
falls under the positional-record test (ArchitectureTests.cs:122-148), whose reason does not apply to a type no `DataSourceLoader`
touches; the name decides whether it applies.

### U5. Datasource gaps

For each gap: does the UI path of U4 inherit it, does the REST fix alone close it, and what proves it. "Typed path" = U4's typed
query. If the UI instead went through `DataSourceLoader`, it would inherit all of them.

| Gap (docs/roadmap.md) | Inherited by the typed path? | Does the REST fix alone close it? | Test that proves it |
|---|---|---|---|
| :185 Unit-of-measure list unbounded, unordered (`GetAllAsync` has no `OrderBy` or limit, UnitOfMeasureReadRepository.cs:18-30) | Only if the UI uses that list, for example as a filter's choices. Same repository method | Yes for both, if fixed in the repository: there is one method | Order asserted across a seeded set. "Unbounded" needs a stated bound and a test at bound + 1 |
| :186 No index for sorts, nor composite `ORDER BY <field>, Code` | **Yes**: same tables and same order | An index closes it for both, because it is a database fix. Not REST-specific. `UnitOfMeasureName` lives on another table, so no single index covers `UnitOfMeasures.Name` then `Products.Code` (ProductReadRepository.cs:23-27) | An index test against the schema (the precedent at IdentitySchemaTests and RefreshTokenSchemaTests), plus an actual plan at seed volume. `ToQueryString` shows SQL, not a plan. ADR 0006:159-162 records this as unmeasured |
| :187 No sort or filter on `ListPriceCurrency`, `ReorderPoint` | Not if the typed query orders on the entity before the projection and EF translates it (UNVERIFIED, U4). If it reuses the projection, yes | No. A REST fix by remapping to complex types (ADR 0006:104-107) changes the model, likely a migration, and every `Quantity` and `Currency`, and closes both. A typed-only fix closes the UI and leaves REST's 400 | Per field: a sort and a filter with `ToQueryString` asserting `ORDER BY` and `WHERE` in SQL. REST keeps `Datasource_SortOnValueConvertedField_ShouldReturn400NotServerError` until changed (ProductsDatasourceTests.cs:333-352) |
| :188 Allowlist PascalCase, JSON camelCase; a real grid sending `code` gets 400 | **No**: the column's `Property` is the C# name, not JSON; the enum map decides | Closes REST only; it is REST's protocol alone. `ProductsDatasourceTests` send PascalCase selectors and read camelCase JSON (:115, :443, :453), which is why it stayed green. Whether `DataSourceLoader` needs the PascalCase name, so the fix must translate rather than widen the allowlist: UNVERIFIED | `sort=[{"selector":"code"}]` and the same for filter and group answer 200 and order correctly; and a `totalSummary` selector if that surface stays |
| :189 Sort entry with no selector | **Shape only**: a null `Property` reaching the mapper. Not the same code | Closes REST only. :76 passes a null `Selector` to `FrozenSet.Contains`; the roadmap says it can throw, the exact behaviour is UNVERIFIED. The same shape exists for `group` at :88, not in the roadmap row | `sort=[{"desc":true}]` and `group=[{"desc":true}]` answer 400. On the UI path a unit test of the mapper with a null `Property` |
| :190 Grouped paging stability untested | **No**: the typed query has no grouping | REST only | The group theory (ProductsDatasourceTests.cs:316-331) combined with `skip` and `take` across two pages |
| :191 `DataSourceGuard` has no unit tests; constructor invariant unprotected (:29-34) | **No**: the guard is not on the typed path | REST only. If the guard is shared with the UI (below), it covers both | Direct unit tests of the guard. No test names it today (grep). A Web-referencing test project is needed: IntegrationTests qualifies; Application.Tests does not |
| Framework: `Select` and `TotalSummary` unchecked (:48-116 read in full: neither is named) | **No**: the typed query has neither, so its surface is the type itself | No REST test exists (grep of tests for `select=`, `totalSummary`: no hits). The guard can reject them, or allowlist their selectors | `select` and `totalSummary` requests, each with an allowlisted and a non-allowlisted field. Facts to settle first, all UNVERIFIED (library): whether `select=["ReorderPoint"]` or a `totalSummary` selector on `ReorderPoint` reaches EF's untranslatable member access, which by ADR 0006:97-109 would be a 500 outside the allowlist; whether `totalSummary` runs over the unpaged set |

**Also seen in the guard, by reading (not in the roadmap).** `FindDisallowedFilterField` returns at :200-208 after checking the
first element of a list that starts with a field name, without walking the rest. And `filter=["Code"]` (one element) passes the
walk with nothing checked (:185, :214-225). What the library does with either form is UNVERIFIED; a test with a trailing nested
condition settles it.

A way to make the REST surface explicit: a reflection test over `DataSourceLoadOptionsBase`'s public members that fails when one
is neither applied nor refused by the guard. Which members exist is library detail, not read here.

**Facts for "does the DevExtreme guard also apply on the UI path?"**

- Types: `DataSourceGuard.ValidateAndApply` takes a `DataSourceLoadOptionsBase` (:44). `DevExtreme.AspNet.Data` is referenced by
  Web only (Envanex.Web.csproj:14). The guard sits in Web, so a UI use would stay in Web and would not bring the protocol into
  Application.
- Input: `LoadDataArgs` is not that type. To use the guard the UI builds a `DataSourceLoadOptionsBase` from typed members, and
  `DataSourceLoader` then runs over `GetAll()`. That is a second pipeline beside the typed query, or instead of it.
- Materialisation: `DataSourceLoader.LoadAsync` returns a result the REST path serialises inside the request (ProductsController.cs:160).
  Whether its `data` is materialised when returned is UNVERIFIED (library), and U2c needs that answer before a scope closes.
- Inheritance: that route inherits every row above; the typed route only the rows marked yes.
- What the guard gives that a typed query must otherwise provide: bounds, refusal semantics and the tiebreaker. These can be
  shared as constants or a policy, without sharing the guard: `defaultTake`, `maxTake`, `maxSkip`, `defaultSortSelector` are
  constructor arguments (:17-23).
- Drift: two allowlists can diverge. `ProductsController.AllowedDataSourceFields` is public and test-derived; a test can assert
  the enum and the frozen set agree on the shared fields.
- ADR 0006:129-137 expects the pattern to repeat for a stock grid (it names PR 8; the stock screens are PR 10, docs/roadmap.md:86).

### U6. Seed data

**Constraints from the code.** `Product.Create` returns `Result<Product>`, builds its id with `Guid.CreateVersion7()`, trims,
upper-cases `Code` and enforces bounds (Product.cs:39-88); all setters are private, and `IsActive` starts true, with `Deactivate()`
to vary it (:109-112). Currencies are TRY, USD, EUR (Currency.cs:7). `UnitOfMeasure` has a nullable `BaseUnitId` with a restricted
self-FK (UnitOfMeasureConfiguration.cs:21-25), so base units go first; `Products.UnitOfMeasureId` is restricted too (ProductConfiguration.cs:20-24).
Learn adds a method not in the question's list: `UseSeeding`/`UseAsyncSeeding`, "the recommended way" [N15]; it is compared below.

| | EF `HasData` in a migration | Boot-time seeder (role and demo pattern) | `UseSeeding` / `UseAsyncSeeding` | SQL script in `db/` | Separate tool or one-shot initialiser |
|---|---|---|---|---|---|
| Goes through `Product.Create`? | No. Fixed primary keys are required [N15], so `CreateVersion7` cannot be used; data is written as literal values. CLAUDE.md "Aggregates own their invariants" is met only by hand | Yes | Yes: the delegate has a `DbContext` and Infrastructure references Domain | No: literal values | Yes |
| Idempotency | By design: migrations compute inserts, updates and deletes [N15]. "any changes to the data performed outside of migrations might be lost or cause an error" [N15] | Written by hand, check-then-insert | Written by hand; Learn's sample checks first [N15] | Written by hand | Written by hand |
| Two-process race (D3) | None: a migration runs once under EF's lock (T1:443-445) | Needs the role seeder's precedent: a filter on 2601/2627 and a two-thread test (IdentityRoleSeeder.cs:45-58, :86-87; IdentityRoleSeederTests.cs:57-88). `Code` unique indexes supply the collision. Also has D3's "seeder against a serving process", harmless for read-only rows | "protected by the migration locking mechanism" [N15] | None if run once by the deploy; a parallel run needs the script's own guards | None if run once |
| Runs when | When the migration is applied | Every boot, between `Build` and `Run` (Program.cs:215-217), so also on every F1 idle unload (a read at least) | "after migrations are applied (for example, `Migrate`/`MigrateAsync`, `dotnet ef database update`, and migration bundles)", and even with no changes [N15]. Tools and bundles use the synchronous delegate, so `UseSeeding` must exist. "SQL script executed by an external SQL tool": none [N15] | Deploy step | On demand |
| Development | With `database update` | If its gate is on | With `database update`, if the option is set on the context the tool builds (`EnvanexDbContextFactory`) | Manually | On demand |
| Integration fixture | **Yes, always**: `MigrateAsync` (SqlServerFixture.cs:220) applies it to every test database. `ResetAsync` then deletes those rows (:179-189) for classes that call it; classes that do not, see them. Default test codes such as `ADET` (ProductsDatasourceTests.cs:39) can collide with seeded codes | No: test hosts pin config off (ADR 0008:138-140), as `Demo:Enabled` is at EnvanexWebApplicationFactory.cs:76 | Not by itself: the fixture builds options with no seeding (:54-61), so `MigrateAsync` there runs none unless added | No | No |
| Restricted deploy and production | Yes, with no way to withhold it: a migration runs everywhere (docs/roadmap.md:119-121) | By a setting, per environment, like `Demo:Enabled` (ADR 0008:121-122) | Follows the deploy mechanism: bundle yes, idempotent script no (T1:443-444; H6 is open) | By the deploy step | By the operator |
| Migration chain and db-reviewer | Data in the snapshot: "seeding data gets captured in migration snapshots, and large data can quickly lead to huge files and degraded performance" [N15]. Each data change is a new migration, with LF normalisation (CLAUDE.md:31-33). Complex `ListPrice` in `HasData`: Learn shows owned types only, UNVERIFIED. Reviewed as a migration | No migration; reviewed as code. A new index migration still follows U5 | No migration | `db/` does not exist at HEAD (no files under it, though CLAUDE.md:47-48 lists it); CLAUDE.md puts raw T-SQL there, "called through a repository method" | No migration; a new entry point. CLAUDE.md:38-48 lists no tools project; `Envanex.Worker` is an empty shell whose scope is cut |
| Boot and candidates | Not on the boot path | On it. First-boot volume must fit the start limit, 120 s Windows, 230 s Linux default (R2:702), on a database that may be resuming (candidate b). Later boots add one read on `dbo`; on (b) boot already opens a connection (R2:643-644) | Not on the boot path | Not on the boot path | Not on the boot path |
| Learn's position | "only appropriate for specific types of data"; advised against for "Data that is large" and "Temporary data for testing" [N15] | "The seeding code should not be part of the normal app execution as this can cause concurrency issues when multiple instances are running and would also require the app having permission to modify the database schema" [N15]. The second reason does not apply to data-only writes; the first is D3's. ADR 0008:126-130 made this choice for identity data, and ADR 0008:156 rejected a hosted service as unnecessary | "the recommended way" | "Use a SQL script when review or DBA execution is required" [N15] | Listed: "Deploying the initialization app with the main app, invoking the initialization routine" [N15] |

**Ruled out or constrained.** `HasData` for a large catalogue runs against Learn's "Data that is large" advice but is not forbidden.
A boot seeder through a hosted service reopens ADR 0008:156 (R2:707). No method is ruled out by a recorded decision.

**Volume.** What the numbers in the repository imply, not a recommendation:

- Paging: default 20, maximum 100 (ProductsController.cs:45-50). Several pages at 20 needs a few hundred rows at most.
- Reaching the `maxSkip` refusal (10,000) in a real walk needs over 10,100 rows.
- Sorting and the missing indexes: a plan only differs once a scan is measurably worse than a seek. That threshold is UNVERIFIED and
  ADR 0006:159-162 says today's data is too small to tell. It is measured with the plan, not assumed.
- The lookup gap (docs/roadmap.md:185) shows with dozens of units.
- "Realistic" and "enough to measure" can differ: a plausible Turkish catalogue is small, a measurement set is not, and the second
  need not reach production.

**Size against each candidate.** Upper bound per product row, by column definition (InitialSchema.cs:54-65): `nvarchar` at two bytes a
character gives 100 + 400 bytes, plus ids, decimals, rowversion: roughly 600 bytes. Arithmetic only; storage sizes not read, settled by
`sp_spaceused` on a seeded database. 10,000 rows is about 6 MB before indexes, 100,000 about 60 MB.

| | (a) Azure SQL Basic | (b) Free offer |
|---|---|---|
| Size limit | 2 GB maximum (C-3.1): not a limit at these volumes | 32 GB (T1:193): not a limit |
| Write cost | 5 DTUs, HDD-based (C-3.1): bulk time UNVERIFIED | Monthly vCore-seconds (T1:193); a seed run is a short spend, measured by "Free amount consumed" (T1:656) |
| Read cost | Sorts over more rows spend DTUs (C-3.6) | Longer queries spend vCore-seconds; pause behaviour unchanged |
| App side | Not relevant | F1's 1 GB file storage not relevant, unless a large snapshot grows the published assembly |

**Turkish characters.** Columns are `nvarchar` (InitialSchema.cs:19-20, :57-58). Through C# and EF the values travel as strings. In a
hand-written SQL script, literal handling is the script's concern: UNVERIFIED here, settled by the round-trip test below. Source files
are LF (CLAUDE.md, Constraints). The repo mixes `\u` escapes and literal letters (TurkishErrorMessages.cs:10, :16). Tests read rendered
pages through `HtmlDecode` because the renderer writes Turkish letters as character references (LoginPageTests.cs:145-155). A seed test
should check a round trip of `ç ğ ı İ ö ş ü` through the grid, and `Code` values should expect the `ToUpperInvariant` result (U4).

**Test obligations whichever method:** second run changes nothing; a seeded `Product` passes the aggregate's bounds; the race, if the
method has one; the environment gate, if the method has one.

### U7. Accessibility, language and the shell

The target is WCAG 2.2 AA (docs/roadmap.md:73-77). The checks below name a means; axe is advisor PW1. "Fix" states what would
close the fact, not a design.

| Fact | Where | What would fix it | How a test checks it |
|---|---|---|---|
| `lang="en"` with a Turkish UI | App.razor:2. `ForbiddenHtml` says `lang="tr"` (EnvanexAuthenticationEvents.cs:33), so the two disagree | Learn: set "the `lang` attribute of the `<html>` tag" statically; localization does not cover it [N24] | Integration test on rendered HTML; axe rules for the attribute (rule names UNVERIFIED) |
| English Error page, with Development instructions shown in production | Error.razor:6-27 (`<PageTitle>Error`, :8-9, :18-27). `ASPNETCORE_ENVIRONMENT` advice is visible to any visitor on a real error | Turkish content without the Development block; keep or drop the request id (:11-16) | Forced-failure test (none exists, R2:879-881) asserting Turkish text and no "Development" |
| `h3` on NotFound, against `FocusOnNavigate`'s `h1`; no `PageTitle`; English text | NotFound.razor:8-9; Routes.razor:22. `FocusOnNavigate` "sets the UI focus to an element based on a CSS selector" [N2, N37]; with no `h1` the selector matches nothing. AnonymousExemptionTests.cs:31 pins the English sentence as a marker, so that test changes with the text | An `h1` and Turkish text | Heading-order check; the marker constant updated |
| `FocusOnNavigate` applies "from one page to another" [N2] | Routes.razor:22; under static SSR a full load has no such step. By reading, it acts on interactive navigation (for enhanced navigation UNVERIFIED) | Depends on U1 | Playwright: focus after internal navigation |
| `h1:focus { outline: none; }` | app.css:23-25 | Template rule. Whether acceptable for a non-control heading: design phase | Keyboard walk |
| English in the shell | MainLayout.razor:10 ("About", links to Learn), :20-21 ("An unhandled error has occurred.", "Reload"); NavMenu.razor:9 (`title="Navigation menu"`), :15 ("Home"); app.css:45-47 (`.blazor-error-boundary::after` "An error has occurred.") | Turkish text. The `About` link goes with the shell (docs/roadmap.md:210). The CSS `content` is a string in a stylesheet | Text scan of rendered pages; a list of forbidden English strings |
| English in the reconnect dialog | ReconnectModal.razor:10, :13, :16, :19, :22, :25, :28 | Turkish text. Element ids and classes are read by the script and CSS (ReconnectModal.razor.js:2, :5, :8; ReconnectModal.razor.css); the text is free | Playwright with the connection cut: see U9 |
| Dismiss control is a `span`, not a button | MainLayout.razor:22 | A real control | Keyboard walk; axe |
| Inline `onclick` | NavMenu.razor:11; needs `'unsafe-hashes'` or removal (R2:1056) | The shell replacement removes it, or a script file | Under enforced CSP: the menu closes on tap at a narrow width |
| Checkbox toggler with no label beyond `title`, English | NavMenu.razor:9 | Depends on the new shell; RadzenSidebar is one route (U11) | axe; keyboard |
| No skip link; landmarks exist | `main` MainLayout.razor:8, `nav` NavMenu.razor:12 | A skip link in the shell | Tab from page top |
| Template Bootstrap | App.razor:9; docs/roadmap.md:210 | U10, U11. Login and SignOut depend on `.form-control`, `.btn`, `.alert`, `.mb-3` (Login.razor:26-38; SignOut.razor:21); the shell on `.navbar`, `.nav`, `.px-*` (NavMenu.razor:3-4, :12-13) | Visual check; failing class list by grep |
| Radzen's built-in strings are English, no `tr` satellite (RZ9) | Against CLAUDE.md:84-86 | RZ9's order gives two routes: a custom `ILocalizer` from DI, or a `Radzen.Blazor.RadzenStrings` resource in the entry assembly (Envanex.Web). Which keys the grid uses: UNVERIFIED (settled from `RadzenStrings.resx`) | A test that a `tr` resource covers every key used; a Playwright scan of pager and filter text for English words |
| `-wcag` theme variant (RZ3) | Radzen's `Wcag` parameter links a second stylesheet | One extra request; what it changes is UNVERIFIED, read `{theme}-wcag.css` | Contrast rules in axe with and without it |
| Culture for formatting | U4 | U4 | A rendered price in Turkish format at a page's first full load and after an interactive sort |
| No `prefers-reduced-motion` | ReconnectModal.razor.css:33, :37, :118 animate; grep of Components and app.css: none | A media query | PW4 `ReducedMotion` context |
| Validation and error association on the form | Login.razor:26 `role="alert"`; no `aria-describedby`, no `aria-invalid` | Depends on U8 | axe; a screen-reader check by hand |
| A full-page POST loses focus position | The error renders on a new document (Login.razor:24-27) | Focus to the alert or the summary; a static page has no `FocusOnNavigate` step | Playwright: `document.activeElement` after a failed sign-in (API UNVERIFIED) |
| Page titles | Present on Login, SignOut, Home, Error (English); absent on NotFound | `PageTitle` on each | Title assert per route |

**WCAG success criteria that must be checked: UNVERIFIED, outside the sources** (settled by reading WCAG 2.2): 1.3.1 Info and
Relationships; 1.4.3 Contrast (Minimum); 1.4.4 Resize Text; 1.4.10 Reflow; 1.4.11 Non-text Contrast; 1.4.12 Text Spacing; 2.1.1
Keyboard; 2.1.2 No Keyboard Trap; 2.4.1 Bypass Blocks; 2.4.2 Page Titled; 2.4.3 Focus Order; 2.4.6 Headings and Labels; 2.4.7
Focus Visible; 2.4.11 Focus Not Obscured (Minimum); 2.5.8 Target Size (Minimum); 3.1.1 Language of Page; 3.2.2 On Input; 3.3.1
Error Identification; 3.3.2 Labels or Instructions; 3.3.3 Error Suggestion; 3.3.8 Accessible Authentication (Minimum); 4.1.2
Name, Role, Value; 4.1.3 Status Messages. Numbers and wording are from memory and must be confirmed. How far `RadzenDataGrid`
meets them is UNVERIFIED. What axe can and cannot detect is UNVERIFIED; PW1 only says it runs rules limited by tag.

### U8. The login card with every state

**The card today.** There is no card: a full-width form inside the shell (Login.razor:22-39; docs/roadmap.md:210), with `MainLayout`
as the router's default layout (Routes.razor:13), so `/login` shows the sidebar. ADR 0007:92-101 fixes one answer for three credential
failures; ReturnUrl stays out.

| State | How it arises today | What the user sees today | What a Playwright check would observe |
|---|---|---|---|
| First load | `GET /login`, anonymous; a redirect from a closed page adds `?ReturnUrl=` (AnonymousExemptionTests.cs:119) | Title "Giriş", `h1`, two fields, a button (Login.razor:20-38). Spends no login permit (Program.cs:129-132), one global permit (Program.cs:103-108) | 200, `#login-email`, `#login-password`, submit button, `<title>`, hidden `__RequestVerificationToken`, no `#login-error` |
| Format-only field validation | **No server validation.** `OnSubmit` is the handler (Login.razor:29), which "takes control of validation" [N30]; there is no `DataAnnotationsValidator` and `LoginInput` has no attributes (:80-85). `LoginCommandValidator` is on the REST path only: the form calls `IIdentityService` directly (CookieSignInService.cs:58). `type="email"` (:32) may trigger the browser's own check; browser behaviour and whether the form is `novalidate`: UNVERIFIED | A malformed email: perhaps the browser's own message (UNVERIFIED). Empty fields: bind as null, become `""`, and answer the credential error (:59-64), spending a permit | A blocked submit shows no POST in the network log; or, with a server validator, a field message. In .NET 10 "A static SSR form is validated on the server when posted and doesn't provide live field validation" [N30]; the client-side feature is .NET 11 [N31] |
| Invalid credentials (wrong password, unknown user, locked out) | `Result` failure (Login.razor:66-75); one `AuthErrors.InvalidCredentials` (ADR 0007:92-95) | 200, `#login-error` with the one Turkish sentence (TurkishErrorMessages.cs:16); password cleared (:73), email kept | 200 on the POST; `#login-error` text equals the sentence for all three; password value empty; no auth cookie. Test precedent LoginPageTests.cs:85-142 |
| Rate-limited | Sixth POST in 300 s for the partition (Program.cs:134-138), or the global limiter on any request (:103-108). `UseRateLimiter` (:169) answers before the page runs, so Login.razor never renders | The raw problem+json document (R2:837-839), with `Retry-After` (Program.cs:81-85). Test checks only status (LoginRateLimiterTests.cs:121-136) | 429, `Retry-After`, and whatever body L3's choice gives; at present a JSON document in place of the page. Needs a host with limits on (`RateLimiting:Login:Enabled`), because the shared host turns them off (EnvanexWebApplicationFactory.cs:49-54) |
| Antiforgery failure | Missing or stale token, a lost or changed key ring (S5), a form left open across that | 400, a one-line English text body, not re-executed (debug note :100-116, :127-128; LoginPageTests.cs:104-115). An undecryptable token gives the same shape: UNVERIFIED (R2:516-520). Whether a token rendered anonymously fails after sign-in in another tab: UNVERIFIED | 400 with that text; no auth cookie. To reach the state: delete the antiforgery cookie between GET and POST, or tamper with the field |
| Server error or paused database | `SignInAsync` throws at Login.razor:60 (E1, E2). `UseExceptionHandler` re-executes `/Error` with the POST method; whether a component endpoint renders there is UNVERIFIED (R2:967). Development has no handler (Program.cs:150-155). A login permit is spent. On candidate (b) the first sign-in after a pause: 40613, resume about a minute (T1:197-198). On (a) reconfiguration, under 60 s mostly (C-3.4). With E2's retry the user waits up to the budget | The English error page (Error.razor), or a bare 500 if the re-execution also fails (R2:242-244). A signed-in browser can meet S1's bare-500 path first | Status 500; page text; language. Reached with a throwing fake in the test host (a swapped service, R2:880-881). The real paused case only on the restricted deploy, candidate (b) |
| Already signed in | Nothing checks it: `[AllowAnonymous]` (:6), no redirect, no test (read of the Blazor test classes) | The same form, with the shell showing the email and sign-out (NavMenu.razor:18-26). Posting signs in again | 200 and the form. Under a redirect option: 302 to `/`. A role-less user sent to `/` gets the 403 page (CookieAuthPipelineTests.cs:28-52): a state to name |
| Signed out | `POST /sign-out` clears the cookie and answers 302 to `/login` (SignOut.razor:37-39; SignOutPageTests.cs:30-60) | The same first-load page; nothing says it worked. Options for a message need a marker that survives the redirect: a query value, or a short-lived cookie, each with its own test | Auth cookie gone, URL `/login`, and whatever marker is chosen |
| Session ended elsewhere | Cookie rejected by S1's validator, or expired: 302 with `?ReturnUrl=`. Inside a circuit: S2's flip, then the sign-in link (Routes.razor:18) | First-load page, no reason given | URL and absence of auth cookie. Decision 4's bound applies to timing |
| Signed in, no role | `POST` succeeds, 302 to `/`, 403 with the literal HTML (EnvanexAuthenticationEvents.cs:31-39; docs/roadmap.md:201) | Turkish page with a sign-out link, outside the design until the access-denied page exists | 403 and that page; the framework's authorization test covers the replacement page |
| Demo, `Demo:Enabled` on | Account seeded at boot (DemoAccountSeeder.cs:61-120). Nothing on the page mentions it. "Its password is public" (docs/roadmap.md:204), but nothing publishes it | Nothing | Whatever the card offers: printed credentials, or a separate form (`FormName`) that posts them server-side so the password need not appear in the markup. The second spends a login permit like any POST. Host override `Demo:Enabled=true` through `settingOverrides` (EnvanexWebApplicationFactory.cs:27-37, :79-82) |
| Demo, `Demo:Enabled` off | Default (appsettings.json:24); test hosts pin it (:76) | Nothing | Absence of the offer. A page reading the setting needs `DemoAccountOptions`, which is public in Infrastructure (DemoAccountOptions.cs:11); `Demo:Password` must not reach markup unless that is chosen. An existing account's behaviour is D1 |
| In flight | A static POST shows only the browser's own loading; a double click sends two POSTs, two permits (by reading) | Nothing | Network log count on double click. Disabling the button needs script, so CSP applies |
| No JavaScript, or `blazor.web.js` refused | Static form works by plain POST: `EditForm` has no `Enhance` (:29). A 429 on the script (R2:863) leaves the page working (by reading) | The form | Playwright with JavaScript off, or a route that blocks the script; a sign-in still succeeds |

**Options for Radzen's look on a static page.**

| Option | Facts | Trade-offs |
|---|---|---|
| Plain markup with the theme's classes and `--rz-*` properties (RZ5) | `RadzenTheme` renders only links, so its CSS loads on a static page (RZ3). The properties are on `:root` (RZ5); that plain markup can read them is CSS behaviour outside the sources: UNVERIFIED, one rendered page settles it. Radzen's class names beyond `rz-col-*` are not in the advisor items: UNVERIFIED (settled by reading a component's rendered output) | Nothing depends on a circuit; `InputText` keeps its binding and the `Input.Email`, `Input.Password` names (CookieAuthHelper.cs:125). Copying classes couples markup to a version |
| Plain markup styled from the project's own tokens (U11) | The login page's comment already chooses plain markup (Login.razor:13-18) | One source for values, no dependence on Radzen's class names; the card can drift from Radzen controls unless both read the same tokens |
| Radzen components inside `EditForm`, statically rendered | RZ11: `RadzenTextBox`, `RadzenPassword` render an input with `name="@Name"`, and `RadzenButton` a button with a type. "Whether their binding and Radzen's validators work without a circuit is not established here" (RZ11). The form post binds by field name `Input.Email` (tests post that name). RZ1 says interactive features need interactivity | Same look as the app; a spike is required first. Login.razor:14-16 states Radzen "need[s] an interactive circuit", which RZ11 does not establish either way |
| Interactive login | **Ruled out for setting the cookie:** "signing in writes Set-Cookie" (Login.razor:14-16; CookieSignInService.cs:21-22; ADR 0008:109-110; [N1]). A variant that posts from an interactive page to a separate endpoint is a new surface, and `/api` is excluded by the framework | Not available as stated |

### U9. Playwright

**Where the checks can run.**

| Place | Host | What it adds | Limits |
|---|---|---|---|
| Developer machine | Local Kestrel, SQL from Testcontainers or docker compose | Fast loop; Windows 11 is supported (PW2) | `/gate` runs `dotnet test` at the root (gate.sh:212), so a browser project in `Envanex.slnx` runs there too, and needs browsers installed and Docker up (already needed). `pwsh` availability on the machine UNVERIFIED; PW2 says "PowerShell is required" |
| CI | `ubuntu-latest` (ci.yml:11); Ubuntu 22.04, 24.04 and 26.04 are supported (PW2); which one `ubuntu-latest` maps to: UNVERIFIED | Every PR; Docker for Testcontainers already works there by the existing suite | `dotnet test --no-build -c Release` runs every test project in the solution (ci.yml:28-29). A new project is picked up with no browsers unless an install step runs after Build and before Test, or the step filters it. The script's path is `bin/Release/net10.0/playwright.ps1` (Directory.Build.props:3; PW2 says to adjust). `pwsh` on the runner: PW2's CI example uses it on ubuntu-latest |
| Restricted deploy | The real host behind an IP restriction | The only place for the front end, TLS, WebSockets on the tier, `X-Forwarded-*`, real CSP delivery, ICU, collation | Run from an allowed address, so a developer machine; GitHub runner addresses are UNVERIFIED. No `WebApplicationFactory.Services`, so no seeding through DI; a demo account or a prepared user is needed. Observation on the host uses logs (framework) |

**Against which host.** A browser needs a real address, and the integration tests use TestServer. `WebApplicationFactory<TEntryPoint>` in
`Microsoft.AspNetCore.Mvc.Testing` v10 has `UseKestrel()`, `UseKestrel(int port)` ("Use `0` to allow dynamic port selection") and
`UseKestrel(Action<KestrelServerOptions>)`, each "Configures the factory to use Kestrel as the server", to be called "before the factory
is initialized either via one of the CreateClient() methods or via the StartServer() method", else `InvalidOperationException`
[N33]; `StartServer()` "Initializes the instance" [N34]. The repo pins 10.0.11 (Directory.Packages.props:42). Learn's integration page
recommends "Playwright for .NET" for browser testing of SPAs [N35]; the passages read give no worked Kestrel-plus-browser sample. How
to read the bound address, and what `Server` returns under Kestrel (documented as the `TestServer` [N32]): UNVERIFIED (a small spike).

What such a host needs in this repo:

- `EnvanexWebApplicationFactory` is reusable: public sealed, with an overload for overrides (:27-37), and it sets the connection string,
  JWT values and `Demo:Enabled`.
- Static assets: "Testing" has none unless `UseStaticWebAssets()` is applied (AnonymousExemptionTests.cs:172-190). Without them
  `blazor.web.js` does not exist and no circuit starts.
- `Auth:Cookie:SecurePolicy=SameAsRequest` is set already (:71), which plain-http Kestrel needs. HTTPS on Kestrel needs a certificate.
- The `Testing` environment is not Development, so `UseExceptionHandler` and `UseHsts` are live (Program.cs:150-155), and a CSP
  gated outside Development applies (R2:1074-1075). `UseHttpsRedirection` has no https port on such a host; behaviour UNVERIFIED.
- Limiter settings: off by default in the factory (:49, :54), on for the 429 flows.
- Users: `IdentitySeeder.EnsureUserAsync` through `factory.Services` (SqlServerFixture.cs:100-112).
- `SqlServerFixture` starts SQL Server from Testcontainers (:42, :215-226).

A separately started process (`dotnet run` or the published app) needs: environment settings `ConnectionStrings__EnvanexDb`,
`Jwt__SigningKey` and the other Jwt values, `Auth__Cookie__SecurePolicy`, and a chosen `ASPNETCORE_ENVIRONMENT`; migrations applied
first (Program.cs starts no migration; T1:445); a port; a readiness wait; teardown. It is closer to production (a published artefact
with its static assets), and has no DI access to seed users, so `Demo:Enabled=true` with a password, or a seed step.

**Packages and set-up (PW1 to PW4 against the repo).** xUnit is 2.9.3 (Directory.Packages.props:46), so `Microsoft.Playwright.Xunit`
1.64.1 fits by its dependency, `xunit.extensibility.core >= 2.8.0`; `Microsoft.Playwright.Xunit.v3` does not. The samples derive from
`PageTest`, a fresh context per test (PW3). The base-class table is shown for MSTest; whether `ContextTest` and `BrowserTest` exist for
xUnit is UNVERIFIED. Axe: `Deque.AxeCore.Playwright` 4.14.0, MIT over an MPL dependency (PW1): a licence point for a public repository.
Central package management means the versions go in Directory.Packages.props. `xunit.runner.visualstudio` is pinned at 3.1.4 (:47); its
interplay with the Playwright package is UNVERIFIED.

**Own project or not, own CI job or not.**

| Choice | Facts |
|---|---|
| Inside Envanex.IntegrationTests, filtered by trait | Reuses `SqlServerFixture` and the `internal` `CookieAuthHelper` (`InternalsVisibleTo` names this assembly only: Envanex.Web.csproj:4, Infrastructure csproj:3). Shares the collection, which runs serially (SqlServerFixture.cs:45-47). Its time lands on the same DLL line as the 60-second measure unless filtered out of `dotnet test` (docs/roadmap.md:207), and gate.sh:212 and ci.yml:29 run no filter |
| New test project (for example tests/Envanex.BrowserTests) | Own summary line, so the 60 s line is untouched. Its own SQL container and start-up. Fixtures must be shared by a project reference or a shared library, and new internals access is needed, or the tests use only public surfaces. `Envanex.slnx` gains it, so `dotnet test` and `dotnet build -warnaserror` include it |
| Same CI job, install step added | One build; adds browser install and a second container to every run. Time UNVERIFIED |
| Separate CI job | Parallel, isolates failures; rebuilds. Whether it gates merging depends on branch protection, which is outside the repo |

**Run time against the 60-second line.** The line concerns `Envanex.IntegrationTests.dll` (docs/roadmap.md:207), with a median of 55 s.
Browser launch, circuit start and per-test contexts are unmeasured: UNVERIFIED (three runs, as that row asks). An in-project suite
has 5 s of headroom by arithmetic.

**CSP acceptance.** The policy itself is H1's decision; below, "expected" means whatever that decision sets. The scope block says these
three are verified together. Playwright APIs beyond PW1 to PW4 (injecting content, init scripts, offline mode, routing) are outside the
sources: each is UNVERIFIED and settled by the Playwright for .NET documentation.

**(a) The expected restrictions are enforced.**

| Check | How it is observed | What it cannot prove |
|---|---|---|
| Header on each response class: a page, `_framework/blazor.web.js`, an asset, a `/login` POST result, a 429, the `/Error` and `/not-found` re-executions, a bodiless challenge, `/_blazor` negotiate. Today `frame-ancestors 'self'` appears on component responses only (R2:1035-1038). Delivery choice decides what these show (R2:1067-1072) | Integration test reading headers; no browser needed. Test the count of headers too: the framework's own appended header and a middleware value can make two policies (AR-C7; R2:1069) | That a browser enforces it. How a browser combines two policies is outside the sources: UNVERIFIED |
| Injected inline script is blocked | In a real page, inject a `<script>` element with text that sets a marker; assert the marker is absent and a violation names `script-src` | Only that form of injection. Whether a given Playwright helper runs as page content or bypasses CSP: UNVERIFIED; PW4 covers only `BypassCSP` |
| Inline style, if style attributes are restricted | Set a `style` attribute by `setAttribute` on an element, and compare computed style; BR2 predicts blocking, while `element.style.x` is not blocked | Under `style-src-attr 'unsafe-inline'` there is nothing to probe here; the probe moves to a `<style>` element against `style-src-elem` |
| Resource from a disallowed origin | Insert an `<img>` or `<script>` with an external `src`; assert a violation and no request reaching a local listener on that address | That all resource types are covered; one probe per directive in the policy |
| Framing from another origin | A page served from a second origin frames the app; assert the frame is blocked. A second origin may be as cheap as `127.0.0.1` against `localhost` on one Kestrel host (origin rule outside the sources: UNVERIFIED; a same-origin control case in the test settles it). AR-C7: on component responses `frame-ancestors` governs, not `X-Frame-Options: DENY`, so `'self'` allows same-origin framing. Responses with no CSP keep `DENY` (SecurityHeadersMiddleware.cs:18) | Other browsers: tests run on Chromium by default (PW2). `Playwright.BrowserName` can vary it (PW3), at a cost |

**(b) The required flows work under the enforced policy.**

| Flow | Observed by | What it cannot prove |
|---|---|---|
| Sign-in, wrong password, sign-out | Real form, cookie set, redirect | Nothing about flows not driven |
| Shell: navigation, narrow-width menu (the `onclick`, or its replacement) | Clicks, URL, visible state | Touch on a real device |
| Grid: paging, sorting, filtering | Rows and total change on each action; `RadzenDataGrid`'s style attributes applied: compare computed style of a known element (BR1, RZ10). A blocked style attribute changes the layout, not the data, so a "rows changed" assert alone misses it | Components not used in the flow: RZ10 says 157 of 248 files carry `style=` |
| Reconnect UI | Cut the transport; assert the modal, its Turkish text, recovery. `ReconnectModal.razor.js` is a module loaded from `self` (ReconnectModal.razor:1) | A real restart's timing: `rejected` and `resume` paths need a host stop (R2:524-530) |
| Error page | Forced failure on a test host; the page is styled and no violation occurs | A real outage |

**(c) No unexpected violation.** Capture `securitypolicyviolation` from page start with `document.addEventListener` (BR3), and console
errors, with `BypassCSP` left false (PW4). Fail on any violation not expected by (a)'s probes.

Cannot prove: pages not visited; behaviour in other browsers; anything outside the driven flows. BR3 does not say whether the event
fires for a report-only policy, so with Report-Only this check is unproven; the console is R2's only report-only channel (R2:1088-1093),
and `report-to` is excluded as a public endpoint (R2:68-69). An enforced policy in the test host is the case the sources support.

**Responsive checks.** `ViewportSize` per context, default 1280x720; `IsMobile`, `HasTouch`, `ColorScheme`, `Locale`, `ReducedMotion` can be
emulated (PW4). PW3: context options come from overriding `ContextOptions()`. Candidate widths come from U11's three scales, one each side
of a boundary that changes layout: the template shell at 640/641 if it survives, Radzen at 576, 768, 1024, 1280, Bootstrap at 576, 768, 992,
1200, 1400. Choosing the named set is the design phase's. Observable: no horizontal page scroll (document width against viewport), the menu
reachable and operable, the login card usable, the grid usable or scrolled inside its own container. Emulation is not a device.

**Accessibility checks.** `Page.RunAxe()` with `RunOnly` by tag; the README shows `wcag2aa` (PW1). Whether a WCAG 2.2 tag exists is UNVERIFIED.
Run per state, not per URL: login first load, error shown, grid loaded, reconnect modal open, access denied. Keyboard and screen-reader passes
stay manual unless a test is written for them (U7).

### U10. Radzen in this app

Radzen.Blazor is already a Web package reference (Envanex.Web.csproj:21) and unused: no `Radzen` in Components or Program.cs (grep).

**Where each set-up step goes (RZ1).**

| Step | Place | Under option A | Under B | Under C |
|---|---|---|---|---|
| Usings | Components/_Imports.razor | Same | Same | Same |
| `AddRadzenComponents()` | Program.cs, with the services at :22-56. Scoped (RZ2), so one set per circuit and per request | Same | Same | Same |
| `<RadzenTheme Theme=... />` | App.razor `<head>`. It renders only links (RZ3), so it works in a static `App`. Run-time switching needs `ThemeService` and JS (RZ3) | Same | Same | Same |
| Script | After App.razor:20. The vendor writes `?v=` by hand; the repo's pattern is `@Assets[...]` (App.razor:9-11, :20). Whether `Assets` resolves `_content/Radzen.Blazor/Radzen.Blazor.js` to a fingerprinted URL: UNVERIFIED, settled by the build's static-web-assets manifest. On `/login` the script is an unused download unless split by layout | Same | Same | Same |
| `<RadzenComponents @rendermode=... />` | MainLayout.razor | Inherits the mode on interactive pages. On a static-excepted page (`/login`, `/sign-out`, `/Error`, `/not-found`) that shares `MainLayout`, an explicit `@rendermode` on the instance makes it an interactive root, so it **opens a circuit on the login page**, by reading [N1]. A separate layout for static pages avoids it | `MainLayout` is static [N7]; the instance is an island on **every** page using it, so every page holds a circuit, which removes B's main advantage unless the layout is split or the instance moves into data pages | As B |

Dialogs, notifications and tooltips need `RadzenComponents` (RZ2). Whether `RadzenDataGrid`'s filter popups do: UNVERIFIED. Under B and C a page's
interactive root and a layout island in one tab would need one circuit to share `DialogService`; "each browser screen requires a separate circuit" [N8]
suggests one, but no page read states it for two roots: UNVERIFIED (count circuits with a `CircuitHandler`).

RZ1: interactive features need interactivity on "the container .razor file" or the component's own `@rendermode`. So a grid in a static page needs an
interactive wrapper (option C) or an interactive page (option B). Child content and `RenderFragment` parameters cannot cross into an interactive root
from a static parent [N1]: a `RadzenDataGrid` with column templates must sit inside the interactive component, not be passed into it.

**Coexisting with Bootstrap, `app.css` and scoped CSS.**

- Head order today: Bootstrap, `app.css`, `Envanex.Web.styles.css` (App.razor:9-11). Where `RadzenTheme` sits in that order decides what overrides
  what; overrides of `--rz-*` belong after it (RZ5).
- RZ4: the `-base` sheets omit global element rules (h1 to h6, scrollbars). Today those come from Bootstrap. Removing Bootstrap leaves them to `app.css`.
- Bootstrap's dependents: U7's class list, plus `--bs-secondary-color` (app.css:54) and the `.form-floating` rules (:53-60), template leftovers.
- `app.css` sets a global font (:2), link colour (:6) and `.btn-primary` (:9-13); these sit beside Radzen's. Collisions beyond `rz-*` names: UNVERIFIED.
- The repo uses `::deep` to reach child markup from scoped files (MainLayout.razor.css:24-35; NavMenu.razor.css:62-82). Whether scoped rules can reach Radzen's
  inner elements, and their DOM: UNVERIFIED (Learn's CSS isolation page was not read; a rendered component settles it).
- `ReconnectModal.razor.css` hard-codes colours (:24, :93, :100, :115).

**What a CSP must allow for Radzen.** Two delivery paths for style attributes exist, and both fall under the same directive:

1. Server-rendered markup (static, prerender) carries `style="..."` in HTML: an inline style applied to a DOM element (BR2).
2. Interactive renders set it with `element.setAttribute` (BR1), which BR2 names: blocked without `'unsafe-inline'`, as "setting the style attribute directly".
   Only `element.style.x = ...` escapes, and that is what Radzen's JS uses apart from :168 and :3677 (RZ12).

| Directive | Need | Source |
|---|---|---|
| `style-src-attr` | Style attributes, unavoidable with `RadzenDataGrid` (RZ10; decision 8) | RZ10, BR1, BR2 |
| `style-src-elem` | `'self'` for theme and app stylesheets; Radzen's JS creates no style element (RZ12). Framework injection: UNVERIFIED (R2:1058) | RZ3, RZ12 |
| `font-src` | `'self'`: fonts ship in the package, relative `../fonts` (RZ6) | RZ6 |
| `img-src` | `data:` if a `standard*` theme is used (RZ6). The repo needs `data:` anyway: NavMenu.razor.css:11, :38-46, app.css:40, Bootstrap (R2:1060) | RZ6 |
| `script-src` | `'self'`: `Radzen.Blazor.js` has no `eval`, `new Function` or string timers, so no `'unsafe-eval'` (RZ12) | RZ12 |
| External origins | None unless the map component is used (maps.googleapis.com, RZ12). The AI chat endpoint is empty by default (RZ2) | RZ2, RZ12 |
| `connect-src` | Nothing added by the items read | |

**Options for style attributes.**

| Option | Effect | Trade-offs and limits |
|---|---|---|
| `style-src-attr 'unsafe-inline'`, with `style-src-elem 'self'` | Attributes allowed, style elements and sheets stay strict | Baseline since December 2022 (BR2). Leaves injection of a `style` attribute possible; its severity is outside the sources: UNVERIFIED. Probes in U9(a) move to `<style>` elements |
| `style-src 'self' 'unsafe-inline'` | Learn's simple form: "If the app uses inline styles, specify `unsafe-inline`" (R2:1058) | Allows inline style in general; that it also opens `<style>` elements follows from BR2's fallback order (by reading), so it is weaker than the row above |
| `'unsafe-hashes'` with a hash per value | Allowed by BR2 as an applicable value | Workable only for literal values. RZ10's literals are few on the grid, but 157 files carry `style=` and some values may be computed (UNVERIFIED): every upgrade changes hashes. Whether hashes apply to attributes set through `setAttribute`: UNVERIFIED |
| Avoid components that emit style attributes | `RadzenStack` can be replaced by CSS | **Ruled out as the whole answer**: `RadzenDataGrid` "renders literal ones" (RZ10) and is the standard grid (decision 8). It reduces, not removes, the need |
| Restrict and accept the breakage | A blocked `style="visibility:hidden"` would not hide its element, and `flex-wrap:nowrap` would not apply (by reading) | A layout change with no exception; U9(b) must look for it. Which elements matter: UNVERIFIED |

`Virtualize` is CSP-compliant only from 11.0 (R2:1058) and renders inline styles; `AllowVirtualization` defaults to false (RZ8), so the default grid
does not use it.

**Requests Radzen adds to a page load (L2), arithmetic only.** Base cold page: 7 (R2:776-777).

| Adds | Count | Source |
|---|---|---|
| Theme stylesheet | 1 | RZ3 |
| `-wcag` stylesheet, if set | 0 or 1 | RZ3 |
| Icon font preload | 1, "by default" | RZ3 |
| `Radzen.Blazor.js` | 1 | RZ1 |
| Text font files | 0 to 2 (which theme uses which file: UNVERIFIED) | RZ6 |
| A circuit: negotiate, transport, perhaps `/_blazor/initializers` (AnonymousExemptionTests.cs:212) | 2 or 3 on interactive pages; each poll more on Long Polling (R2:807-812) | T1:635-640 |

So a cold interactive page is 12 to 16 requests, about 6 to 8 such loads a minute against today's single 100-per-minute bucket (Program.cs:103-108), for the
whole site. Removing Bootstrap takes one off. Fingerprinted assets may be cached (T1:632-633, UNVERIFIED). Under U1 option A later navigation adds none; under B
and C each adds a fetch, plus a circuit when one reopens. L2's exemptions change this arithmetic, and it is an input to R2's open questions 20 and 21.

### U11. Design tokens and responsive behaviour

**Where tokens can live and how they reach Radzen.**

| Route | Facts | Limits |
|---|---|---|
| Overriding `--rz-*` after the theme | Theme values are custom properties on `:root` (RZ5). A later project sheet can set them | Which variables exist and which components read them: UNVERIFIED (read `themes/_css-variables.scss`). Values compiled into rules rather than exposed as variables do not change |
| A custom theme file through `CssPath` | Any non-free theme name is served from the app's `CssPath` or `css/` (RZ3) | The file must supply what a `-base` sheet supplies; the paid theme editor is outside scope (RZ1) |
| Rebuilding from Sass | The brief's case | UNVERIFIED that it works here. The repository has no Sass build: no `package.json`, no `.scss` (glob); such a step would also touch CI and the SDK-only build |

Tokens can be defined in a project stylesheet (app.css, or a new one) and mapped onto `--rz-*`. The roadmap's phrase is "design tokens and a Radzen theme built from
them" (docs/roadmap.md:74-75); whether the first route satisfies it is the design phase's reading. A run-time theme swap changes only the link's `href` (RZ3), so a
separate token sheet stays in place. Premium themes are paid (RZ1); the free families are listed in RZ3. The free theme chosen sets the fonts, the `data:` body image
(standard only, RZ6) and the `-wcag` sheet's content.

**What is in the CSS today.**

- `app.css`: hard-coded font (:2), colours (:6, :10-12, :16, :28, :32, :36, :42, :50), the base64 error icon (:40), and one Bootstrap variable (:54). No custom properties of its own.
- `MainLayout.razor.css`: the template gradient (:12), `#f7f7f7`, `#d6d5d5` (:16-17), a fixed 250px sidebar (:55), `lightyellow` error bar (:81), `color-scheme: light only` (:80).
- `NavMenu.razor.css`: toggler, white-on-dark colours (:6, :15, :63, :75-81), `data:` icons, of which `.bi-plus-square-fill-nav-menu` and `.bi-list-nested-nav-menu` (:41-47) are unused by NavMenu.razor.
- `ReconnectModal.razor.css`: its own colours and animations.
- Bootstrap 5.3.3 exposes `--bs-*` (bootstrap.css:32, :77-84), with a dark set from :130. The repo does not use `data-bs-theme` or `prefers-color-scheme` (grep of Components and app.css: none).
- Scoped CSS bundles to `Envanex.Web.styles.css` (App.razor:11). Whether custom properties reach scoped rules as they do any rule is CSS behaviour outside the sources: UNVERIFIED, one rendered page settles it.

So three variable systems would coexist if Bootstrap stays: project tokens, `--bs-*`, `--rz-*`. docs/roadmap.md:210 names the Bootstrap form as a template leftover; it does not say Bootstrap goes (U7 lists what depends on it).

**Viewport.** `width=device-width, initial-scale=1.0`, with no `maximum-scale` or `user-scalable` (App.razor:6).

**Breakpoints: three scales, not two.**

| Scale | Values | Source |
|---|---|---|
| Radzen | xs 576, sm 768, md 1024, lg 1280, xl 1920, xx 2560 | RZ7 |
| Bootstrap | sm 576, md 768, lg 992, xl 1200, xxl 1400 | bootstrap.css:779-784 |
| Template shell | 640.98 / 641 | MainLayout.razor.css:39, :49; NavMenu.razor.css:92 |

Bootstrap's `md` and Radzen's `sm` agree at 768, and both have 576; 992/1024 and 1200/1280 differ. The template's collapse at 641 agrees with neither. RadzenSidebar hides at max-width 768px (RZ7), so a shell built on it collapses at 768. `rz-col-*` use Radzen's scale; a page mixing `rz-col-*` and Bootstrap grid classes would change at different widths (by reading).

**RadzenSidebar (RZ7).** Responsive by default, only inside a `RadzenLayout`, hiding itself at max-width 768px. Under U1 option B or C a `RadzenLayout` in a static `MainLayout` needs a decision: a toggle needs interactivity (RZ1), while `@Body` cannot pass into an interactive layout [N7]. Under option A the layout is interactive on interactive pages, and the static pages get a static copy whose toggle is inert (by reading). A plain-CSS collapsing shell avoids both, as the template's checkbox does (NavMenu.razor:9; NavMenu.razor.css:88-90), at the cost of its points in U7. Whether RadzenLayout renders usefully with no circuit: UNVERIFIED.

**RadzenDataGrid on narrow screens: UNVERIFIED, outside the sources.** Unknown: horizontal scroll inside its container versus page overflow; column hiding or priority parameters; pager and filter row layout at narrow widths; touch behaviour of filter popups; whether any responsive mode exists. Settled by a Playwright run at the chosen widths and by the vendor's documentation. Reflow (U7) makes this an accessibility question as well as a layout one.

## Existing patterns to follow

- `Result` for expected failures, exceptions for bugs and infrastructure faults (CLAUDE.md, Key Patterns). `ThrowIfNull` for null references, even in `Result` methods (Product.cs:41; GetProductByIdQueryHandler.cs:20).
- Use cases: `ICommandHandler`/`IQueryHandler`, hand registration in `AddApplication`, tested by `AllRegisteredServices_ShouldResolve` and the decorator theory (DependencyInjection.cs; DependencyInjectionTests.cs:61-113; ADR 0005:23-35). A new query adds a registration line and a line in that test.
- Query handler shape: `ArgumentNullException.ThrowIfNull(query)`, repository call, `Result.Success`/`Failure` (GetProductByIdQueryHandler.cs:18-30). DTOs: `sealed class` with `required init` for list projections (ProductListDto.cs:3-9; ADR 0006:65-70).
- Repository shape: interface in `Application/Abstractions/Persistence`, `internal sealed` implementation, `AsNoTracking` on reads, `ToListAsync(ct)`, `CancellationToken ct = default` (ProductReadRepository.cs; UnitOfMeasureReadRepository.cs:18-30). No `SaveChanges` in a repository (ADR 0005:41-45).
- Own scope for circuit-long objects: Provider :62-63. `IServiceScopeFactory` in a constructor (:22, :27).
- Validators: `.WithErrorCode(...)`, never `.WithMessage(...)` (ADR 0005:69-72; LoginCommandValidator.cs). Singleton validators must stay stateless (ADR 0005:135-138).
- Error text: `TurkishErrorMessages.GetMessage(code, fallback)` in Web; a new code in Domain or Application needs both tables (ADR 0006:119-122; ResultMappingTests.cs).
- Grid guard semantics: refuse, do not clamp (ADR 0006:47-53). Lists derived in tests from the source of truth, never restated (ProductsDatasourceTests.cs:213-228, :243-257).
- Named exemptions at the point of use, each with a behaviour test (Program.cs:197-213; AnonymousExemptionTests.cs).
- Test hosts: the override overload of `EnvanexWebApplicationFactory` rather than new subclasses (:21-26); `Demo:Enabled=false` pinned; the non-redirecting client for page probes (CookieAuthHelper.cs:50-55); DOM facts by regex on rendered HTML (LoginPageTests.cs:157-158). `ToQueryString()` to prove translation (ProductsDatasourceTests.cs:203-210). A test that guards a regression is proved by mutation (CLAUDE.md, Verification rules).
- Race handling: exact error-number filter, `IdentityResult` code as success, two-thread test on unmodified production code (IdentityRoleSeeder.cs:45-72; IdentityRoleSeederTests.cs:57-88).
- Razor: `@Assets[...]` for static files (App.razor:9-11, :20); page comments stating why (Login.razor:13-18; SignOut.razor:8-12); Turkish UI text, English code.
- Layers: components, invoker, Radzen and DevExtreme stay in Web. Use cases and field enums in Application. EF, collation and index mapping in Infrastructure. Domain untouched, unless a seed or `Code` rule changes. No option above needs an upward reference.

## Data model touched

No schema change is chosen. Current tables (Migrations/20260904115921_InitialSchema.cs):

- `dbo.Products`: `Id` uniqueidentifier PK, `Code` nvarchar(50), `Name` nvarchar(200), `UnitOfMeasureId` uniqueidentifier FK restrict, `ReorderPoint` decimal(18,6), `IsActive` bit, `RowVersion` rowversion, `ListPrice_Amount` decimal(18,4), `ListPrice_Currency` nvarchar(3). Indexes: `IX_Products_Code` unique, `IX_Products_UnitOfMeasureId`.
- `dbo.UnitOfMeasures`: `Id`, `Code` nvarchar(20), `Name` nvarchar(200), `BaseUnitId` nullable self-FK restrict, `ConversionFactor` decimal(18,6), `IsActive`, `RowVersion`. Indexes: `IX_UnitOfMeasures_Code` unique, `IX_UnitOfMeasures_BaseUnitId`.
- `dbo.Warehouses`: no application layer (docs/roadmap.md:184); not on the grid.
- Value converters: `Quantity`, `Currency` by convention (EnvanexDbContext.cs:31-37). `Money` a complex property (ProductConfiguration.cs:26).

Options that would touch schema, each a migration under `--context EnvanexDbContext`, LF normalisation, and a db-reviewer pass:

- Sort indexes on `Products.Name`, `ListPrice_Amount`, `IsActive`, possibly composite with `Code` (docs/roadmap.md:186; U5); `UnitOfMeasures.Name`. What can be served across the join is limited (U5).
- Column collation on `Name` columns (U4). A database-level collation cannot be altered on Azure SQL after creation (U4).
- Remapping `Quantity`/`Currency` as complex types (ADR 0006:104-107), which the roadmap's :187 may need for REST.
- `HasData`, if chosen: `InsertData` operations and snapshot growth (U6).

A new read method and DTO are not schema. No Identity schema change comes from this topic.

## Risks and unknowns

**Found here, not in the brief.**

- `RadzenComponents` in `MainLayout`, as the vendor instructs, opens a circuit on `/login` and every other page sharing the layout, by reading. On F1 that spends the WebSocket cap on anonymous visitors (U1, U10).
- "Equivalent protection" for the invoker covers handlers, not repositories or `DbContext`: P3 and P4 leave `IProductReadRepository` injectable (U2a).
- Queries have no decorator and no validation stage, so bounds on the typed query need a new home (U2d, U4).
- Azure SQL's database collation cannot be changed after creation; the choice is made before the first deploy, and the local and test databases must match or tests prove nothing about Turkish order (U4).
- `ToUpperInvariant` on `Code` and a Turkish case-insensitive collation can disagree, so a `Code` search can lose rows after a collation change (U4).
- `tr-TR` culture depends on ICU on Linux; in invariant mode creating it throws at run time (U4).
- A blocked style attribute changes the layout with no exception, and a "rows changed" check passes (U9, U10).
- Two `LoadData` calls in flight can complete out of order (U2d).
- The default retry budget, 56 to 88.6 s, can hold a grid in a loading state with no deadline (U2d; AR-C8, AR-K2).
- `TotalSummary` and `Select` may reach fields outside the allowlist, turning a 400 design into a 500 (U5, UNVERIFIED).
- The guard's filter walk stops at the first field of a flat list (U5, by reading).
- A Playwright project in `Envanex.slnx` is picked up by `dotnet test` in CI and in `/gate`, so browsers become a precondition of both unless filtered (U9).
- `InternalsVisibleTo` names one test assembly, so a new browser project cannot reuse `CookieAuthHelper` or internals (U9).
- `HasData` would run in every test database, against `ResetAsync`'s assumptions (U6).
- The login form skips `LoginCommandValidator`, so REST and form differ on empty and malformed input: 400 against the credential error (U8).

**Contradictions in the records.**

- .claude/agents/db-reviewer.md:40 against :42 and ADR 0005:47-50 on `IQueryable` (U2c).
- Login.razor:14-16 states Radzen needs a circuit; RZ11 leaves that open (U8).
- CLAUDE.md:47-48 lists `db/` with `scripts/`, `views/`, `procs/`; no such files exist at HEAD (U6).
- ADR 0006:129 says PR 8 adds a stock grid; docs/roadmap.md:84-86 places stock screens in PR 10.
- Learn's boot-seeding warning against ADR 0008:126-130 (U6).
- CLAUDE.md:80 says `DataSourceLoader.Load`; the code calls `LoadAsync` (ProductsController.cs:160). Harmless.

**Dependent on a test, no deploy needed.** `LoadData` during prerender; which `LoadDataArgs` members the grid fills per column and operator; `AcceptsInteractiveRouting()` on a re-executed request; the fresh-scope provider's behaviour; EF translation of typed order and filter on `Quantity` and `Currency`; `COUNT` shape; `Select` and `TotalSummary` on the REST surface; `LoadResult` materialisation; Radzen inputs in a static form; `Assets` resolving Radzen's script; two interactive roots in one circuit; Turkish comparison and order under the default collation; `ToUpperInvariant` on Turkish letters; `UseKestrel` address and `Server` behaviour.

**Dependent on the real host.** `CultureInfo.CurrentCulture` and ICU on each OS; the circuit behaviour at the F1 cap (C-1.4); CSP delivery through the front end; reachability of a restricted deploy from GitHub runners.

**Dependent on outside sources.** `RadzenDataGrid` on narrow screens; column feature parameters; WCAG 2.2 wording; what axe covers; Playwright's injection, init-script and offline APIs; browser handling of two CSP headers; the origin rule for the framing probe; CSS inheritance of custom properties; Learn's CSS isolation page (not read).

**Not run.** No test, build or browser check supports this file. Pages without "full" in the source list were read as excerpts. ADR 0007 was read at :80-109 only. Topic 1 was read at the passages cited.

## Open questions for the human

Render mode

1. U1: interactive routing with static exceptions, per-page interactivity, or static pages with islands.
2. Prerendering on or off for data pages; if on, whether state is persisted to avoid the second query.
3. Under option B or C: what happens to `NotAuthorized` (Routes.razor:14-20) and to docs/roadmap.md:202, whose closing condition no longer holds.
4. What a user sees when the circuit turns anonymous, if the U1 option does not give `NotAuthorized` in place.
5. Where `RadzenComponents` lives, and whether static pages get a separate layout.

Invoker

6. The protection that proves components use only the invoker: P1, P2, P3, P4, P5 or a combination; and whether it must also cover repositories, `DbContext` and `IServiceProvider`.
7. Whether the invoker reads `AuthenticationStateProvider` itself or takes the cascading task from the component.
8. The shape of a denial: a `Result` error code (where declared), a distinct outcome type, or another; and whether anonymous and no-role are distinguished.
9. Whether `RevalidationInterval` becomes configurable so that a real-loop test can run (ties to R2's question 3).
10. Whether AR-K1's false denial after a reconnect is accepted for PR 7 or fixed.
11. Which exceptions the invoker catches: named transient errors only, or more; what it returns; what it logs.
12. A deadline for an operation: none, a per-call timeout, or a token owned by the component (AR-K2).
13. How materialisation is proven: which of the means in U2c.
14. Whether a query validation stage is added, or bounds live in the mapper or the handler.

Grid and data

15. The typed query against `DataSourceLoader` on the UI path (the framework's leaning, not a decision), and so whether the guard applies on the UI path.
16. Whether REST and UI share one field definition, and how drift is tested.
17. The UI path's bounds: the same 20/100/10,000, and refusal or clamp.
18. Total count policy: every load, or only when the filter changes.
19. Which filter operators are supported per field type, and what the user sees for an unsupported one.
20. `ListPriceCurrency` and `ReorderPoint`: fix on the typed path only, or the model remap that closes REST too, and in which PR.
21. How `Select` and `TotalSummary` are defined on REST: rejected, or allowlisted.
22. Which of the extra guard observations in U5 (group with no selector; flat filter walk) join the fix list.
23. Database collation, column collation or neither, decided before the first deploy creates the database; and whether local and test databases are changed to match.
24. Culture: `UseRequestLocalization("tr-TR")`, explicit formats, or another; and how money shows mixed currencies.
25. Which indexes, after what measurement, and on which candidate.

Seed

26. The seed method: `HasData`, boot seeder, `UseSeeding`, script, or tool; and whether ADR 0008:126-130's boot pattern extends to business data.
27. Which environments receive it, and through which switch.
28. Volume: one realistic set, or a realistic set plus a measurement set that stays out of production.
29. How the choice fits the migration mechanism left open in topic 1 (H6).

Accessibility and shell

30. Whether Bootstrap stays, in part or whole, and when it goes.
31. Radzen's Turkish text: custom `ILocalizer` or a `Radzen.Blazor.RadzenStrings` resource.
32. Whether the `-wcag` sheet is used (one more request; effect unread).
33. Which WCAG 2.2 AA criteria become automated checks and which manual; who runs the screen-reader pass.
34. The Error page: what stays (request id), and its Turkish content.

Login card

35. Form validation: browser only, a server-side validator on the form, or the REST validator's rules; and whether an empty submit spends a permit.
36. The 429 state's content, once R2's question 22 is answered.
37. The antiforgery failure state: leave the bare 400, or give it a page; and how.
38. Already signed in: show the form, a notice, or a redirect, including for a role-less user.
39. Signed out and session-ended messages: none, or a marker, and which.
40. The demo offer on the card: printed credentials, a one-click form, or a separate page; and how the password is handled.
41. The look on the static page: which of the U8 options, after any spike.

Playwright and CSP

42. Own project or the integration project; own CI job or the same job; how `/gate` treats it.
43. Kestrel through `WebApplicationFactory`, or a separately started process.
44. Whether the 60 s line is measured with or without browser checks, and any budget for them.
45. Which browsers: Chromium only, or more.
46. Whether browser checks are required on every PR, or on a schedule.
47. CSP style option (U10), which feeds R2's questions 29 to 32.
48. Whether U9's three CSP parts are acceptance criteria on CI, the restricted deploy, or both.
49. Whether `Deque.AxeCore.Playwright`'s MPL dependency is acceptable.
50. The named viewports.

Tokens and responsive

51. Which free Radzen theme is the base; `material`, as the vendor's example, or another.
52. Tokens through `--rz-*` overrides or a custom theme file; whether a Sass build is acceptable at all.
53. One breakpoint scale for the app, and which; or tolerate two.
54. RadzenLayout and RadzenSidebar for the shell, or plain CSS.
55. Dark theme: in scope or not.

Inherited and still open

56. Operating system for F1 under candidate (b): U1's WebSockets and U4's ICU differ by OS.
57. Whether the first interactive build is what the restricted deploy verifies, since T1:693 records that an earlier deploy cannot validate circuits.
