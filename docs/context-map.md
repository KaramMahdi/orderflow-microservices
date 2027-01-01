# Context map

Source: section 2.21 of `docker-learning-project-plan.pdf`. Refined after the event storming.

## Bounded contexts and subdomains

| Context | Subdomain | Why | Owns |
|---------|-----------|-----|------|
| Orders | Core | The heart of the business, where most modeling effort goes | Order and its lifecycle |
| Catalog | Supporting | Needed, but not the differentiator | Product, Category, StockItem |
| Customers | Supporting | Needed by orders | Customer |
| Payments | Supporting | Simulated here, a provider in real life | Payment |
| Notifications | Generic | A commodity | Notification |
| Identity | Generic | Keycloak does the work (ADR-0025) | User, Role |
| Files | Generic | A commodity | FileRecord |

Each context owns its model and (from Phase 5) its database. Nothing is shared except the small
Domain.Shared.Layer kernel.

## Relationships

The target picture, reached step by step: the events between contexts come in Phase 4, the calls over HTTP in Phase 5. What Phase 1
does instead is in [the next section](#how-the-contexts-talk-in-phase-1).

| Relationship | Pattern | How |
|--------------|---------|-----|
| Identity to every context | Open Host Service + Published Language | The JWT claims and the user id are the contract. Others conform. |
| Catalog to Orders | Customer / Supplier | Orders keeps its own small read model of products (name, price at order time), updated from Catalog events. No shared tables or entities. |
| Orders to Payments | Customer / Supplier | OrderCreated event. Payments answers with PaymentCompleted or PaymentFailed. |
| Orders and Payments to Notifications | Published Language | Notifications consumes the events and conforms to them. |
| Payments and the payment provider | Anti-Corruption Layer | An adapter in Payments.Infrastructure translates the provider's model into the Payments model. |
| Catalog and the rate provider | Anti-Corruption Layer | An adapter in Catalog.Infrastructure translates the answer of Frankfurter into our exchange rates (ADR-0044). |
| Identity and Keycloak | Anti-Corruption Layer | An adapter in Identity.Infrastructure translates the Keycloak users and roles into our model (ADR-0025). |
| Every context to Files | Open Host Service | Other contexts call the Files API through its HttpApi.Client and keep at most a file Guid. The file record keeps ModuleName, EntityName and EntityId. |
| All contexts and Domain.Shared.Layer | Shared Kernel | Kept very small: base types, contracts, constants. |

```mermaid
flowchart LR
    SK[[Domain.Shared.Layer<br/>Shared Kernel]]
    ID[Identity<br/>generic]
    CAT[Catalog<br/>supporting]
    ORD[Orders<br/>core]
    CUS[Customers<br/>supporting]
    PAY[Payments<br/>supporting]
    NOT[Notifications<br/>generic]
    FIL[Files<br/>generic]
    PSP[(Payment provider)]
    KC[(Keycloak)]
    FX[(Rate provider)]

    ID -- "ACL (Identity.Infrastructure)" --> KC
    ID -- "OHS + PL (JWT claims)" --> ORD
    ID -- "OHS + PL" --> CAT
    ID -- "OHS + PL" --> PAY
    CAT -- "Customer/Supplier (events)" --> ORD
    CUS -- "Customer/Supplier (to confirm)" --> ORD
    ORD -- "Customer/Supplier (OrderCreated)" --> PAY
    ORD -- "PL (events)" --> NOT
    PAY -- "PL (events)" --> NOT
    PAY -- "ACL (Payments.Infrastructure)" --> PSP
    ORD -- "OHS (HttpApi.Client)" --> FIL
    CAT -- "OHS (HttpApi.Client)" --> FIL
    CAT -- "ACL (Catalog.Infrastructure)" --> FX
```

The Customers to Orders relationship is not described in the plan. It is shown as a question
(see [event-storming.md](event-storming.md)).

## The website

The website of Phase 2 is a client, not a context: it owns no model and no data, and it decides nothing.

| Relationship | Pattern | How |
|--------------|---------|-----|
| Catalog, Orders, Customers, Payments and Files to the website | Open Host Service + Published Language | The OpenAPI document is the language. The website conforms to it: its client is generated, and the CI fails when the two differ (ADR-0036). |
| Keycloak to the website | Open Host Service + Published Language | OpenID Connect. The website reads the user and the roles from the token, and only hides with them what the API would refuse (ADR-0037). |

```mermaid
flowchart LR
    WEB[Website<br/>client]
    API[[HTTP API<br/>OpenAPI document]]
    KC[(Keycloak)]
    CAT[Catalog]
    ORD[Orders]
    CUS[Customers]
    PAY[Payments]
    FIL[Files]

    WEB -- "conforms (generated client)" --> API
    WEB -- "conforms (OpenID Connect)" --> KC
    API --- CAT
    API --- ORD
    API --- CUS
    API --- PAY
    API --- FIL
```

- It uses no endpoint of Identity: users and roles are managed in Swagger or in the console of Keycloak. Notifications has no endpoint yet.
- One screen can use several contexts. "New order" reads products from Catalog and the address from Customers, and sends the order to Orders. The browser joins
  them by id, never by a shared type.
- In Phase 5 the website calls the gateway instead of the host. Its client stays the same as long as the document does.

## How the contexts talk in Phase 1

Phase 2 added one thing to this table: Orders also reads the current names of the products.

Everything is in one process and one database. A context keeps only the ids of another one, and there is no foreign key between the
tables of two aggregates. Orders and Catalog still use the manager or the repository of each other directly (the rows in bold).
Phase 5 must replace those calls.

| From | To | What for | Through |
|------|----|----------|---------|
| Orders | Customers | The customer of the signed-in user | `CurrentCustomerReader` |
| **Orders** | **Catalog** | The price and the current name of each product, and whether it is active | `OrderLineReader`, which reads `IProductRepository` |
| **Orders** | **Catalog** | Reserve the stock, in the transaction of the order | `StockManager` |
| Payments | Orders | Does the order belong to the user, and does it wait for payment? | `IOrderAppService` |
| Payments | Orders | The total of the order | `IOrderTotalReader` |
| Payments | Orders | Mark the order as paid, in the transaction of the payment | `OrderPaymentRecorder` |
| **Orders** | **Catalog** | Complete the movements of a paid order, in the same transaction | `StockManager`, called by `OrderPaymentRecorder` |
| **Catalog** | **Orders** | An expired reservation cancels its order, in one transaction | `StockAppService`, which loads through `IOrderRepository` |
| Catalog | Files | Check the file that becomes the image of a product | `IFileAppService` |
| Files | Catalog, Orders | May this user see the record of the file? | `IFileOwnerAccessChecker` |
| Every context | Identity | Who is calling, and with which role | The token, through `IRequestContext` and the policies |

The three transactions that cover several contexts (placing, paying, expiring) are the reason for R-016: in Phase 5 they are no longer possible. Nothing sends a
notification yet, and the domain events are raised but not dispatched.

## How the contexts are deployed, phase by phase

| Phase | Deployment |
|-------|-----------|
| 1 to 4 | One modular monolith: one set of `OrderFlow.*` projects, the contexts are modules (folders). Phase 2 adds the website in front of it. Phase 1 talks in-process; Phase 4 turns domain events into integration events through RabbitMQ, still before the split. |
| 5 onward | Six services in one solution, each with its own set of projects and its own database: Identity, Catalog, Orders, Payments, Notifications, Files. A YARP gateway is the only public entry point. |

Note from the phases plan: in Phase 5, Customers lives inside the Orders service, unless the event
storming says otherwise. This is an open question (see [event-storming.md](event-storming.md)).

## Rules

- Other aggregates and other contexts are referenced by id (Guid) only, never by object.
- Consistency between contexts is eventual, through events.
- No shared tables and no shared entities between contexts.
- The ubiquitous language of each context is in [glossary.md](glossary.md).
