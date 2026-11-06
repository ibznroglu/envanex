# Advisor record: confirmations and corrections for the PR 7 UI and data research (topic 3 of 3)

- **Date:** 2026-11-05, amended 2026-11-07 (section 3, K1)
- **Read with:** `thoughts/shared/research/2026-11-05_pr7-ui-and-data-architecture.md` (R3), blob
  `b46cc432b93cfd4d951849314ff2479081aa65ab`, commit `259b12b`. "R3:n" is line n of that blob.
- **Status:** facts only. This record makes no decision and no recommendation. It does four things:
  - settles items that R3 left UNVERIFIED, where the advisor could read the source;
  - confirms the decision-relevant claims it spot-checked;
  - corrects R3's account of where an unhandled exception goes;
  - notes one inconsistency inside R3.
- **Sources:**
  - Radzen.Blazor at tag `v11.2.8` (commit `33e196658d8fdedbc333bf45df177d854684e5e5`; the package version
    pinned at Directory.Packages.props:9), paths under `Radzen.Blazor/`.
  - dotnet/aspnetcore at `v10.0.11`, compared with `v10.0.0` where marked.
  - Microsoft Learn pages (URLs at the end).
  - Repo anchors are at `259b12b`. Nothing here was built, run or tested.

## 1. Items settled from source

**S1. RadzenDataGrid does not raise `LoadData` during prerendering.**
- With a `LoadData` delegate and `Data` null, `OnParametersSetAsync` does not load
  (RadzenDataGrid.razor.cs:2745-2757).
- The first load comes from `OnAfterRenderAsync(firstRender)`, through `ReloadOnFirstRender` and `Reload`, to
  `InvokeLoadData` (PagedDataBoundComponent.cs:445-464; RadzenDataGrid.razor.cs:3126-3137, :2653).
- Learn: `OnAfterRender` and `OnAfterRenderAsync` "aren't invoked during prerendering or static server-side
  rendering (static SSR)".
- So, with prerendering on, the static pass renders the grid without rows, and the grid queries once, after the
  circuit starts.
- This settles R3:272-273. R3:267's "twice on a full load" applies to components that load in
  `OnInitialized{Async}`, not to this grid's `LoadData` path.

**S2. What the grid sends to `LoadData`.**
- On the non-virtualised path, `Skip` is the current offset and `Top` is `PageSize`, whether or not paging is on
  (RadzenDataGrid.razor.cs:2653, :2693-2734).
- `PageSize` defaults to 10 and `AllowPaging` to false; `PageSizeOptions` is a parameter
  (PagedDataBoundComponent.cs:62-85, :197).
- Filters: there is one `FilterDescriptor` per filterable column that has a value, or whose operator is IsNull,
  IsNotNull, IsEmpty or IsNotEmpty.
  - `Property` is the column's filter property.
  - `FilterProperty` is set only when the column's `FilterProperty` differs from its `Property`.
  - `CollectionFilterMode` is not set (RadzenDataGrid.razor.cs:2703-2720).
- `SortDescriptor.SortOrder` is `SortOrder?`, with the values `Ascending` and `Descending` (SortDescriptor.cs;
  SortOrder.cs).
- `FilterOperator` has 17 values: Equals, NotEquals, LessThan, LessThanOrEquals, GreaterThan,
  GreaterThanOrEquals, Contains, StartsWith, EndsWith, DoesNotContain, In, NotIn, IsNull, IsEmpty, IsNotNull,
  IsNotEmpty, Custom (FilterOperator.cs).
- `LoadDataArgs` has no group member: its public members are the six that RZ8 lists (LoadDataArgs.cs:10-75).
- This settles R3:503-508.

**S3. Column switches.** `RadzenDataGridColumn` has `Sortable`, `Filterable` and `Groupable`, each true by
default, and `FilterOperators`, which limits a column's operators (RadzenDataGridColumn.razor.cs:615, :622,
:657, :1696). This settles the parameter names that R3:547 and R3:549 left open.

**S4. Reading the provider from a fresh scope throws.**
- The app's provider derives from `ServerAuthenticationStateProvider`
  (RevalidatingServerAuthenticationStateProvider.cs:14-15).
- That class's `GetAuthenticationStateAsync` throws `InvalidOperationException` ("Do not call
  GetAuthenticationStateAsync outside of the DI scope for a Razor component...") when no state was set on that
  instance (ServerAuthenticationStateProvider.cs:16-18; the file is identical at v10.0.0 and v10.0.11).
- A provider resolved in a new operation scope has no state set, so reading it throws.
- This settles R3:480-483.

**S5. Further interactive roots on a page join that page's circuit.**
- `ComponentHub.UpdateRootComponents` takes the connection's active circuit and hands it the root-component
  operations (ComponentHub.cs:169-171, :218; CircuitHost.cs:761, :882-899).
