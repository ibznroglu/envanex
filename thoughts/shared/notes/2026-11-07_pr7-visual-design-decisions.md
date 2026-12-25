# PR 7 visual design decisions

- **Date:** 2026-11-07
- **Status:** decided by the project owner. This note records the visual
  direction only. It approves neither the security implementation of the
  one-click demo sign-in, nor a hosting choice, nor any performance threshold.
- **Superseded in part:** on 2026-12-25, by `2026-12-25_visual-identity.md`. Its
  table "What it replaces" goes through this note part by part.
- **Source:** the design canvas "Envanex tasarim yonleri" (a private claude.ai
  artifact, version 24) and its 14-page PDF export, reviewed by the owner and an
  independent reviewer. The canvas is for visual evaluation only: it is not
  production code, not a Radzen integration and not a WCAG audit. Copy in the
  drawings is draft, except text taken from the app (Login.razor,
  TurkishErrorMessages.cs:16, Program.cs:90-91).
- **R3:** `thoughts/shared/research/2026-11-05_pr7-ui-and-data-architecture.md`

## Decisions

1. Direction B as drawn: a light navigation panel, a warm light page
   background, petrol green as the primary colour, Roboto, and the drawn table
   density. No third design mixing A and B, and no further PDF round.
2. The base theme is Radzen's free Material theme (R3 question 51).
3. The login card offers the demo as a one-click form (state 5 of the drawn
   login card); the page shows no demo credentials. This answers the
   presentation half of R3 question 40; how the password is handled stays open.
4. The demo state is an amber badge in the header and an amber, dismissible
   notice on first arrival. It is presented as information, never as a warning
   or an error.
5. After sign-in the user lands on Products. PR 7 has no separate overview page.
6. PR 7 ships the light theme only; a dark theme is out of scope (R3 question 55).

## Direction B values

| Role | Value |
|---|---|
| Page background | #F6F4F0 |
| Surfaces: cards, table, navigation panel | #FFFFFF |
| Border / input border | #E9E5DF / #8C847A |
| Text / title / secondary text | #2E2A26 / #1D1A17 / #5A534B |
| Table header background | #FAF8F5 |
| Primary / hover / pressed | #0E6B63 / #0B5751 / #084540 |
| Selected navigation item | #0B5751 on #E2F0EE |
| Success ("active" badge) | #256A2A on #E7F3E8 |
| Danger | #9C2219 on #FBE9E7, border #C8372C |
| Warning (the 429 page) | #7A4A00 on #FFF2DE, border #B87300 |
| Demo badge and notice | #7A4A00 on #FFF2DE, no border, information icon |
| Focus ring | 2 px #0E6B63, 2 px offset |
| Radius | 10 px controls, 16 px cards, pill badges and navigation items |
| Type | Roboto; body 16 px / 1.5; table text 14 px |
| Table rows | 48 px on desktop, 44 px on mobile |

Contrast was computed with the WCAG 2.x formula for the pairs listed on the
token board and for every text/background pair on the drawn boards. Every text
pair reaches 4.5:1; the lowest is 5.79:1 (#256A2A on #E7F3E8). This describes
the drawings, not the application.

## Constraints on the implementation

- The demo has its own semantic token, separate from the warning token even
  while the values match. It uses an information icon, no alert role and no
  Radzen warning style, so demo and warning can diverge later.
- Adaptations of the Material theme stay few and live in one stylesheet. The
  drawings need these three, checked against the Radzen.Blazor 11.2.8 source:
  - sentence-case button text without letter spacing: Material compiles
    uppercase and letter spacing into its button rules (material.scss:301-311,
    components/blazor/_button.scss:266);
  - flat buttons: Material buttons use var(--rz-shadow-1) (material.scss:294);
  - 48 px table rows: Material's default cell padding is 0.625rem 1rem
    (material.scss:1030); the cells read --rz-grid-cell-padding
    (components/blazor/_grid.scss:343), which is where it is set.
  Colours, radius, fonts and the focus outline go through --rz-* variables where
  one exists. Any further adaptation is a plan decision.
- No dark variant is loaded and nothing switches on prefers-color-scheme.

## Application acceptance checks

- At 360 px the product table's horizontal scroll is noticeable, and the frozen
  Code column leaves usable room for the other columns.
- RadzenDataGrid's real behaviour (frozen column, scrolling, pager, touch)
  matches the drawing, or the difference is recorded and decided.
- Contrast and focus visibility are measured on the implemented pages, including
  states the drawings do not show (hover, disabled, Radzen internals).

## Open, not decided here

- How the demo password is handled for the one-click form, including whether it
  is still published anywhere (README, REST API). ADR 0008 and the roadmap's
  demo-lockout known gap assume a public password.
- Login-card states not drawn: antiforgery failure, already signed in, signed
  out or session ended, demo disabled (the offer is absent) and a request in
  flight (R3 questions 37-39 and U8).
- The 429 page's duration line (R3 question 36).
- Token route (--rz-* overrides or a theme file, R3 question 52), one breakpoint
  scale (question 53; the drawings assume Radzen's), RadzenLayout and
  RadzenSidebar or plain CSS for the shell (question 54), and Bootstrap
  (question 30).
- Seed catalogue content.

## Hosting measurement: carried to planning, not approved

Hosting and every number below are proposals.

- A usable login form and LCP are different measurements. 2.5 s is the proposed
  project target for a usable login form.
- Sign-in ends when the shell is usable, not when it is drawn. The plan defines
  the observable signal for "usable".
- The first grid load is measured separately, and the total from submitting the
  sign-in to a usable product list is recorded as well.
- Thirty minutes without requests does not prove a cold start. Every cold run
  records the evidence of a fresh start and the browser cache state.
- Ten warm and five cold runs are an initial assessment; p75 and the maximum
  describe that sample only. No cold-start figure is presented as a
  good-experience target.
