# Index catalog

**Status: starting design (Phase 0).** Source: section 2.16 of `docker-learning-project-plan.pdf`.
Every row is **Proposed** until Phase 1 confirms it against the real queries. The migrations
create the rows that have an `IndexNames` name; the constants class is in `OrderFlow.Domain.Shared`.

## Rules

- Start from the queries (use cases), not from the columns: every WHERE, JOIN (every foreign key),
  ORDER BY and uniqueness rule.
- Every index has written properties: unique or not, key columns and their order, ASC or DESC,
  INCLUDE columns, filter, and the query it serves.
- Every list or search query names the index that serves it (golden rule 15).
- Column order: equality columns first, then the range or sort column, matching the query's ORDER BY.
- An index with INCLUDE columns also includes `DeletedAt`: the soft-delete filter reads it in every query (note F).
- INCLUDE only the columns a hot list query returns. Every included column widens the index (RAM).
- Filtered indexes for subsets (not deleted, pending, not null).
- Unique indexes enforce business rules (SKU, email, order number) and are a concurrency safety net.
- Do not index low-selectivity columns alone (Status, Source, flags). Use them in a composite or
  filtered index.
- Soft delete: unique and hot list indexes are filtered on `DeletedAt IS NULL`, so a deleted value can
  be reused. Exception (decided by Karam, 2026-12-23): rows 9, 14, 20, 25 and 35 stay unique across deleted
  rows too, because an order number (and so the counter of a year), a provider reference or a storage name
  is never used twice.
- Text search: `LIKE 'abc%'` can use an index, `LIKE '%abc%'` cannot (ADR-0014).
- The Guid primary key is clustered by default (ADR-0010).
- Defined in Fluent API configuration classes in EntityFrameworkCore, so they flow into migrations
  and the snapshot. Names use the `IX_` (index) and `UX_` (unique) prefixes and live in an
  `IndexNames` constants class.
- Verify, do not guess: actual execution plans, Query Store, realistic data. Missing-index suggestions
  are hints only.
- Review the list each phase and drop unused indexes (`sys.dm_db_index_usage_stats`).

## Catalog

