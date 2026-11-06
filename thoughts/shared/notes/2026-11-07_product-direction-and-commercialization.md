# Product direction and commercialization

- **Date:** 2026-11-07
- **Set by:** the project owner. Recorded at his request; the wording is the advisor's.
- **Status:** direction only. This note approves no hosting, no account or resource creation, no purchase
  and no deploy. It changes neither PR 7 nor `docs/roadmap.md`. Where an existing document disagrees with
  it, section 9 lists the disagreement and leaves it open.
- **Read with:** `docs/roadmap.md` (Scope, and the deferred table).

## 1. Direction

- Envanex is developed as a strong portfolio project and as a product that may earn revenue later.
- The first commercial target is a controlled pilot at a single company whose needs fit the project's
  scope.
- How Envanex would serve more than one company is planned after the pilot, from what the pilot shows.
  No multi-tenant architecture is added now.

## 2. Positioning

- The first positioning is a clear stock and inventory solution.
- Envanex makes no claim to be a complete ERP that suits every company.

## 3. Scope

- PR 7 and the current roadmap stay as they are.
- Purchasing, sales, invoicing, and desktop or offline use are not added automatically. Adding any of them
  needs its own decision.

## 4. How the product is validated

Progress goes through:
- conversations with potential customers;
- a narrowly scoped pilot;
- a concrete benefit, shown in that pilot;
- a validated willingness to pay.

## 5. To evaluate before any commercial use

None of these is answered here. Each is evaluated before a company uses Envanex for its own work.

| Area | Questions the evaluation answers |
|---|---|
| Data security and separation | Who can reach the data, and how? How is a customer's data kept apart from the public demo and from anyone else? |
| Backup and rollback | How much data loss and downtime is acceptable? How is a restore tested? How is a release or a migration rolled back? |
| Data migration | How does a company's existing stock data come in, and how is its data handed back when the use ends? |
| Updates | How and when do releases reach a customer, with what notice? How do schema changes meet live data? |
| Support | Who answers, through which channel, at what times, and how quickly? |
| Licence obligations | Which third-party licences, which licence for the repository itself, and which contractual and legal duties apply? |

## 6. What quality means

Quality means design, usability, correctness, security and maintainability. Unnecessary complexity and
unlimited per-customer customisation are not goals.

## 7. Public demo and customer pilot

- The public demo and a real customer pilot have separate acceptance conditions.
- App Service F1 with Azure SQL Basic may be a candidate to measure for the first public demo. It is not
  accepted as the operational infrastructure for a real company's pilot.
- SQL Basic does not remove F1's quota and stop risks.

## 8. Budget

- Today's monthly budget cap is 1,000 TL in total: the application and the database, with taxes and
  mandatory extra costs included.
- Filling the cap is not a goal. The lower-cost option that meets the need is preferred.
- Expected future income is not counted in today's budget.
- Moving to a plan above the budget is not approved automatically.
- This note approves no hosting and no resource creation.

## 9. Existing documents that disagree or need a later look

Facts only; nothing was changed.

- `docs/roadmap.md:16` says: "Envanex is a portfolio project, not a commercial product." That sentence no
  longer matches section 1. Whether and when it changes is open.
- `docs/roadmap.md:10` and `CLAUDE.md:7` describe "an inventory ERP core". That is not a full-ERP claim,
  but whether the wording should follow section 2 is open.
- `README.md:3` still describes a "Modular ERP core" covering "inventory, purchasing and sales".
  `docs/roadmap.md:193` already tracks this and closes it in PR 7; section 2 points the same way.
- The repository is public under the MIT licence (`LICENSE`; `README.md:57-59`). This is an input to the
  licence evaluation in section 5.

## 10. Open questions

Not decided here:
- What the customer conversations must establish, and how a pilot company is chosen.
- The pilot's scope and its written success criteria, agreed before it starts.
- What counts as a validated willingness to pay.
- The public demo's acceptance conditions, and separately the pilot's.
- How the pilot's data stays separate from the public demo and its demo account, with no multi-tenant
  design.
- Which legal duties apply to the pilot's data, for example personal data law (KVKK) for its users'
  accounts.
- How Envanex would serve more than one company (after the pilot).