- So `RadzenComponents` as a layout island and a grid island on the same page share one circuit and its scoped
  services (RZ2).
- This settles R3:890-892.

## 2. Decision-relevant claims confirmed

**Azure SQL collation (R3:565, :578-579, :1036).** Two Learn pages agree:
- "The `ALTER DATABASE COLLATE` statement is not supported on Azure SQL Database. Specify database collation
  and catalog collation at the time of CREATE DATABASE" (Set or change the database collation, Limitations).
- "You can't change the database collation after you create the database. You must recreate the database"
  (Azure SQL modifiable configuration reference).
- The first page also says that a column's collation can still be changed with `ALTER TABLE ... ALTER COLUMN ...
  COLLATE`, and that "Changing the collation of a database or individual columns does not modify the underlying
  data already stored in existing tables".

**Repository claims spot-checked and found as R3 states them.**
- **The login form skips `LoginCommandValidator`.** The form calls `CookieSignInService` (Login.razor:54-64),
  which calls `IIdentityService` directly (CookieSignInService.cs:58). Login.razor:59 records that an empty
  credential is meant to be a failed sign-in. So R3:1047 describes a deliberate difference between REST and the
  form, not an unnoticed path.
- **`DataSourceGuard`.** The group check passes the selector as it is (DataSourceGuard.cs:84-93). The filter walk
  returns after checking a leading field name, and a one-element list passes unchecked
  (DataSourceGuard.cs:180-228). What the library does with either input stays UNVERIFIED, as R3 says.
- **db-reviewer.md.** :40 contradicts :42.
- **`InternalsVisibleTo`.** It names Envanex.IntegrationTests only (Envanex.Web.csproj:4;
  Envanex.Infrastructure.csproj:3).
- **gate.sh.** It runs `dotnet test` with no filter (:212).
- **The 641px breakpoint.** It is at MainLayout.razor.css:39 and :49, and at NavMenu.razor.css:92.
- **The stock grid's PR.** ADR 0006:129 says PR 8; docs/roadmap.md:86 puts the stock screens in PR 10.

## 3. Corrections to R3

**K1. Where an unhandled exception from interactive work goes.**

*Scope.* This corrects two statements:
- R3:434: "So whatever the invoker does not catch reaches the circuit".
- R3:439-440: an `ErrorBoundary` around the page "leaves exceptions in event handlers to the rule above".

It also qualifies R3:268 and R3:359, which say "fatal" without the boundary case. R2:969's own statement, that a
boundary does not change this "for exceptions outside it", is correct as written; R3 widened it.

*The renderer's rule.* Source: Renderer.cs at v10.0.11, identical at v10.0.0.
- **Events.** The renderer looks up the event's receiver component (:491-499).
  - A synchronous throw from the handler goes to `HandleExceptionViaErrorBoundary` with that component
    (:530-546).
  - An asynchronous fault goes through `GetErrorHandledTask` to the same method (:558, :1119-1133).
- **Lifecycle tasks.** These take the same route: `SetParametersAsync` (ComponentState.cs:269; Renderer.cs:638-664)
  and `OnAfterRenderAsync` (Renderer.cs:972-995).
- **The boundary walk.** `HandleExceptionViaErrorBoundary` walks `LogicalParentComponentState` up from that
  component and hands the exception to the closest `IErrorBoundary` (:1154-1198).
  - Only when no boundary is found is the exception passed to `HandleException`, the fatal path.
  - A `NavigationException` is never given to a boundary (:1160-1167).
- **In a circuit.** The fatal path is `RemoteRenderer.HandleException`, which logs and raises `UnhandledException`
  (RemoteRenderer.cs:116-131); the circuit host subscribes to that event (CircuitHost.cs:87). Learn: "Blazor
  treats most unhandled exceptions as fatal to the circuit where they occur".

*Three cases, kept apart.*

1. **An ancestor `ErrorBoundary` inside the same interactive tree.**
   - It receives the exceptions of the event handlers and lifecycle methods of the components it wraps, and the
     circuit survives. Learn: "If the component where the error boundary is placed is interactive, the error
     boundary is capable of activating for interactive components that it wraps".
   - On handling, the renderer renders the boundary's subtree empty, so the failed components are discarded
     (Renderer.cs:1175-1178).
   - The boundary then shows its error content until `Recover()` is called (ErrorBoundaryBase.cs:40-48;
     ErrorBoundary.cs:26-34).
   - More than `MaximumErrorCount` errors between recoveries, 100 by default, is fatal (ErrorBoundaryBase.cs:29,
     :75-78).
2. **A boundary that exists only in static SSR.**
   - An interactive root is attached with no parent (Renderer.cs:228-244, `AttachAndInitComponent(component, -1)`;
     ComponentState.cs:35-42). So the walk from inside an island or an interactive page stops at that root. It
     never reaches a boundary in the static page or layout that hosted it.
   - Learn: "If the component where the error boundary is placed isn't interactive, the error boundary is only
     capable of activating on the server during static SSR ... but not for an event triggered by user
     interactivity within the component".
   - Learn, for a boundary only in a static `MainLayout`: "The boundary doesn't activate just because a component
     further down the component hierarchy is interactive".
   - During static SSR itself, such a boundary does catch its children's lifecycle exceptions. With no boundary,
     the static renderer rethrows (StaticHtmlRenderer.cs:81-82), and the request reaches the pipeline's exception
     handling.
3. **Work running outside the renderer.**
   - A discarded task, a timer or a loop started from a component runs off the renderer's call stack. Learn says
     such failures "aren't seen by Blazor", and that an unhandled exception there "normally isn't processed by
     Blazor's error handling mechanisms, such as an error boundary".
   - `ComponentBase.DispatchExceptionAsync` brings a caught exception back as that component's exception
     (ComponentBase.cs:226-227; RenderHandle.cs:109-114; Renderer.cs:1147-1148). After that, case 1 or the fatal
     path applies.
   - The revalidation loop is work of this kind, and it catches its own exceptions (AR-C5 in the topic 2 advisor
     record).

*Cancellation, from the same code.* A task that ends in the Canceled state is ignored: it is neither given to a
boundary nor treated as fatal. This holds for events (Renderer.cs:1127-1131) and for lifecycle tasks
(:645-647, :979-983).

*Against the U1 options, by reading the two Learn statements and the root rule.*
- Under option A, a boundary in `MainLayout` is interactive on the interactive pages and static on the excepted
  ones.
- Under options B and C, a boundary has to sit inside each interactive root, the page or the island, to cover it.

*What this changes, and what it does not.*
- R3:434 holds only where the receiving component has no ancestor boundary in the same interactive tree.
- R3:439-440's third option covers event handlers too, provided the boundary sits inside the interactive tree.
- R3:268 and R3:359 hold with the same qualification.
- This record does not choose among U2d's options, and it does not decide which exceptions the invoker catches
  (R3's open question 11). It removes only the premise that a catch-all in the invoker is the only way to keep the
  circuit alive.

**K2. Clock restarts under option A (R3:225 against R3:232).**
- R3:225 says that option A opens a circuit "On every full load of a non-excluded page".
- R3:232 then says that under A the circuit clock restarts "Only on reconnect and resume".
- A reload or a new tab is a full load. Under A it also starts a new circuit, and with it a new clock (AR-C6).
- So AR-K2's worst case applies under all three options.

## 4. Still open

Every other UNVERIFIED item in R3 stays open, for example:
- Radzen inputs in a static form;
- `Assets` and Radzen's script;
- the grid on narrow screens;
- Turkish order under the default collation;
- ICU on the host;
- `UseKestrel`'s bound address.

## Sources

- Radzen.Blazor `v11.2.8`: https://github.com/radzenhq/radzen-blazor/tree/v11.2.8
- dotnet/aspnetcore `v10.0.11`:
  [Renderer.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Components/src/RenderTree/Renderer.cs),
  [ComponentState.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Components/src/Rendering/ComponentState.cs),
  [ComponentBase.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Components/src/ComponentBase.cs),
  [RenderHandle.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Components/src/RenderHandle.cs),
  [ErrorBoundaryBase.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Components/src/ErrorBoundaryBase.cs),
  [ErrorBoundary.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Web/src/Web/ErrorBoundary.cs),
  [StaticHtmlRenderer.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Web/src/HtmlRendering/StaticHtmlRenderer.cs),
  [RemoteRenderer.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Server/src/Circuits/RemoteRenderer.cs),
  [CircuitHost.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Server/src/Circuits/CircuitHost.cs),
  [RevalidatingServerAuthenticationStateProvider.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Server/src/Circuits/RevalidatingServerAuthenticationStateProvider.cs),
  [ServerAuthenticationStateProvider.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Endpoints/src/DependencyInjection/ServerAuthenticationStateProvider.cs),
  [ComponentHub.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Server/src/ComponentHub.cs)
- Learn:
  [Razor component lifecycle](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/lifecycle?view=aspnetcore-10.0),
  [Handle errors in ASP.NET Core Blazor apps](https://learn.microsoft.com/en-us/aspnet/core/blazor/fundamentals/handle-errors?view=aspnetcore-10.0),
  [Synchronization context: handle caught exceptions outside of a Razor component's lifecycle](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/synchronization-context?view=aspnetcore-10.0#handle-caught-exceptions-outside-of-a-razor-components-lifecycle),
  [Set or change the database collation](https://learn.microsoft.com/en-us/sql/relational-databases/collations/set-or-change-the-database-collation?view=sql-server-ver17),
  [Azure SQL modifiable configuration reference](https://learn.microsoft.com/en-us/azure/azure-sql/database/modifiable-configuration-reference?view=azuresql)
