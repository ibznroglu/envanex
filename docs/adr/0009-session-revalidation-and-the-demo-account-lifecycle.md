# 0009 — Session revalidation for the cookie and the circuit, and the demo account's lifecycle

## Context

ADR 0008 left two blockers to PR 7. The first was the session. The auth cookie
carried its user's id, roles and security stamp, and nothing compared them with
the database again. After a deletion, a role change or a new security stamp, a
browser that was already signed in stayed signed in for as long as the
framework's 14-day sliding lifetime kept being renewed. The second was the demo
account. `Demo:Enabled=false` only stopped the seeding: the account, its
password, its refresh tokens and its open sessions went on working.

Both have to be closed before PR 7 puts inventory data behind the cookie. This
ADR records the decisions of PR 7a. It closes the cookie half of the first
blocker, builds the circuit half, and closes the part of the second that does
not depend on how the demo password will be handled.

## Decision

### One verdict for the cookie and the circuit

`SessionVerdictService` decides whether a session goes on. A session is valid
while its user exists, while the user's security stamp and set of roles are the
ones the principal was issued with, and while its absolute lifetime has not
passed. Every other answer ends it. The cookie and the Blazor circuit call the
same method, so the two paths cannot drift apart.

The principal carries two instants as claims, both floored to the second.
`StartedAt` is the sign-in. `ValidatedAt` is the start of the last successful
check, taken before the database is asked. With the end of the check instead, a
change committed just after the read would stay unseen for longer than one
interval. At sign-in, both are the instant before the credential check, for the
same reason.

### The bound: revocation takes effect with a stated delay

The database is not asked on every operation. The delay is the price, and this
ADR states it exactly. Let `I` be `Auth:Session:RevalidationInterval`, `D` be
`Auth:Session:ValidationDeadline`, and R the moment when a deletion, a new
security stamp, a role change or a demo disable is committed.

- **Cookie.** No request that starts at or after `R + I` is served with the
  revoked principal. A request that is due for a check waits for its verdict for
  at most `D`, and is rejected if there is none by then.
- **Circuit.** An open circuit is anonymous by `R + I + D`, however many
  reconnects or new tabs come between. Its clock runs from the principal's
  `ValidatedAt`, not from the moment the circuit opened. The latest moment at
  which a `Valid` may be applied, `ValidatedAt + I + D`, is fixed before the
  read, and nothing moves it.
- **Absolute lifetime.** No session on either path outlives `StartedAt +
  AbsoluteLifetime`. Ending it there needs no database read, and a check that is
  still running does not delay it.

No tolerance is added to these numbers. They hold on one condition: the change
is still in the store when the check reads it. A role that is taken away and
given back in between is not seen. A change that must end every session whatever
follows has to rotate the security stamp.

An access token is outside the bound. Once issued, it stays valid until its
`exp`, `Jwt:AccessTokenMinutes` after issue (15 today, with no clock skew). That
is a limit, not a revocation.

### The values are a starting configuration (2026-11-13)

| `Auth:Session` | Value | Meaning |
| --- | --- | --- |
| `RevalidationInterval` | 15 minutes | How long after its last validation a session is checked again, on both paths. |
| `ValidationDeadline` | 15 seconds | The time within which a reliable verdict must have been applied. |
| `IdleTimeout` | 8 hours | How long a cookie lives after its last renewal. It does not measure user inactivity, and it does not bound an open circuit. |
| `AbsoluteLifetime` | 12 hours | How long after the sign-in a session ends, whatever its checks say. |

With these values, no cookie request that starts 15 minutes or more after a
revocation is served with the revoked principal, and a circuit is signed out by
15 minutes and 15 seconds after it.

They are the starting configuration of PR 7's demo, not values for a pilot. The
interval is short to keep the revocation window short. Its cost is a check every
15 minutes per open circuit instead of every 30, and more occasions on which a
transient database error ends a session. That cost is not measured yet and is to
be measured on the real host. The deadline is to be tested against those
measurements, and it is not lengthened to make up for weak infrastructure. The
two lifetimes are a starting balance between few repeated sign-ins and a firm
upper bound, not a universal standard. Any later loosening of these values is a
separate human decision based on measurement.

