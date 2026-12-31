# ADR-0040: The scope of the website: six screens, and what the API adds for them

Date: 2026-12-29

Status: Accepted

Decided by: Karam

Risks: none (the open points of phase-2-preparation.md; changes the scope of ADR-0033)

## Context

The plan was written before Keycloak and before the API was built. [phase-2-preparation.md](../phase-2-preparation.md) lists nine points where
its five screens and the API do not fit together. Karam decided each of them on 2026-12-29.

## Options considered

They are in the table of [phase-2-preparation.md](../phase-2-preparation.md), next to each point.

## Decision

**Six screens, and no more.** A new screen is a new decision, as before.

| # | Screen | Who | What was decided |
|---|--------|-----|------------------|
| 1 | Sign-in | Everybody | One button that leads to the page of Keycloak, which keeps its default look |
| 2 | Products | Everybody | Starts with a category that is already chosen; the search is above it. There is no list of all products |
| 3 | Create an order | Customer | As in the plan |
| 4 | My orders | Customer | Also pays: a button "pay" for an order that waits, and "try again" after a declined payment |
| 5 | Upload | Admin, Manager | The image of a product. Customers do not see the screen, and ADR-0011 does not change |
| 6 | My details | Customer | **New.** Registers the customer, shows the details and changes them |

- **A customer changes the name, the address and the email.** The API gets a new endpoint for it. The email stays unique among customers.
- **Errors:** the website shows the message of the API, which is already in the language of the user. `ErrorDto` does not change (ADR-0021).
- **Times** are shown as the API sends them, in the time of the server, without converting them. ADR-0004 does not change. The page says that it is
  the time of the server (Karam, 2026-12-31).
- **Signing out** returns to the callback address, which then shows the sign-in screen. The realm file does not change.
- **`Retry-After` is the time that is really left.** The host computes it, because the limiter of ASP.NET Core always reports the whole window.

## Consequences

- The backend preparation (Milestone 2) has one more part than the plan: `Retry-After`.
- **The endpoint that changes a customer is built together with the screen "My details"** (Karam, 2026-12-30). This ADR first put it in
  Milestone 2. The client is generated before that (Milestone 4), so it is generated again with the new operation.
- **The products screen shows the available quantity to everybody** (Karam, 2026-12-30): on hand minus reserved, as a number. The list and
  the search return it as `available`, because the endpoint of the stock is for the staff only. A product without a stock record has 0.
- **The products screen shows the image of a product** (Karam, 2026-12-30), as cards. A product without one shows its first letter.
- **The messages about a product say its name** (Karam, 2026-12-30), not its id: "out of stock", "no price in this currency" and "not available".
  Only a product that does not exist is still named by its id.
- **The items of an order name their product** (Karam, 2026-12-31). The order does not keep the name: the API reads the current one from Catalog
  each time, also for a product that is no longer for sale. After a new name, an old order shows the new one.
- **Paying is built with "My orders", in Milestone 8, part A** (Karam, 2026-12-31). The page of an order that was just placed has the same button.
- **An uploaded file becomes the image of the product at once** (Karam, 2026-12-31), without a second click. When only this last step fails, the
  next click repeats it and does not send the file again. The screen takes PNG, JPEG and GIF; the PDF that the API also allows cannot be an image.
- **"My details" is built in Milestone 7,** with the screen "Create an order" (Karam, 2026-12-30): without details nobody can order. The endpoint is
  `PUT /api/customers/me`.
- **The email of a customer is not verified,** when it is registered or when it is changed, and it is not the email of the account in Keycloak.
  Phase 4 sends notifications to it: that must be decided again there.
- The delivery address is part of each order, so a change of the details does not touch orders that exist.
- The website needs its own text for an answer without a message, and when no answer comes at all. The plan says that messages come from
  the error code; that now holds only for these cases.
- The website cannot tell two errors with the same code apart, for example "out of stock" and "no price in this currency". It shows the text.
- A browser must not read `placedAt` as its own local time. A customer in another time zone sees the time of the server.
- Paying stays simulated: there is no card and no form.
- A new error message of the endpoint needs its text in both languages.
- Tests: each new endpoint and rule in the API with its milestone; in the website the path from registering to a paid order.

## Revisit when

Phase 4 (an order that changes later, and emails to customers), or a screen is missing in use.
