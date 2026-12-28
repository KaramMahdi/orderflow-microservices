# ADR-0001: Stock reservation with StockMovements and a Reserved counter

Date: 2026-11-24

Status: Accepted

Decided by: Karam

Risks: R-001, R-001b

## Context

A product has 1 unit in stock and two customers order it in the same second. With read-then-write
code both orders read the stock before either writes it, and both are confirmed: two orders, one
unit. Isolation levels alone do not solve it. The reservation model itself (R-001b) also needs to be
atomic, and an order with several products must reserve all of them or none.

## Options considered

R-001 (how to stop overselling):

- A. Atomic conditional update: one statement decreases stock only where it is enough, then checks the rows affected.
- B. Optimistic concurrency with a rowversion: a concurrent change throws, then retry or reject.
- C. Pessimistic lock (UPDLOCK, ROWLOCK) inside a transaction.
- D. Stock reservation for N minutes: confirm on payment, release on expiry. Still needs A, B or C.
- E. One queue per product through RabbitMQ (single active consumer).
- F. Distributed lock in Redis. Not safe alone.
- G. CHECK constraint (stock >= 0) as a last line of defense.

R-001b (how the reservation is protected): A. a Reserved counter updated by one conditional
statement; B. a rowversion with retry; C. a row lock.

## Decision

Option chosen: **R-001 D, made atomic by R-001b A.**

- Placing an order adds a `StockMovement` with status **Reserved** (quantity, order id).
- Payment completed: the movement becomes **Completed** (the stock really leaves).
- Not paid: a Hangfire job runs every 5 minutes and marks the movements still Reserved after
  15 minutes as **Failed** (the reservation is released). Both values come from Options, so a
  reservation really lives between 15 and 20 minutes.
- `StockItem` has a `Reserved` counter. Creating a reservation is one conditional update: increase
  `Reserved` by the quantity only if `OnHand - Reserved` is enough. The Reserved movement is
  added in the same transaction. If the update touches no row, the stock is not enough
  (`ErrorException` with `ErrorCode.Conflict`).
- The counter and the movements change together: a new Reserved movement adds to the counter;
  Completed lowers both `OnHand` and `Reserved`; Failed lowers `Reserved`.
- Available quantity = `OnHand - Reserved`. Reserved movements count as taken, Failed ones do not.
- An order with several products reserves them all in one transaction, in `ProductId` order. If one
  product fails, everything rolls back.
- Completing a movement updates only rows that are still Reserved.

CHECK constraint (R-001 option G, decided by Karam on 2026-11-24, confirmed on 2026-12-26): **added.**

- `StockItems` has `CHECK (Reserved >= 0 AND Reserved <= OnHand)`. This also guarantees
  `OnHand >= 0`.