| # | Table | Key columns (order) | Properties | INCLUDE | Serves | Name | Status |
|---|-------|---------------------|-----------|---------|--------|------|--------|
| 1 | Users | NormalizedEmail | Unique | - | Login by email (ASP.NET Identity creates it) | Identity default | Not created, see note I |
| 2 | Users | NormalizedUserName | Unique | - | Login by user name (ASP.NET Identity creates it) | Identity default | Not created, see note I |
| 3 | RefreshTokens | TokenHash | Unique | - | Validate a refresh token | Phase 1 | Not created, see note I |
| 4 | RefreshTokens | UserId, ExpiresAt | Filtered: not revoked | - | Active tokens of a user, cleanup | Phase 1 | Not created, see note I |
| 5 | Products | Sku | Unique, filtered: not deleted | - | SKU lookup and uniqueness | `IndexNames.Products.UniqueSku` | Proposed |
| 6 | Products | CategoryId, Name | Filtered: active and not deleted | ImageFileId, DeletedAt | Category listing sorted by name | `IndexNames.Products.ActiveByCategoryName` | Proposed, see notes A and B |
| 7 | Products | NormalizedName | Nonclustered | - | Prefix search `LIKE 'abc%'` on the normalized name (ADR-0014) | `IndexNames.Products.ByNormalizedName` | Proposed |
| 8 | ProductPrices | ProductId, Currency | Unique, filtered: not deleted | Amount, DeletedAt | The price of a product in a currency | `IndexNames.ProductPrices.UniqueProductCurrency` | Proposed |
| 9 | StockItems | ProductId | Unique (one row per product) | - | Stock changes, and the read before the conditional reservation update, which finds its row by the primary key (ADR-0001) | `IndexNames.StockItems.UniqueProduct` | Proposed, see note C |
| 10 | StockMovements | ProductId, Status | Nonclustered | Quantity, DeletedAt | Sum of reserved quantity per product | `IndexNames.StockMovements.ByProductStatus` | Proposed |
| 11 | StockMovements | Status, CreationTime | Filtered: Status = Reserved | OrderId, StockItemId, DeletedAt | The 5-minute job finds the orders with reservations older than 15 minutes | `IndexNames.StockMovements.ReservedByCreationTime` | Proposed, see note K |
| 12 | StockMovements | OrderId | Foreign key | Status, Quantity, DeletedAt | Movements of an order | `IndexNames.StockMovements.ByOrder` | Proposed |
| 13 | Orders | CustomerId, CreationTime DESC | Nonclustered | Status, TotalAmount, Currency, OrderNumber, DeletedAt | "My orders" list, newest first | `IndexNames.Orders.ByCustomerCreated` | Proposed |
| 14 | Orders | OrderNumber | Unique | - | Lookup by business number, keyset export | `IndexNames.Orders.UniqueOrderNumber` | Proposed |
| 15 | Orders | Status, CreationTime DESC | Filtered: `Status IN (1, 2)` (Placed, Confirmed) | CustomerId, DeletedAt | Operations queues (open orders), newest first | `IndexNames.Orders.OpenByStatusCreated` | Proposed, see note K |
| 16 | Orders | Source, CreationTime | Only if reports need it | - | Reports by source (Source alone has too few values) | Phase 1 | Conditional |
| 17 | OrderItems | OrderId | Foreign key | ProductId, Quantity, UnitPriceAmount, Currency, DeletedAt | Load the items of an order | `IndexNames.OrderItems.ByOrder` | Proposed |
| 18 | OrderItems | ProductId | Foreign key | - | Sales per product | `IndexNames.OrderItems.ByProduct` | Proposed |
| 19 | Payments | OrderId, Status | Nonclustered | Amount, Currency, DeletedAt | Payments of an order | `IndexNames.Payments.ByOrderStatus` | Proposed |
| 20 | Payments | ProviderReference | Unique, filtered: not null | - | Provider callbacks, duplicate protection | `IndexNames.Payments.UniqueProviderReference` | Proposed |
| 21 | Notifications | RecipientId, CreationTime DESC | Nonclustered | Status, DeletedAt | A user's notifications | `IndexNames.Notifications.ByRecipientCreated` | Proposed |
| 22 | Notifications | NextAttemptAt | Filtered: Status = Pending | - | Selecting notifications to retry | `IndexNames.Notifications.PendingByNextAttempt` | Proposed |
| 23 | OutboxMessages | CreationTime | Filtered: ProcessedAt is null | - | Publisher reads unprocessed messages in order | Phase 3 | Conditional on R-012 |
| 24 | FileRecords | ModuleName, EntityName, EntityId | Nonclustered, filtered: not deleted | StorageName, ContentType, SizeBytes, Status, DeletedAt | Files of a business record | `IndexNames.FileRecords.ByOwner` | Proposed |
| 25 | FileRecords | StorageName | Unique | - | The unique name on disk is never duplicated | `IndexNames.FileRecords.UniqueStorageName` | Proposed |
| 26 | FileRecords | Status, CreationTime | Filtered: Status = Pending | - | The cleanup job finds stale Pending records | `IndexNames.FileRecords.PendingByCreationTime` | Proposed |
| 27 | Translations | ModuleName, ListName, Name, Language | Unique, filtered: `DeletedAt IS NULL` | - | One text per key and language (section 2.24); the text of an error (`TranslationMessageProvider`) | `IndexNames.Translations.UniqueKeyLanguage` | Proposed |
| 28 | Translations | ModuleName, Language | Filtered: `DeletedAt IS NULL` | ListName, Name, Value, DeletedAt | Load a whole module and language in one query (section 2.24; the seed of the DbMigrator) | `IndexNames.Translations.ByModuleLanguage` | Proposed |
| 29 | Customers | Email | Unique, filtered: not deleted | - | Email lookup and uniqueness (`CustomerManager`) | `IndexNames.Customers.UniqueEmail` | Proposed, see note E |
| 30 | Customers | UserId | Unique, filtered: not deleted | - | The customer of a user, one per user (`CustomerManager`) | `IndexNames.Customers.UniqueUser` | Proposed, see note E |
| 31 | StockMovements | StockItemId, OrderId | Unique, filtered: not deleted | - | Load the movement of an order in a stock item; one per order and product | `IndexNames.StockMovements.UniqueStockItemOrder` | Proposed, see note E |
| 32 | PaymentAttempts | PaymentId | Foreign key | - | Load the attempts of a payment | `IndexNames.PaymentAttempts.ByPayment` | Proposed, see note E |
| 33 | Categories | Name | Unique, filtered: not deleted | - | Name lookup and uniqueness (`CategoryManager`) | `IndexNames.Categories.UniqueName` | Proposed, see note A |
| 34 | Orders | CreationTime DESC | Nonclustered | - | The administration list of all orders, newest first | `IndexNames.Orders.ByCreated` | Proposed, see note G |
| 35 | OrderNumberCounters | Year | Unique | - | The next order number of a year (ADR-0024) | `IndexNames.OrderNumberCounters.UniqueYear` | Proposed, see note G |
| 36 | Payments | OrderId | Unique, filtered: not refunded and not deleted | - | One payment per order (`PaymentManager`) | `IndexNames.Payments.UniqueOrder` | Proposed, see note H |
| 37 | Payments | ProviderAskedAt | Filtered: not null | - | The job finds the payments whose provider did not answer (ADR-0001) | `IndexNames.Payments.ByProviderAskedAt` | Proposed, see note J |