### Fail closed, with no tolerance

| During a check | Cookie | Circuit |
| --- | --- | --- |
| The store fails, for a transient or any other reason | Rejected | Signed out |
| The store does not answer before the deadline | Rejected | Signed out |
| The check itself throws, for example because its log record cannot be written | The request fails with an error | Signed out |
| The request is aborted, or the circuit's state is replaced or closed | The cancellation is passed on; the cookie is not rejected | The check ends quietly and changes nothing |

Access is lost early, never late. If a missing answer counted as "still valid",
every outage would become a time in which no revocation is visible. The price is
that even a short database error signs people out.

### A role change needs a new sign-in

A role that is added ends the session just as a role that is removed does. The
principal is never rebuilt in place, so what a session may do does not change
while it is open. The price is that a user who has just been given a role has to
sign in again.

### A lockout ends no session (2026-10-23)

This revises ADR 0008, which asked for "effective lockout/deletion handling for
live sessions". Deletion stays, lockout goes. A lockout is caused by failed
attempts, and whoever makes them holds no session. If it ended open sessions,
anyone who knows an email address could sign its owner out again and again, and
nothing would be protected.

The ways of taking access away are therefore different things:

| Mechanism | New sign-in | Cookie and circuit | Refresh tokens |
| --- | --- | --- | --- |
| Lockout after failed sign-ins | Refused while it lasts | Not ended | Keep rotating |
| Administrative lock: the same `LockoutEnd` column, set by hand | Refused | Not ended | Keep rotating |
| New security stamp | Allowed | End within the bound | Keep rotating until they are revoked separately |
| Deletion, and with it the demo disable | Refused | End within the bound | Deleted with the user |

None of them reaches an access token before its `exp`. There is no "disabled"
state and no "sign out everywhere" today. The feature that first needs a
disabled state has to check it at both sign-in doors, at the refresh and in the
session verdict. Signing a user out everywhere takes a new security stamp and
revoked refresh tokens together.

### The cookie: a custom `OnValidatePrincipal`

Every request with the cookie first gets a check that needs no database: the
session claims can be read, and the absolute lifetime has not passed. Once the
interval has passed as well, the request asks the store. A `Valid` rewrites the
cookie with the new `ValidatedAt` and restarts the idle timeout. Any other
verdict rejects the principal and clears the cookie.

Identity's `SecurityStampValidator` does not fit this host. It needs
`SignInManager`, which is not registered here. When it rejects a cookie, it also
signs out of schemes that this host does not have, and that throws. When it
accepts one, it rebuilds the principal and so refreshes the roles in place. It
has no deadline, and it does nothing for the circuit.

### The circuit: one write point

A circuit lives on one long connection, so the cookie is checked only by the
HTTP requests that open it. `RevalidatingIdentityAuthenticationStateProvider`
therefore runs the same check on its own clock.

It no longer derives from the framework's
`RevalidatingServerAuthenticationStateProvider`. That class starts its interval
again whenever a state is set, so the cookie's window and the circuit's would
add up. It also signs out without asking whether a newer state has arrived
since the check began.

Every write goes through one method under one lock: the states that static
rendering and the circuit host set, the verdicts of the provider's own check,
and a sign-out when that check throws. Each published state gets the next
generation number. A verdict counts only while the generation it was computed
for is the current one and the provider is not disposed, and a `Valid` that
comes at or after its latest moment signs the circuit out. So a late answer can
neither sign out a newer state nor keep an older one alive. A state whose task
has not completed when it is set is published as anonymous, so no state can
grant access later.

Subscribers are told after the lock is released, in the order of the
generations. They never get an older state after a newer one. They can miss a
state, and a subscriber that comes after one that throws can miss the newest. A
security decision therefore asks the provider for the current state and never
uses one that it kept from a notification.

### The demo account is marked, deleted when disabled, and never locked out

**Marked.** The demo account is the one that carries the claim
`envanex:demo_account`, not the one at `Demo:Email`. An address in the
configuration can be wrong, and with the address alone a wrong one would adopt
or delete another user's account. An enabled boot that finds an unmarked account
at that address changes nothing and does not start. A disabled boot never reads
the address. A marked account that an earlier address left behind is found by
its claim and deleted. No code path adopts or deletes an unmarked account.

