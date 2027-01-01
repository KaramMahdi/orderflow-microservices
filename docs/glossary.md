# Glossary (ubiquitous language)

**Status: aligned with the code of Phase 2 (Milestone 13).** Refined again in every phase.

Rules:

- Names in code match this glossary. When the language changes, the code changes.
- A word has one meaning inside a context. The same word in two contexts can mean two different
  things (a *Customer* in Customers is not a *User* in Identity).
- Terms marked *(to confirm)* are not settled yet.

## Shared kernel (Domain.Shared.Layer)

| Term | Meaning |
|------|---------|
| Entity | An object with a Guid identity and the six audit columns. |
| Aggregate root | The entity that guards the invariants of its aggregate. The only entry point for changes; the only one with a repository. |
| Value object | An immutable object compared by value, created through a validated factory method (Money, Email, Address). |
| Audit columns | CreatorId, CreationTime, LastModifierId, LastModificationTime, DeletedBy, DeletedAt. All nullable. |
| Soft delete | Marking a row deleted (DeletedBy, DeletedAt) instead of removing it. The only kind of delete. |
| Money | An amount (decimal) and a currency code. Never negative; at most two decimal places (an amount with more is rejected, never rounded). Currencies with three minor units are not supported (ADR-0003). |
| Currency | The currency code of an amount: three letters (ISO 4217), stored in upper case. Only the format is checked in the domain. An order has exactly one. |
| Address | A postal address: street, city, optional postal code and a two-letter country code (ISO 3166-1 alpha-2). A value object in the shared kernel, used by Orders and Customers. |
| Domain manager | A domain service (`...Manager`) for a rule that spans several aggregates or needs a repository, such as a unique SKU. It changes aggregates but never saves. |
| Specification | A reusable query rule built on an expression (`...Specification`). It filters a repository query and checks an object in memory. |
| Request source | Where a request came from: Unknown, Web, Mobile or Api, taken from the client_id claim. |
| CorrelationId | The id that follows one request through logs, messages and jobs. Returned in X-Correlation-ID. |
| ErrorCode | An HTTP-like number that classifies an error (400, 401, 403, 404, 405, 409, 415, 422, 429, 500, 503). The website has the same numbers. |
| ErrorDto | What the client receives on error: a code and a message. |
| MessageKey | The module, name and optional list that identify a text in the Translations table: a message, or a word inside one, such as a status or the name of a field (`OrderStatusKeys`, `OrdersFieldKeys`). |
| Translation | One text in one language (ar or en) for one message key. |
| Unit of work | `IUnitOfWork`: the only one that saves. It also runs several steps in one transaction. |
| Application service | A use case of one context (`...AppService`), called by a controller or a job. It loads, calls the domain, saves and maps to a DTO. |
| Input validator | `IInputValidator<T>`: checks one input DTO and throws at the first rule that fails (ADR-0028). |
| Background job | A class with one call to an application service, run by Hangfire on a schedule (ADR-0008). |
| Message provider | `IMessageProvider`: reads the text of a message key. In Phase 1 from the Translations table, in Phase 3 through Redis. |
| Integration event | A message sent between contexts (through RabbitMQ from Phase 4). Its contract lives in Domain.Shared.Layer. |
| Domain event | Something that happened inside an aggregate, raised by the aggregate. In Phase 1 the aggregates raise them and the unit tests check them, but nothing dispatches them: one use case calls the next one directly. |

## The website (a client, no context)

The words of `web/`. For the business the website uses the words of the contexts below.

| Term | Meaning |
|------|---------|
| Website | The Vue app in `web/`, for customers and for the image of a product. It is the client `web` of Keycloak, so its orders have the source Web. |
| Screen | One of the six pages of ADR-0040: sign in, products, new order, my orders, product image, my details. The details of an order belong to "my orders". |
| Visitor | Somebody who is not signed in. A visitor sees the products. |
| Session | Who is signed in, in this tab (`useSessionStore`). Keycloak has a session of its own, which outlives a refresh of the page. |
| Callback address | `/callback`, the one address to which Keycloak sends the browser back, after signing in and after signing out. |
| Return path | The page that the user wanted before signing in, and gets afterwards (`returnPath`). |
| Generated client | The functions and types that Orval makes from `web/openapi.json` (ADR-0036). Nobody edits them. |
| Operation id | The name of an operation in the OpenAPI document, such as `createOrder`. It is the name of the function in the generated client. |
| Order draft | What the user has chosen, before it is an order (`OrderDraft`). Only in the page: a refresh loses it. |
| Countdown | The seconds of `Retry-After`, counted down until the next try is allowed. |
| Final status | A status that cannot change any more: Paid and Cancelled for an order. The website asks again only while a status is not final. |
| Server time | A time as the API sends it: the clock of the server, without a time zone (ADR-0004). The website shows it unchanged and says so. |
| Appearance | The look that the user has chosen: one of five palettes, by day or by night. Remembered in the browser, like the language. |

## Orders (core)

