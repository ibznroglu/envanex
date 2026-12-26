# 0010 — Interactive pages, and the call from a circuit

## Context

Until PR 7b2 every page of Envanex was rendered once per request. The product
list is the first page that a user works in, so it is the first that runs in a
Blazor circuit: a connection that stays open for hours, with the components and
their state on the server.

That changes two things that the earlier decisions rest on.

- **Authorization.** ADR 0008 puts a policy on every endpoint, with a fallback
  behind it. A circuit makes one request, at its start. Every click after that
  reaches a component, and no endpoint answers it.
- **The dependency scope.** A request has a scope that ends with it. A circuit's
  scope lives as long as the circuit, and with it everything that is registered
  as scoped, a `DbContext` among them.

ADR 0009 already ends a circuit's session when its user is deleted, changed or
disabled. What a component may do before and after that moment was left to its
first caller.

## Decision

### The app is interactive, and four pages are not

The router runs in the circuit (InteractiveServer, with prerendering), so a step
from one page to another is no request, and the state that belongs to several
pages has a place to live. A page leaves the circuit by naming itself:
`[ExcludeFromInteractiveRouting]`. Four do. `Login` and `SignOut` answer a
request with a cookie, which a circuit cannot send. `NotFound` and `Error` must
not need a connection to say what went wrong.

Inside the circuit `AuthorizeRouteView` asks for the page's policy on every
navigation, and again whenever the circuit's user changes. The fallback policy
does not stand behind it: a page without a policy of its own would be open to
anyone who holds a circuit. A test therefore demands a named policy from every
page that has not left the circuit.

### One way from a component to a use case

A component that wants something from the Application layer asks
`UseCaseInvoker`. It is given no handler, no repository, no `DbContext` and no
service provider, and a test reads that from the assembly. The invoker

1. asks the circuit's `AuthenticationStateProvider` who the user is at this
   moment, never a state that a component has kept, and checks the policy;
2. runs the handler in a dependency scope that begins and ends with the call;
3. waits for it for at most 15 seconds, and passes on the caller's own
   cancellation when its component goes away or asks something newer;
4. says how it ended: succeeded, failed, signed out, forbidden or unavailable.

A database fault and a passed deadline end as "unavailable", because they are
expected now and then and a page has a sentence for them. Every other exception
is a bug. It goes to the caller and ends the circuit, where everybody sees it. In
a call that nobody waits for any more, it goes into the log.

`ReadAsync` checks `CanRead`, and the policy is no parameter of it. A write path
will check `CanWrite` in a method of its own, with the first page that writes.

### The address is a list's state

What a list shows, its search, its filters, its order and its page, stands in
its address and nowhere else. A click changes the address, and the list reads
what the address asks for. So a list can be reloaded, sent to a colleague and
returned to from a product, and the browser's back button undoes one step at a
time. Anyone can write an address, so a value that makes no sense is read as not
said.

The browser reports a new address a round trip after it was asked for. A step
goes on from the address that was asked for last, so two quick steps add up.

Radzen's grid raises `LoadData` whenever anything about it changes, its own
parameters included. It is therefore not what loads the data here: the grid
reports a click, the click becomes an address, and the server sorts and pages.

### The first HTML holds the data

A page reads its first data while its HTML is made, and the circuit takes it over
from there instead of asking again. The page can be read before its connection
stands, and by a browser without JavaScript. What a reader does in that time goes
over to the circuit too: the focus, a typed search and a chosen filter.

## Alternatives

- **One interactive component on a static page.** Smaller at first sight. Every
  step between the list and a product would be a full request, the list would
  lose its place each time, and a session that ends would have no router to take
  the page away. It would come back as soon as a second page shares state with
  the first.
- **The circuit's own scope for every call.** The first two calls at once would
  meet in one `DbContext`, which allows no two operations at a time, and what it
  has read once it would keep for hours.
- **A policy check in each component.** Correct on the day it is written. The
  tenth component forgets it, and nothing would notice.
- **Reading through the REST datasource.** It would send an authenticated server
  to itself over HTTP, and `/api/*` takes a bearer token by ADR 0008, which the
  browser does not have.
- **An error boundary around the page.** It would show a friendly box in place of
  a bug and keep the circuit alive in a state that nobody has thought of.

## Consequences

- Each open page holds a circuit and its memory on the server. How many the free
  tier carries is measured in PR 7c.
- One authorization check and one dependency scope per call. The check reads
  claims and asks no database.
- A call that is given up, at its deadline or because its component has gone or
  asks something newer, runs on until its query ends, in a scope of its own. A bug
  in it is logged. A fault of the database is not, because a query that was
  stopped may end with one.
- A page that is added later has three things to do: name a policy, ask through
  the invoker, and keep its state in its address if it is a list. Two of them are
  tested for all pages at once.
- The live proof that ADR 0009 left open exists now: `LiveCircuitTests` ends the
  session of an open page in a real browser, in five ways, and after a dropped
  connection, a reload and a new tab.

This ADR approves no deploy.