- It is a last safety net. The domain still enforces the StockItem invariant first ("Reserved never
  above on hand"): lowering `OnHand` below `Reserved` throws an `ErrorException` before saving.
- It is defined in Fluent API (`ToTable(t => t.HasCheckConstraint(...))`), its name lives in a
  constants class, and it flows into the migration.
- A violation (SQL Server error 547 on this constraint) is mapped by the EF exception mapper to
  **409 Conflict** (`ErrorCode.Conflict`, `Common.Conflict`), the same way as a unique-index
  violation. It is logged as a Warning with the CorrelationId (section 2.24).

Order lifecycle (decided by Karam on 2026-11-24):

- **Confirmed means the stock is reserved.** `OrderConfirmed` is raised when the reservation of every
  product of the order succeeds.
- The path is: Placed, then Confirmed (stock held, waiting for payment), then Paid or Cancelled.
- In Phase 1 the reservation runs in the same transaction as placing the order, so `OrderPlaced` and
  `OrderConfirmed` happen together. If the stock is not enough, the order is not created (409).
- From Phase 5 the reservation is asynchronous (Orders waits for Catalog's `StockReserved`), so an
  order can stay Placed for a while. What happens to a Placed order when Catalog has no stock is
  decided with R-016.
- The exact status enum names and numbers are set in Phase 1, following these states.

Order status when the order is not paid (decided by Karam on 2026-11-24):

- A failed payment does **not** cancel the order. The order keeps waiting for payment while its
  reservation lives.
- An expired reservation (the job marks the movement Failed) **cancels the order automatically**
  (OrderCancelled).

An order that cannot be released (decided by Karam on 2026-12-26): **the job skips it and goes on.**

- One order whose reservation cannot be released does not stop the expiry job. The job logs it as an Error with
  the order id, skips it and releases the orders after it.
- The skipped order stays as it is, so the next run tries it again.

One payment per order (decided by Karam on 2026-12-25): **an order never has a second payment while it has one.**

- Starting another payment is rejected with 409 (`Payments.PaymentAlreadyStarted`), also when the first one is
  Failed: the next attempt belongs to the same payment. Only a refunded payment does not count.
- `PaymentManager` checks it, and a unique filtered index on `Payments` (row 36 of
  [docs/indexes.md](../indexes.md)) stops two concurrent requests.

Collecting a payment (decided by Karam on 2026-12-27):

- `POST /api/payments` starts the payment and collects it in the same request. The status of the returned payment is the
  outcome: a declined payment is an answer with the status Failed, not an error.
- `POST /api/payments/{id}/attempts` tries the same payment again.
- A declined payment leaves the movement Reserved. Only the expiry job makes it Failed (confirmed by Karam: the prompt of
  Milestone 14 said that a failed payment does it).
- **A provider that does not answer: no attempt is recorded.** Nobody knows whether the money was collected, so the client
  gets 503 (`Payments.ProviderUnavailable`) and the payment stays as it was. Every attempt has a key, made of the payment id
  and the number of the attempt. The next try sends the same key, and the provider then answers with the result of the first
  call instead of collecting twice (idempotency). A real provider must support such a key.
- **Limit of the attempts:** five per user per minute, with the rate limiter of ADR-0002. Both endpoints share the count, and an
  attempt counts whatever its result. The sixth gets 429 with `Retry-After`. The number and the window come from Options.
- **Abandoned payments are finished by a job** (Karam, 2026-12-27). The time is saved in `Payments.ProviderAskedAt` before every
  call to the provider, and an answer clears it. The job `finish-abandoned-payments` runs every five minutes and takes the
  payments whose answer has been missing for five minutes, 100 in a run (`PaymentOptions`, section `Payments`). It asks the
  provider what became of the attempt and never collects by itself:
  - collected: the order is paid when it still waits, otherwise the payment is late and is refunded;
  - declined: the attempt is recorded, and the order keeps waiting;
  - unknown to the provider: nothing was collected, and the customer can still try again;
  - a refund that did not get through is sent again.
  A payment that cannot be finished is logged as an Error, does not stop the others, and gets its next turn after the same time.
  A real provider must be able to look up a charge by its key.

Late payment compensation (decided by Karam on 2026-11-24): **always refund.**

- A late payment is a payment that arrives after its reservation expired: completing the movement
  touches no row because the job already marked it Failed, and the order is already Cancelled.
- A Cancelled order is never reopened. The late payment is always refunded, even if the stock is
  available again. The customer places a new order.
- No new reservation is attempted.
- The handling is idempotent: a payment event delivered twice must not refund twice.
- It is logged as a Warning with the order id, the payment id and the CorrelationId.

Why: no read-then-write gap, no retries, little memory, and the model matches real life (held items).

## Consequences

- The counter is a second source of truth. A test (and optionally a periodic check) compares
  `Reserved` with the sum of the Reserved movements.
- The repository loads only the movements that a use case needs, never all of a stock item (decided by Karam, 2026-11-28).
- The conditional update uses `ExecuteUpdateAsync`, which skips the audit interceptor, so a helper
  sets `LastModifierId` and `LastModificationTime` there (see ADR-0005).
- Built in Milestone 12: the stock item is read without tracking and its methods decide first; conditional statements write
  the change inside `IUnitOfWork.ExecuteInTransactionAsync`. Completing and releasing change the movement only while it is
  Reserved, then the counters, only when they hold the quantity. A statement that touches no row rolls the order back
  (`Catalog.OutOfStock` for a reservation, `Common.Conflict` for the other two).
- The lifetime, the schedule and the batch size of the job are in `StockOptions` (section `Stock`). One run reads the
  expired orders in batches until none is left, and each order has a transaction of its own, so one can be skipped.
- Every transaction changes the stock items in the ProductId order of .NET. SQL Server sorts a `uniqueidentifier` in another
  order, so the repository sorts its lists itself. With the two orders mixed, orders and payments of the same two products
  blocked each other, and SQL Server ended them as deadlock victims (found by the tests of Milestone 12, part B).
- Built in Milestone 14: the provider is called outside every transaction. Then one transaction completes the movements, marks the
  order as paid and completes the payment. When it meets a conflict and the order is Cancelled, the payment is late: it is saved
  as Completed first, then refunded. A refund without an answer leaves it Completed, and the job or the attempts
  endpoint finishes it.
- After the provider is called, a client that goes away does not cancel the work: collected money must be recorded.
- The 15-minute cut-off uses the server clock, so a daylight-saving change can release reservations
  an hour early or late (accepted in ADR-0004).
- Race to watch: a payment can arrive just as the job marks the movement Failed. It is handled by
  the late payment compensation above.
- **Rowversion (decided by Karam, 2026-12-23): on `Orders` and `Payments` only,** so two concurrent changes
  of one order or payment (for example paid and cancelled) cannot both be saved; the second gets
  409 Conflict. `StockItems` has none: the Reserved counter protects it.
- Payments gets a refund operation (decided by Karam on 2026-11-24). In Phase 1 it is simulated,
  through the provider adapter in Payments.Infrastructure.
- Cancelled is a final status for an order: no transition leaves it. The order stays Cancelled after
  the refund.
- The customer loses the order even when the stock is available again. Accepted for simpler rules.
- Tests: a failed payment leaves the order waiting; an expired reservation cancels the order; a late
  payment is refunded whether or not stock is available, and the order stays Cancelled; the same late
  payment delivered twice is refunded only once.
- With the CHECK constraint, a bug that would store an impossible stock (for example a job releasing
  the same movement twice) fails loudly instead of saving silently. Because it answers 409, such a
  bug looks like a normal conflict to the client; the logs must be watched for it.
- Tests: the last-unit concurrency test on a real SQL Server container (N parallel CreateOrder calls
  with `Task.WhenAll`, exactly one succeeds, stock ends at 0), and the counter-equals-movements test. For the constraint: an update that
  would make `Reserved` negative or above `OnHand` is rejected by SQL Server and returns 409 with an
  `ErrorDto`; lowering `OnHand` below `Reserved` is rejected by the domain.

## Revisit when

Phase 5, when the stock moves to the Catalog service and orders to the Orders service, so one
database transaction can no longer cover both (R-016).