| Term | Meaning |
|------|---------|
| Order | A customer's request to buy products, in one currency. The aggregate root of this context. |
| Order item | One product line of an order: product, quantity, unit price. With a converted price also the original price and the rate (ADR-0044). Lives only inside an Order. Given when the order is placed, never added or removed afterwards; one item per product. An order has no maximum number of items (decided by Karam, 2026-12-25). |
| Order item line | The input of one item when an order is placed (`OrderItemLine`): product, quantity, unit price, and the original price and the rate of a converted one. |
| Order number | The business number of an order. Unique. Different from the Guid Id. Produced by `IOrderNumberGenerator`; the format is `ORD-2026-000123`: the year and a six-digit number that starts again every year (ADR-0024). |
| Order number counter | The last number given in a year (`OrderNumberCounter`, one row per year). A technical record of the database layer, not a domain concept: Orders only knows `IOrderNumberGenerator`. |
| Order status | The lifecycle state of an order, controlled by the Order (ADR-0001): `Placed` (1), `Confirmed` (2), `Paid` (3), `Cancelled` (4). Allowed: Placed to Confirmed or Cancelled; Confirmed to Paid or Cancelled. Paid and Cancelled are final. |
| Confirmed | The stock of every product of the order is reserved; the order waits for payment. |
| Place an order | The act of creating an order. Limited by the create-order rate limit. |
| Placed at | When the order was placed (`PlacedAt`), shown to the customer. It is the creation time of the order; the customer sees no audit column (decided by Karam, 2026-12-24). |
| Total | The sum of the order items, in the order's currency. |
| Address | The delivery address of an order (value object). |
| Product snapshot | *(from Phase 5)* Orders' own small read model of a product (name, price at order time), updated from Catalog events. In Phase 1 the use case reads the price from Catalog and the order item keeps it as its unit price. |
| Source | The request source stored on the order. |
| Cancel | Ending an order before it is completed. Decided (ADR-0001): an expired reservation cancels the order; a failed payment does not. Cancelled is final: never reopened. Nobody cancels by hand for now (decided by Karam, 2026-12-24). |
| My orders | The orders of the customer of the signed-in user. The order of another customer is reported as not found. |

## Catalog (supporting)

| Term | Meaning |
|------|---------|
| Product | Something that can be sold. The aggregate root for names and prices. |
| SKU | The stock-keeping unit: the business code of a product. Unique among non-deleted products. Stored in upper case; letters, digits, '-' and '_' only. |
| Normalized name | The product name after the ADR-0014 normalization (`NormalizedName`), with Latin letters in upper case. Prefix search runs on it. Set by the Product whenever the name changes. |
| Product price | The price of a product in one currency. One per currency. |
| Converted price | The price in a currency in which the product has none, calculated with the exchange rate of today. Nobody has set it, and it changes with the rate (`PriceConverter`, ADR-0044). |
| Exchange rate | How much of a currency one unit of the base currency is worth, as the rate provider said it last. Used for one day. |
| Base currency | The currency that every stored rate starts from: the default currency, USD. |
| Rate provider | The external service that knows the exchange rates, Frankfurter. `IExchangeRateProvider` is the rate provider in our own terms. |
| Stock item | The stock of one product: on hand and reserved. The aggregate root for stock. |
| On hand | The quantity physically in stock. |
| Reserved | The counter of the quantity held by Reserved movements. Never above on hand. |
| Available | On hand minus Reserved. What can still be ordered. |
| Stock movement | A record of quantity held or taken for an order: `Reserved` (1), then `Completed` (2) or `Failed` (3). Lives inside its StockItem; one per order and product. The repository loads only the movements a use case needs (those of the order, or the Reserved ones), never all of them (decided by Karam, 2026-11-28). |
| Release | Marking a Reserved movement Failed (`ReleaseReservation`). Releasing twice does nothing. |
| Reservation | A Reserved stock movement. Lives 15 to 20 minutes unless paid. |
| Completed (movement) | The order was paid: the stock really leaves (on hand and Reserved both go down). |
| Failed (movement) | The reservation was released (not paid in time). Reserved goes down. |
| Category | A group of products with a unique name; a flat list, no parent. An aggregate root. Every product has exactly one (decided by Karam, 2026-12-24). |
| Active | A product shown in the category listing (`IsActive`). A new product is active; `Deactivate` hides it from the listing and the search. An inactive product cannot be ordered (decided by Karam, 2026-12-24). |
| Product image | The file record of the product's image (`ImageFileId`), optional. |

## Customers (supporting)

| Term | Meaning |
|------|---------|
| Customer | A person who buys, with a name, an email and an address. Not the same as a User in Identity. |
| Email | A validated email address (value object), stored in lower case. Unique among customers. |
| Address | A customer's address (the shared Address value object). |
| Register | Becoming a customer. The Customer keeps the Identity user id (`UserId`); one customer per user (decided by Karam, 2026-11-27). |
| My details | The name, email and address of the customer of the signed-in user, who can change them. Orders that exist keep their address (ADR-0040). |
| Cart | *(to confirm: Phase 3 mentions a cart, but its owner context is not decided)* |