**Deleted.** `Demo:Enabled=false` deletes every marked account. Locking it would
have closed the sign-in doors only. The refresh and the session check do not
read a lockout, so old refresh tokens and open sessions would have gone on, and
lockout is off for this account in any case. After a deletion, every door gives
the answer it already gives for an unknown user, the refresh tokens go with the
user, and cookies and circuits end within the bound. No new column and no new
check is needed.

**Never locked out.** The password is shared, so a lockout protects nothing on
this account, and with it anyone could shut everybody else out with five wrong
passwords.

All changes that one boot makes to these accounts are one transaction. A boot
that fails halfway leaves them as they were, and the next one starts again.

### A deletion while the site is serving

A new process can delete the account while the old one still answers requests.

- A sign-in that loses its own write to the deletion, or to any other change of
  the same row, answers "invalid credentials" at both doors.
- Issuing a token for a user who no longer exists answers the same 401. It used
  to be a 500.
- The form door can still issue a cookie to a user who is deleted right after
  the credential check. This is accepted. The cookie's `ValidatedAt` is the
  instant before that check, so it ends within the same bound as every other
  session.
- The disabling boot can lose as well. A sign-in attempt that writes to the
  account between the boot's read and its delete makes the whole boot fail, and
  the account stays usable until a boot succeeds.

## Alternatives

The framework's two classes and the demo account's `LockoutEnd` and address are
argued above. The others were:

| Alternative | Reason for rejection |
| --- | --- |
| Ask the database on every operation | One more query per operation, to catch a change that is rare. A stated bound was chosen instead. |
| Rebuild the principal when its roles change | A session's permissions would change while it is open, and the cookie and the circuit would each need their own way to do it. |
| Disable the demo with a random password, a new security stamp and revoked refresh tokens | Needs a revocation by user that does not exist. A sign-in that is already past its credential check could still add a refresh token afterwards, and the data would not show that the account is disabled. |
| Disable the demo with a new column | Needs a migration and a new check at both doors, at the refresh and in the session verdict. |

## Consequences

### What it gives and what it costs

A deletion, a new security stamp, a role change or a demo disable now reaches
signed-in browsers within a stated time. The cookie half is tested end to end.
The circuit half is tested on the provider with a fake clock only, because no
interactive component exists yet. Its live proof belongs to PR 7b, and the
roadmap keeps it a blocker on the deploy.

- One query per cookie request that is due, and one per open circuit and
  interval. Requests that run in parallel with the same due cookie each ask, and
  a request that is run again for an error page asks twice.
- A database that fails or answers too late signs people out. A free database
  that pauses takes about a minute to resume, by the research for this PR, and
  that is longer than the deadline.
- The provider is now our own concurrent code. Its tests and mutation proofs are
  part of its price.
- A disable leaves no history, and enabling the demo again creates a new account
  with a new id.
- A developer database that an older build seeded holds an unmarked demo
  account. An enabled boot refuses it with `DemoAccount.NotMarked` until it is
  removed by hand.

### Accepted or still open

- **A failed disable leaves the demo usable.** PR 7c checks on the real host
  that a disable succeeded.
- **Rare errors while a deletion runs.** A refresh that races the deletion may
  answer 500. By reading, a sign-in, a refresh or a logout can also deadlock
  with it. The request that loses answers 500, and a boot that loses fails as a
  whole. No access is extended. Both belong to PR 7c, with its retry strategy.
- **Two boots at once.** The loser rolls back and fails, and the next boot
  converges. Two enabled boots with different `Demo:Email` values can both
  succeed; two demo accounts then exist until the next boot, which keeps at most
  one. This is accepted while production is a single instance, and PR 7c decides
  it with its restart model.
- **The demo password is not decided** (OQ-1 of the PR 7a plan). ADR 0008
  assumes that it is public. The decisions here hold whether it is published,
  kept secret or removed, because the account is shared in every case. When it
  is decided, that premise is confirmed or changed, and with it whether an
  enabled boot may change an existing account's password.

This ADR approves no deploy.
