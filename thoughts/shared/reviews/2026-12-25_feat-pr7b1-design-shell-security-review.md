Verdict: SECURITY_CLEAR
Reviewer: /security-review
Scope: whole branch
Range: ff77d2a395017e3e5e2237e2ed6bcd22b317d263..633a0f1ed40008fd54c0d88c2d0f3db9c8e82f36
Head: 633a0f1ed40008fd54c0d88c2d0f3db9c8e82f36

# Security Review: feat/pr7b1-design-shell

Range `ff77d2a395017e3e5e2237e2ed6bcd22b317d263..633a0f1ed40008fd54c0d88c2d0f3db9c8e82f36`.

**No HIGH or MEDIUM vulnerabilities found.** The review produced no candidate findings, so the false-positive filtering step had nothing to check. Everything below comes from reading code; the app was not run.

## What was examined, and why it was cleared

- **Page access:** no route or authorization attribute changed. `Login.razor:7`, `Error.razor:5` and `NotFound.razor:6` stay `[AllowAnonymous]`, `SignOut.razor:5` stays `[Authorize]`, and `Home.razor:5` keeps the `CanRead` policy. `Program.cs`, `Authentication/` and `Extensions/` are not in the diff.
- **Skip link (`MainLayout.razor:17,81`):** the href contains the request's own path, but always starts with `./`. Paths such as `javascript:...` or `//evil.example` therefore stay same-origin paths, and Razor encodes the attribute.
- **Shell sign-out form (`AccountActions.razor:19-30`):** a POST to a fixed same-origin action with an antiforgery token. The handler is still the one in `SignOut.razor:37`, behind `[Authorize]` and `UseAntiforgery`. A GET signs nobody out. `/api/*` never reads the cookie, so the form adds no CSRF route to the API.
- **Login redirect (`Login.razor:89-92`):** GET only, with the constant target `/`. No `ReturnUrl` is read, so it is not an open redirect. The POST path still checks the credentials, the antiforgery token and the login rate limit.
- **Login notice (`Login.razor:36-45,75`):** the query value is only compared with a constant and never rendered, so there is no reflected XSS. A crafted link can show the fixed signed-out text to an anonymous visitor, with no security effect.
- **Login errors (`Login.razor:107-116`):** unchanged. Every credential failure gives the same message, and the password is cleared before the form is rendered again.
- **Demo badge and email (`DemoBadge.razor:6`, `AccountActions.razor:17`):** display only, Razor-encoded, and shown only to the signed-in user. No authorization decision depends on the badge.
- **Error page (`Error.razor:11-14`):** shows only the trace or request id, and no exception detail.
- **Scripts, styles and fonts:** no `MarkupString`, `AddMarkupContent`, `innerHTML` or external URL was found. `app.js` only closes the menu. The only `url()` values in the stylesheets are the app's own two font files.
- **Secrets:** a pattern search of this PR's documents found no credentials. The passwords in the diff are constants in test files.

## Not checked

- Runtime behaviour: response headers, `Set-Cookie` values and rendered HTML were not observed.
- The contents and origin of the binary files: `favicon.png` and the two `.woff2` fonts.
- The 44 deleted Bootstrap files, apart from their names. `App.razor` no longer references Bootstrap.
- The documents, beyond the credential search, and the stylesheets, beyond the search for external loads.