## Payments (supporting)

| Term | Meaning |
|------|---------|
| Payment | The collection of the total of one order. The aggregate root. An order has one payment; a failed one is tried again, not replaced (decided by Karam, 2026-12-25). |
| Payment provider | The external system that moves the money. Simulated in Phase 1: its answer (success, failure, timeout) comes from the settings. |
| Payment gateway | `IPaymentGateway`: the payment provider in our own terms. The provider adapter implements it. |
| Attempt key | The name of an attempt for the provider, which collects the money of one key only once. An attempt without an answer is repeated with the same key (decided by Karam, 2026-12-27). |
| Abandoned payment | A payment whose provider did not answer and whose customer did not come back. A job finds out what became of the money and finishes it (ADR-0001). |
| Provider reference | The provider's id for a payment. Unique when present. |
| Provider adapter | The anti-corruption layer in Payments.Infrastructure that translates the provider's model. |
| Payment amount | Always the order total. Only `PaymentManager` starts a payment, and it reads the total through `IOrderTotalReader`; the caller never passes an amount. The amount the provider collected must equal it (decided by Karam, 2026-11-28). |
| Order total reader | `IOrderTotalReader`: how Payments reads an order total without loading the Order. Implemented by the Orders module in Phase 1; its source is revisited in Phase 5 (R-016, R-017). |
| Payment status | `Pending` (1), `Completed` (2), `Failed` (3, another attempt may follow), `Refunded` (4, final). |
| Collect | Asking the provider for the money of a payment. It happens when the payment starts, and again with every new attempt. |
| Attempt | One try to pay (`PaymentAttempt`), inside the Payment: `Succeeded` or `Failed`. |
| Payment completed | The money was collected. |
| Payment failed | The money was not collected. |
| Refund | Returning a collected payment (`PaymentRefunded`). Every late payment is refunded (ADR-0001). Refunding twice does nothing. Simulated in Phase 1. |
| Late payment | A payment that arrives after its reservation expired (the movement is Failed and the order is Cancelled). |

## Notifications (generic)

| Term | Meaning |
|------|---------|
| Notification | A message (email or SMS style) sent to a recipient after an event. The aggregate root. In Phase 1 nothing creates one yet. |
| Channel | How a notification is sent: `Email` (1) or `Sms` (2). |
| Recipient | Who receives the notification: the user (`RecipientId`) and where it goes (`RecipientAddress`, an email or a phone number). |
| Notification status | `Pending` (1), `Sent` (2), `Failed` (3). Sent and Failed are final. |
| Attempt | One try to send (`AttemptCount`). The maximum number and the retry delay come from Options. |
| Next attempt at | When a pending notification is tried again. |

## Identity (generic)

| Term | Meaning |
|------|---------|
| User | An account that can sign in. Kept in Keycloak (ADR-0025), not in our database. |
| Role | A set of permissions: Admin, Manager, Customer (and Service for machine-to-machine calls, from Phase 5). |
| Admin | Full system control, including users and roles. |
| Manager | Operations staff: manage products, view all orders and payments. |
| Policy | A named authorization rule used on controllers. Names are constants. |
| Test user | `test-admin`, `test-manager`, `test-customer`: one user for each role, from the realm file. For development only. |
| Client | A client application (web, mobile, api). Identified by its client_id. |
| client_id | The claim in the token that names the client app. The source of the request source. |
| Access token | A short-lived JWT. |
| Refresh token | A longer-lived token used to get a new access token. Issued and checked by Keycloak. |
| Login | Signing in on the Keycloak page to get tokens (Authorization Code with PKCE). |
| Keycloak | The identity server: users, passwords, roles, clients and signing keys (ADR-0025). |
| Realm | The set of users, roles and clients of OrderFlow inside Keycloak. |

## Files (generic)

| Term | Meaning |
|------|---------|
| File record | The database record of a file: metadata only, never content. The aggregate root. |
| Storage name | The unique name on disk: the file record's Guid plus a validated extension. |
| Storage path | The relative folder of the file: module and date. |
| Original name | The name the user uploaded, kept for display and downloads only. Never used in a path. |
| Owner link | ModuleName, EntityName and EntityId: the business record the file belongs to. |
| Size and hash | `SizeBytes` and `Sha256` (64 lowercase hexadecimal characters), measured while streaming and saved when the file becomes Active. |
| Pending | The record exists; the content is being written and scanned. |
| Active | The content is saved and clean. The only status that is served. |
| Rejected | Infected or not allowed. Never served. |
| Failed | Stayed Pending too long; marked by the cleanup job. |
| File type | A content type the system can recognize, with its extension and its signature. |
| Signature | The first bytes that every file of a type has. They must agree with the declared content type. |
| Scan | ClamAV reads the saved content and says whether it holds malware (IFileScanner). |
| Owner access check | Asking the owning context whether the user may see the record (IFileOwnerAccessChecker). |
