# ADR-0024: Order number format: ORD, the year and a six-digit number

Date: 2026-12-24

Status: Accepted

Decided by: Karam

Risks: none (the question was deferred in Milestone 3)

## Context

An order has a business number that people read, next to its Guid id (ADR-0010). It is unique, also across
deleted orders (ADR-0005). The domain asks `IOrderNumberGenerator` for it; the format was not decided.

## Options considered

- A. The year and a sequential number: `ORD-2026-000123`. Easy to read, sort and search. It shows customers how
  many orders there are, and it needs a counter in the database.
- B. A random code: `ORD-7K3F9Q2M`. It hides the number of orders and needs no counter, but it is harder to read
  and says nothing about the order of creation.

## Decision

Option chosen: **A.** `ORD-{year}-{number}`: the prefix `ORD`, the four-digit year, and the number padded with
zeros to six digits. The number starts again at 1 every year: `ORD-2027-000001` follows the last order of 2026.

Gaps are allowed: a number is lost when saving its order fails. The counter of the year is increased on its own,
before the order is saved, so concurrent orders do not wait for each other. The other option, increasing it in
the transaction of the order, has no gaps but makes them wait.

## Consequences

- 15 characters, inside `OrderConstants.OrderNumberMaxLength` (32).
- The database keeps one counter per year. The first order of a year creates it, also when two orders arrive at once.
- The year is the server's local year (ADR-0004), read through `TimeProvider`.
- A missing number is not an error, and the numbers do not count the orders.
- The text sorts in creation order, which the keyset export needs, only while the number fits in six digits.
- The number can be guessed, so it is never a proof of access: reading an order always checks its owner.
- The unique index `UX_Orders_OrderNumber` is the safety net for two orders created at the same time.

## Revisit when

A year gets close to 999,999 orders, or the number of orders must be hidden from customers.
