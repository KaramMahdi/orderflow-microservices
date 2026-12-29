# ADR-0027: Rules of orders and customers that the plan left open

Date: 2026-12-24

Status: Accepted

Decided by: Karam

Risks: none (gaps found while building; written down in Milestone 17)

## Context

ADR-0001 decides the life of an order. While the model and the services were built, smaller questions came up that no
document answered.

## Options considered

- Adding items to an order: only when it is placed, while it is Placed, or until it is paid.
- The number of items: a maximum, or none.
- Cancelling by hand: nobody, the customer, or the customer and the administration.
- The link of a customer with the user of Identity: the user id on the customer, or no link for now.
- The amount of a payment: read from the order and checked again against what the provider collected, or only the
  second check.

## Decision

- **Items are given when the order is placed (2026-11-27).** They are never added or removed later.
- **An order has no maximum number of items (2026-12-25).**
- **Nobody cancels an order by hand for now (2026-12-24).** Only an expired reservation cancels one (ADR-0001).
- **The customer sees when the order was placed as `PlacedAt` (2026-12-24).** It is read from `CreationTime`. The
  customer sees no audit column.
- **A customer keeps the id of the user (`UserId`), one customer per user (2026-11-27),** and has a name, an email
  and an address (the name: 2026-12-24). The customer can change these three (Karam, 2026-12-29,
  [ADR-0040](ADR-0040-scope-of-the-website.md); built in Phase 2).
- **The amount of a payment is always the total of its order (2026-11-28).** `PaymentManager` reads it through
  `IOrderTotalReader`; no caller passes an amount. The amount that the provider collected must equal it.

## Consequences

- A user who has not registered as a customer cannot order: 404 (`Customers.UserNotRegistered`).
- An order that nobody pays holds its stock until the job releases it: 15 to 20 minutes.
- From Phase 5 the total comes from another service (R-016, R-017).

## Revisit when

Customers ask to cancel an order, or a very large order becomes a problem (measured in Phase 8).
