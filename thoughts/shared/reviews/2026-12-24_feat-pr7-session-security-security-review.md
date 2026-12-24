Verdict: SECURITY_CLEAR
Reviewer: /security-review
Scope: whole branch
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..d6159090e4852a3ac903059c82961063241245bd
Head: d6159090e4852a3ac903059c82961063241245bd

# Security Review: feat/pr7-session-security

Range `1286ea1116a7f0b9d6a29229308989300f8e49dd..d6159090e4852a3ac903059c82961063241245bd`. Reviewed: `src/` and `Directory.Packages.props`. Excluded: `tests/` and the records under `docs/` and `thoughts/`.

**No vulnerabilities found at confidence 8 or above.** The review produced no candidate findings, so the false-positive filtering step had nothing to check.

## Areas examined, and why nothing was reported

- **Cookie session check (`SessionCookieValidator`, `OnValidatePrincipal`).** It fails closed.
  - Every verdict other than Valid rejects the principal and calls `SignOutAsync`, so no sliding renewal is written. A Valid that arrives after `ApplyBefore` is rejected too.
  - A fault inside the check fails the request instead of accepting the cookie.
  - A client cannot forge the session-time claims, because they sit inside the Data Protection-protected ticket.
  - Cookies issued before this PR carry no session times. They read as `PrincipalUnreadable` and are rejected.
- **Session claim parsing (`SessionTimes`, `SessionPrincipal`).**
  - Each claim must appear exactly once, as an in-range `Integer64`, with `ValidatedAt` not before `StartedAt`.
  - Future instants, duplicate claims and claims that do not parse all count as unreadable.
  - Renewal keeps `StartedAt`, so the absolute cap cannot be pushed out.
- **`SessionVerdictService` classification.**
  - The stamp is compared ordinally, and a null stamp in the store counts as a mismatch. Role sets must match in both directions. A missing user gives `UserMissing`.
  - Store errors and timeouts become `StoreFailed` or `DeadlineExceeded`, and both end the session.
  - Only the caller's own cancellation propagates. On the cookie path it aborts the request without accepting the cookie.
- **`SessionStateReader`.** It is a parameterized LINQ query keyed by the user Guid from the protected ticket. It runs no raw SQL, so there is no injection surface.
- **Circuit provider (`RevalidatingIdentityAuthenticationStateProvider`).**
  - A state task that is pending, faulted or cancelled is published as anonymous. The local lifetime check runs on every set.
  - A late or superseded verdict is discarded by the generation compare, and a check that throws signs the circuit out.
  - No path leaves an authenticated principal past its cap or after a non-Valid verdict.
- **Demo account lifecycle (`DemoAccountSeeder`, `DemoAccountMarker`).**
  - The seeder deletes only accounts that carry the marker claim, and it refuses to adopt an unmarked account at `Demo:Email`.
  - The seeder is the only code under `src/` that writes user claims. No authorization decision reads the marker claim, so carrying it grants nothing.
  - Lockout being off for this account is an accepted design decision.
- **Sign-in and tokens (`IdentityService`, `RefreshTokenService`, `CookieSignInService`).**
  - If `ResetAccessFailedCountAsync` fails, the sign-in now answers `InvalidCredentials`, which is stricter than before.
  - A refresh-token insert for a user who was deleted (SQL error 547) answers `InvalidCredentials` and clears the change tracker.
  - A cookie issued to a user deleted right after the credential check is accepted design, bounded by the revalidation interval.
- **Configuration (`EnvanexSessionOptions`, `EnvanexSessionOptionsGuard`, `JwtAuthenticationExtensions`).**
  - The options are bound once and guarded: every span is positive, the deadline is shorter than the interval, the interval is no longer than the idle timeout, and the idle timeout is no longer than the absolute lifetime.
  - The cookie's HttpOnly and Secure settings, and the JWT validation parameters, are unchanged.
- **Logging.** The new events (2004, 3001–3003, 3101, 3201–3205) carry only the user Guid and enum values. They log no email, password, security stamp, cookie or token.
- **`Directory.Packages.props`, `Envanex.Infrastructure.csproj`, `appsettings.json`.**
  - The package changes are version bumps and overrides for known advisories.
  - `appsettings.json` gains only non-secret session timings, and the demo password still ships empty.