The "Name" column is the constant that holds the `IX_` or `UX_` name. A row that still says a phase has
no index yet: its table does not exist (Identity, OutboxMessages), or it is conditional.

`IndexTests` reads this table and compares every named row with the EF Core model: table, key columns,
uniqueness, filter and INCLUDE. Change the row and the configuration class together.

## Notes to resolve in Phase 1

- **A. Category.** Resolved (decided by Karam, 2026-12-24): Category is an aggregate of Catalog with a
  unique name (row 33), and a product has a required `CategoryId`, `IsActive` and an optional `ImageFileId`.
- **B. Price in INCLUDE.** Resolved: prices live in `ProductPrices`, one per currency (ADR-0003), so row 6
  cannot include one. The listing reads the price through row 8. `DeletedAt` is included because the
  soft-delete filter checks it in every read; without it the plan does a key lookup per row (measured on
  SQL Server, 2026-12-24).
- **C. Table name.** The plan's index table names this table `Stock`; the domain model calls the
  aggregate `StockItem`. This catalog uses `StockItems`.
- **D. Open statuses.** Resolved: row 15 filters on the statuses that are not final in ADR-0001, Placed (1)
  and Confirmed (2). SQL Server uses a filtered index only when the query has the filter values as
  constants, so `OrdersInStatusSpecification` puts the status in the query as a constant (Milestone 6). The plan
  itself is still to be checked on real data.
- **E. Rows 29 to 32** were not in the plan. They back uniqueness rules the domain already states (one email
  and one user per customer, one movement per order and product) and a child foreign key. Karam reviews them.
- **F. DeletedAt in INCLUDE.** Resolved (decided by Karam, 2026-12-24): every index with INCLUDE columns also
  includes `DeletedAt`, for the reason in note B. It costs up to 8 bytes per index row.
- **G. Rows 34 and 35** came with Milestone 6. Row 34 was decided by Karam (2026-12-24): no other index serves the
  list of all orders sorted by time; it costs one more write per order. Row 35 backs ADR-0024.
- **H. Row 36** backs the rule that an order has one payment (decided by Karam, 2026-12-25, ADR-0001). The manager
  checks first; the index stops two concurrent requests.
- **I. Rows 1 to 4** are not created: Keycloak keeps the users and the refresh tokens in its own database
  (ADR-0025, Karam, 2026-12-25).
- **J. Row 37** came with the job that finishes abandoned payments (decided by Karam, 2026-12-27, ADR-0001). It holds only the
  payments with a missing answer, so it stays almost empty.
- **K. Rows 11 and 15** were changed after the review of Milestone 16 (Karam, 2026-12-27). Row 11 included `ProductId` and
  `Quantity`, which the job does not read, and missed `OrderId` and `StockItemId`, which it does. Row 15 held the oldest
  order first, but the list shows the newest first, so SQL Server sorted all open orders of a status. `IndexPlanTests` reads both plans.
- Every row: confirm against the real query and its execution plan, then set the status to Confirmed.
