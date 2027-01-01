# OrderFlow - Phase 2: Vue.js frontend

Branch: `phase-2-vue-frontend` | Previous: Phase 1, the modular monolith (tag `v1-monolith`) | Next: [Phase 3, Redis](#the-next-phase)

OrderFlow is an order-management reference project built with full Domain-Driven Design on .NET 10, SQL Server and Docker. The
business is small on purpose (products, stock, customers, orders, payments, notifications, files), so the effort goes into
architecture, infrastructure and Docker. It is delivered in [phases](#the-phases). Each one adds one thing, and none starts before
its risks have a written decision.

- [What this phase adds](#what-this-phase-adds)
- [What Phase 1 built](#what-phase-1-built)
- [Architecture](#architecture)
- [Run it](#run-it)
- [Useful URLs](#useful-urls)
- [Test users](#test-users)
- [Try it with Swagger](#try-it-with-swagger)
- [The background jobs](#the-background-jobs)
- [Decisions and risks](#decisions-and-risks)
- [Tests](#tests)
- [Docker concepts in this phase](#docker-concepts-in-this-phase)
- [Troubleshooting](#troubleshooting)
- [The next phase](#the-next-phase)
- [The phases](#the-phases)
- [Documentation](#documentation)

## What this phase adds

**In progress: the website is not built yet.** Everything below this section describes the system of Phase 1, which runs today.
The API is prepared for it: see [what the website can rely on](#what-the-website-can-rely-on).

A website on the API of Phase 1. Its scope is closed: these six screens and nothing else
([ADR-0040](docs/decisions/ADR-0040-scope-of-the-website.md)). A new screen is a new decision.

| # | Screen | Who | What it does |
|---|--------|-----|--------------|
| 1 | Sign-in | Everybody | One button that leads to the page of Keycloak |
| 2 | Products | Everybody | The products of a category, page by page, and the search by the start of a name |
| 3 | Create an order | Customer | Currency, products and delivery address, then the order with its status |
| 4 | My orders | Customer | The orders with their status, and the button to pay |
| 5 | Upload | Admin, Manager | The image of a product |
| 6 | My details | Customer | Registers the customer, shows the details and changes them |

How it is built:

- A plain Vue single-page app ([ADR-0039](docs/decisions/ADR-0039-plain-single-page-app.md)), served by an nginx container
  ([ADR-0038](docs/decisions/ADR-0038-website-in-an-nginx-container.md)).
- It calls the API directly, from another origin, with CORS ([ADR-0035](docs/decisions/ADR-0035-website-and-api-on-different-origins.md)).
- Its API client is generated from the OpenAPI document ([ADR-0036](docs/decisions/ADR-0036-generated-typescript-client.md)).
- The token lives in memory only ([ADR-0034](docs/decisions/ADR-0034-browser-token-in-memory.md)).
- It hides what a role cannot use, and the API enforces it ([ADR-0037](docs/decisions/ADR-0037-permissions-in-the-website.md)).
- It is built with Vuetify 4, in Arabic and English, right to left and left to right ([ADR-0042](docs/decisions/ADR-0042-vuetify-4.md)).
- Its code follows the [frontend rules](docs/frontend.md).

### What the website can rely on

The API answers a browser like this. Every point has a test.

| Point | What holds |
|-------|------------|
| Origin | The page of `WEB_ORIGIN` in `.env` (`http://localhost:5173`) may call the API, and no other page. Cookies are never allowed ([ADR-0035](docs/decisions/ADR-0035-website-and-api-on-different-origins.md)) |
| Requests | The methods `GET`, `POST`, `PUT` and `DELETE`, with the headers `Authorization`, `Content-Type`, `Accept-Language`, `X-Correlation-ID` and `X-Client-Version`. The list is the section `Cors` of the settings |
| Preflight | It needs no token and uses no permit of the rate limits |
| Headers a script can read | `X-Correlation-ID`, `Retry-After`, `Content-Disposition` and `Location`, on a success and on an error |
| Errors | The body is always an `ErrorDto`: `code`, and `message` in the language of `Accept-Language` (`ar` or `en`; without one, English). The message is empty when no text could be loaded |
| Correlation id | Every answer has `X-Correlation-ID`. The same id is in the log of the host |
| 429 | Creating an order, uploading and paying can answer it. `Retry-After` is the number of seconds that are really left, rounded up. After them the request is let in ([ADR-0040](docs/decisions/ADR-0040-scope-of-the-website.md)) |
| Operation ids | Each of the 43 operations of `/openapi/v1.json` has its own, such as `createOrder` or `getMyOrders`. A change of one is a change of the generated client ([ADR-0036](docs/decisions/ADR-0036-generated-typescript-client.md)) |
| OpenAPI document | It has the scheme `Bearer`, a lock on every operation that needs a token, and the `ErrorDto` of every error. It names no server, so the website sets the address of the API itself |
| Download | `GET /api/files/{id}/content` (`downloadFile`) is described as binary. It sends the real content type and the original name in `Content-Disposition`, with a token or, for the files of a product, without one |

The document does not describe the headers of an answer.

## What Phase 1 built

One application with all seven contexts inside, and everything it needs to run:

- **The domain:** Orders, Catalog, Customers, Payments, Notifications and Files as modules, with small aggregates that guard
  their own rules.
- **Stock that is never sold twice:** an order reserves its stock with one conditional UPDATE. A reservation that is not paid
  within 15 minutes is released by a job, and the order is cancelled.
- **Payments with a simulated provider:** it answers yes, no, or not at all, as the settings say. A late payment is refunded.
- **Files on disk, not in the database:** checked by type and by signature, scanned by ClamAV, served only to who may see the record.
- **Sign-in with Keycloak:** three roles, a policy on every endpoint, and Swagger with an Authorize button.
- **One answer for every error:** a code and a message in Arabic or English.
- **Background jobs, logs, rate limits,** six audit columns on every table, and soft delete only.

Not there yet: a cache (Phase 3), a message queue (Phase 4) and sent notifications (Phase 4). The Notifications module has its
model and its service, but nothing creates a notification yet, and it has no endpoint.

## Architecture

What runs. The arrows show who calls whom:

```mermaid
flowchart LR
    user([Browser or client app])
    dev([The machine that runs Docker])

    subgraph compose [Docker Compose]
        host["host<br/>API, Swagger, Hangfire<br/>port 8080, dashboard 8082"]
        keycloak["keycloak<br/>sign-in, users, roles<br/>port 8081"]
        clamav["clamav<br/>virus scan"]
        sql[("sqlserver<br/>OrderFlow and Keycloak<br/>databases")]
        init["sqlserver-init<br/>runs once: logins"]
        migrator["migrator<br/>runs once: migrations, texts"]
        files[("volume filesdata")]
        logs[("volume hostlogs")]
    end

    user -->|"HTTP + token"| host
    user -->|"sign in"| keycloak
    dev -->|"127.0.0.1 only"| host
    host -->|"EF Core, Hangfire"| sql
    host -->|"public keys, user admin"| keycloak
    host -->|"streams each upload"| clamav
    host --> files
    host --> logs
    keycloak --> sql
    init --> sql
    migrator --> sql
```

The projects. An arrow means "references". The inner projects know no database, no web framework and no provider:

```mermaid
flowchart TD
    Host["OrderFlow.HttpApi.Host<br/>puts everything together"]
    Migrator["OrderFlow.DbMigrator"]
    Api["OrderFlow.HttpApi<br/>thin controllers"]
    Contracts["OrderFlow.Application.Contracts<br/>DTOs, service interfaces"]
    App["OrderFlow.Application<br/>use cases"]
    Domain["OrderFlow.Domain<br/>aggregates, managers"]
    Ef["OrderFlow.EntityFrameworkCore<br/>repositories, migrations"]
    Adapters["Payments.Infrastructure<br/>Catalog.Infrastructure<br/>Identity.Infrastructure"]
    Shared["Shared.Infrastructure<br/>files, virus scan"]
    Web["Shared.AspNetCore<br/>errors, logs, sign-in, jobs"]
    Kernel["Domain.Shared.Layer and<br/>OrderFlow.Domain.Shared"]

    Host --> Api
    Host --> App
    Host --> Ef
    Host --> Adapters
    Host --> Shared
    Host --> Web
    Migrator --> Ef
    Api --> Contracts
    App --> Contracts
    App --> Domain
    Adapters --> App
    Ef --> Domain
    Contracts --> Kernel
    Domain --> Kernel
    Shared --> Kernel
    Web --> Kernel
```

A request goes from a controller to one application service. The service asks a repository or a domain manager, and the unit of work
saves. Architecture tests keep the arrows as they are. More: the [context map](docs/context-map.md) and the
[glossary](docs/glossary.md).

## Run it

The commands are for PowerShell.

### What you need

- Git, and Docker Desktop (or Docker Engine) with Compose 2.
- About 7 GB of memory for Docker. ClamAV and SQL Server take most of it.
- The .NET 10 SDK only for the [tests](#tests): `global.json` asks for a 10.0, a newer major version does not count. The images bring their own.

### Start

1. Get the code:

   ```powershell
   git clone --branch phase-2-vue-frontend https://github.com/KaramMahdi/orderflow-microservices
   ```

   ```powershell
   Set-Location orderflow-microservices
   ```

   When the phase is merged, the tag `v1-monolith` has the same code and the branch may be gone.

2. Copy the example of the settings:

   ```powershell
   Copy-Item .env.example .env
   ```

3. Replace every `<...>` in `.env`: the time zone, the license of SQL Server, and the passwords. The comments say what each one
   needs. Git ignores this file. This command lists what is left, and nothing when you are done:

   ```powershell
   Select-String -Path .env -Pattern '^[A-Z_]+=<'
   ```

4. Build the images and start everything. The first time takes about ten minutes. The command returns when every container is healthy:

   ```powershell
   docker compose up --build --detach --wait
   ```

5. Look at the containers. `sqlserver`, `keycloak`, `clamav` and `host` are healthy. `sqlserver-init` and `migrator` did their work and
   ended with 0:

   ```powershell
   docker compose ps --all
   ```

6. Ask the host. The answer is `Healthy`:

   ```powershell
   Invoke-RestMethod http://localhost:8080/health
   ```

### Stop

The data stays in the volumes, and `docker compose up --detach --wait` brings everything back:

```powershell
docker compose down
```

**Warning:** with `--volumes` the databases, the uploaded files and the log files are deleted for good:

```powershell
docker compose down --volumes
```

## Useful URLs

The ports are the values of `.env.example`.

| What | Address | Port in `.env` | Open to |
|------|---------|----------------|---------|
| Swagger | <http://localhost:8080/swagger> | `HOST_HTTP_PORT` | The network |
| The API | `http://localhost:8080/api/...` | `HOST_HTTP_PORT` | The network |
| OpenAPI document | <http://localhost:8080/openapi/v1.json> | `HOST_HTTP_PORT` | The network |
| Health | <http://localhost:8080/health> | `HOST_HTTP_PORT` | The network |
| Hangfire dashboard | <http://localhost:8082/hangfire> | `HANGFIRE_DASHBOARD_PORT` | This machine only, without a login |
| Website | <http://localhost:5173> | `WEB_HTTP_PORT` | This machine only |
| Keycloak account page | <http://localhost:8081/realms/orderflow/account> | `KEYCLOAK_HTTP_PORT` | This machine only |
| Keycloak console | <http://localhost:8081/admin/> | `KEYCLOAK_HTTP_PORT` | This machine only |

The administrator of the Keycloak console is `KEYCLOAK_ADMIN_USER`. SQL Server and ClamAV have no address outside Docker.

## Test users

| User | Password in `.env` | Can |
|------|--------------------|-----|
| `test-admin` | `TEST_ADMIN_PASSWORD` | Everything a manager can, and manage users and roles |
| `test-manager` | `TEST_MANAGER_PASSWORD` | Manage products, stock and files, see all orders, payments and customers |
| `test-customer` | `TEST_CUSTOMER_PASSWORD` | Register as a customer, order, pay, see its own orders |

They come from the realm file that Keycloak imports on its first start ([ADR-0025](docs/decisions/ADR-0025-keycloak-identity-server.md)).
They are for development: a production realm must not have them. A new user registers on the sign-in page of Keycloak and gets the role
Customer.

## Try it with Swagger

### Sign in

1. Open <http://localhost:8080/swagger>. A lock marks every call that needs a token.
2. Press **Authorize**. The client id `api` is filled in; leave the client secret empty. Press **Authorize** again: the sign-in page of
   Keycloak opens.
3. Sign in as one of the test users. Swagger then sends the token with every call, until the page is reloaded or the token expires
   (five minutes).

To change the user, sign out of Keycloak first, on its [account page](http://localhost:8081/realms/orderflow/account), or use a private
window. **Logout** in Swagger only forgets the token, so Keycloak would sign the same user in again.

### From an empty database to a paid order

The database starts without products. As `test-manager`:

1. `POST /api/products/categories`. Keep the `id` of the answer:

   ```json
   { "name": "Books" }
   ```

2. `POST /api/products`, with the id of the category. Keep the `id` of the product:

   ```json
   {
     "sku": "BOOK-1",
     "name": "Domain-Driven Design",
     "categoryId": "<category id>",
     "prices": [ { "amount": 45.50, "currency": "USD" } ]
   }
   ```

3. `POST /api/products/stock`:

   ```json
   { "productId": "<product id>", "onHand": 10 }
   ```

4. `GET /api/products/search` with `Text` = `domain`. It finds the product, and it needs no token.

As `test-customer`:

5. `POST /api/customers`. Do this before the first order. Without it an order answers 404, and it still uses the one order of the minute:

   ```json
   {
     "name": "Test Customer",
     "email": "customer@example.com",
     "address": { "street": "1 Main Street", "city": "Amman", "countryCode": "JO" }
   }
   ```

6. `POST /api/orders`. The answer has the number `ORD-<year>-000001`, the total 91.00 and the status 2 (Confirmed: the stock is reserved):

   ```json
   {
     "currency": "USD",
     "deliveryAddress": { "street": "1 Main Street", "city": "Amman", "countryCode": "JO" },
     "items": [ { "productId": "<product id>", "quantity": 2 } ]
   }
   ```

7. Send the same order again at once: 429, one order per user per minute.
8. `POST /api/payments` within 15 minutes, with the id of the order. The status 2 means that the money was collected:

   ```json
   { "orderId": "<order id>" }
   ```

9. `GET /api/orders/mine`: the order has the status 3 (Paid).
10. `GET /api/orders`: 403, because it is for the staff. Without a token it is 401. With the header `Accept-Language: ar` the message
    is in Arabic.

The numbers of every status and their names are in the OpenAPI document. Orders made from Swagger have the source Api, because the
token belongs to the client `api`.

### Files

`POST /api/files` uploads a file for a record, as an administrator or a manager. The form has `ModuleName` (`Catalog` or `Orders`),
`EntityName` (`Product` or `Order`), `EntityId` and `File`. PNG, JPEG, GIF and PDF are allowed, up to 5 MB, five uploads per user per
minute. The answer comes after the virus scan.

`PUT /api/products/{id}/image` with the id of the file makes it the image of the product, and `GET /api/files/{id}/content` downloads
it. The image of a product needs no token.

### A payment that fails

The simulated provider says yes to everybody. To see the other answers, set its outcome to `Failure` or `Timeout` in a file
`docker-compose.override.yml`, and run `docker compose up --detach --wait` again:

```yaml
services:
  host:
    environment:
      Payments__SimulatedProvider__Outcome: Failure
```

A declined payment has the status 3 and the order keeps waiting: `POST /api/payments/{id}/attempts` tries again. Without an answer the
API returns 503, and a job finds out later what became of the money. Delete the file and run the command again to go back.

## The background jobs

Hangfire runs inside the host. **Recurring Jobs** in the [dashboard](http://localhost:8082/hangfire) lists the schedules, and
**Trigger now** runs one at once.

| Job | When | What it does |
|-----|------|--------------|
| `release-expired-reservations` | Every 5 minutes | Releases the stock of orders that were not paid within 15 minutes, and cancels them |
| `finish-abandoned-payments` | Every 5 minutes | Finishes payments whose provider did not answer |
| `update-exchange-rates` | Every hour, and when the host starts | Stores the exchange rates of [Frankfurter](https://frankfurter.dev/), for prices in a currency that a product does not have |
| `mark-stale-pending-files` | Every hour | Marks uploads that never ended as Failed |

A run that was skipped, because the same job was still running, is listed under **Deleted**: Hangfire has no other state for it.

## Decisions and risks

Every decision has an ADR, made by Karam. The full list of risks is in [docs/risks.md](docs/risks.md).

| Topic | Decisions |
|-------|-----------|
| Stock, orders and payments | [0001](docs/decisions/ADR-0001-stock-reservation.md) stock reservation, order life and payments, [0002](docs/decisions/ADR-0002-duplicate-orders-rate-limiting.md) one order per minute, [0024](docs/decisions/ADR-0024-order-number-format.md) order number, [0026](docs/decisions/ADR-0026-categories-and-active-products.md) categories and active products, [0027](docs/decisions/ADR-0027-order-and-customer-rules.md) rules of orders and customers |
| Data | [0003](docs/decisions/ADR-0003-money-and-currencies.md) money, [0004](docs/decisions/ADR-0004-server-local-time.md) local time, [0005](docs/decisions/ADR-0005-no-deletion-soft-delete-only.md) soft delete only, [0010](docs/decisions/ADR-0010-guid-identifiers.md) Guid keys, [0016](docs/decisions/ADR-0016-nullable-audit-columns.md) audit columns, [0029](docs/decisions/ADR-0029-sql-login-of-the-application.md) SQL login |
| Queries | [0006](docs/decisions/ADR-0006-paging.md) paging, [0007](docs/decisions/ADR-0007-iqueryable-and-executer.md) IQueryable, [0014](docs/decisions/ADR-0014-product-search-like-prefix.md) product search |
| Structure | [0017](docs/decisions/ADR-0017-shared-projects.md) shared projects, [0018](docs/decisions/ADR-0018-no-cqrs-no-mediatr.md) no CQRS and no MediatR, [0020](docs/decisions/ADR-0020-one-solution-and-payments-infrastructure.md) one solution, [0022](docs/decisions/ADR-0022-naming-and-solution-layout.md) names and layout, [0028](docs/decisions/ADR-0028-own-input-validators.md) own validators |
| Jobs and files | [0008](docs/decisions/ADR-0008-hangfire-in-host-and-job-rules.md) Hangfire, [0009](docs/decisions/ADR-0009-hangfire-dashboard-localhost-only.md) its dashboard, [0011](docs/decisions/ADR-0011-file-storage-naming-and-access.md) files on disk, [0012](docs/decisions/ADR-0012-upload-safety-and-consistency.md) safe uploads |
| API, identity and logs | [0013](docs/decisions/ADR-0013-request-source-from-client-id.md) request source, [0015](docs/decisions/ADR-0015-swagger-in-every-environment.md) Swagger, [0021](docs/decisions/ADR-0021-errors-translations-and-errordto.md) errors and texts, [0025](docs/decisions/ADR-0025-keycloak-identity-server.md) Keycloak, [0030](docs/decisions/ADR-0030-log-files-of-the-host.md) log files |
| Way of working | [0019](docs/decisions/ADR-0019-git-pull-requests-squash.md) branches and pull requests, [0033](docs/decisions/ADR-0033-vue-frontend-is-phase-2.md) order of the phases (it replaces [0023](docs/decisions/ADR-0023-phase-order.md)), [0031](docs/decisions/ADR-0031-test-tools-and-minimal-ci.md) test tools and minimal CI, [0032](docs/decisions/ADR-0032-choices-made-while-building-phase-1.md) the choices made while building |

Risks that are accepted in this phase:

- **The rate limit is not idempotency.** A retry after the minute makes a second order.
- **Local time.** When the clock changes for summer or winter, a reservation can end an hour early or late.
- **Nothing is deleted.** The database and the files only grow. There is no backup yet (R-044, Phase 6).
- **Swagger is open in every environment.** It is tested again in Phase 7.
- **Version 7 Guids do not reduce the fragmentation in SQL Server.** Measured with one million rows
  ([numbers](docs/golden-rule-tests.md)).
- **CI came before its phase.** The plan has it in Phase 6. A minimal one, build and test only, runs since the first milestone, by
  decision of Karam.

What the code does not do yet, or does differently from what one may expect, is under "Known gaps in the code" in
[docs/project-state.md](docs/project-state.md).

## Tests

The tests need the .NET 10 SDK and a running Docker. They start their own SQL Server, Keycloak and ClamAV containers, and touch neither
your Compose containers nor your data:

```powershell
dotnet test --solution OrderFlow.sln --configuration Release
```

It takes about six minutes, the first time longer. One test is skipped on purpose: the insert of one million rows runs on demand.

| Project | What it proves |
|---------|----------------|
| `OrderFlow.Domain.Tests` | The rules of the aggregates, without a database |
| `OrderFlow.Application.Tests` | The use cases, most of them on a real SQL Server |
| `OrderFlow.EntityFrameworkCore.Tests` | Mapping, indexes, audit, soft delete, and many orders for the last unit |
| `OrderFlow.HttpApi.Host.Tests` | The whole host over HTTP: errors, languages, permissions, limits, jobs, files, logs |
| `Identity.Infrastructure.Tests` | Sign-in and user management against a real Keycloak |
| `Payments.Infrastructure.Tests`, `Catalog.Infrastructure.Tests`, `Shared.Infrastructure.Tests` | The adapters of the payment provider, the exchange rates, the disk and ClamAV |
| `OrderFlow.Architecture.Tests` | The references between the projects, the golden rules, the Docker files |

The website has tests of its own, which need Node. `npm run test:e2e` in the folder `web` tries the whole system in a real browser
([docs/commands.md](docs/commands.md), "Website").

[docs/golden-rule-tests.md](docs/golden-rule-tests.md) names the test behind each golden rule. More commands, such as one project, one
class or a new migration, are in [docs/commands.md](docs/commands.md).

## Docker concepts in this phase

| Concept | Where | What it gives |
|---------|-------|---------------|
| Multi-stage build | [Dockerfile of the host](src/OrderFlow.HttpApi.Host/Dockerfile) | The SDK builds, the final image has only the runtime and the application |
| Layer cache | The same file: project files first, then `restore`, then the code | A change of the code does not download the packages again |
| Cache mount | `RUN --mount=type=cache` in both Dockerfiles | The packages survive a build that fails, and both images share them |
| Build context at the root | `context: .` and [.dockerignore](.dockerignore) | One image can use many projects, and `.env` never enters it |
| A user that is not root | `USER` in both Dockerfiles | A broken application does not own the container |
| Named volumes | `sqldata`, `filesdata`, `hostlogs`, `clamdata` | Data that survives a new container. The folders are made in the image, with the right owner |
| One-shot containers | `sqlserver-init`, `migrator` | Work that must end before the host starts |
| Health and order | `healthcheck`, `depends_on` | "Started" is not "ready": the host waits for healthy, and for a migrator that ended with 0 |
| Settings from outside | [.env.example](.env.example) | The same image runs everywhere, and Compose stops when a value is missing |
| Memory limits | `mem_limit` | One container cannot take the memory of the others |
| Ports | `127.0.0.1:` in front of a port | The dashboard and Keycloak answer only on this machine |
| Log limits | `logging` | The output of a container cannot fill the disk |
| A calm stop | `stop_grace_period` | A running job gets its time to finish |
| One time zone | `TZ` in every container | The same time in the database, the logs and the jobs |

The memory of each container against its limit:

```powershell
docker stats --no-stream $(docker compose ps --quiet)
```

The layers of an image, the newest first:

```powershell
docker history orderflow-host:local
```

The user inside the container, which is not root:

```powershell
docker compose exec host id
```

The time of each container:

```powershell
foreach ($name in 'sqlserver', 'keycloak', 'clamav', 'host') { "$name $(docker compose exec $name date '+%F %T %z')" }
```

The log of the host:

```powershell
docker compose logs --tail 50 --follow host
```

### Watch a job survive a stop

The real jobs take milliseconds, so the first command holds a table lock for 25 seconds and makes one wait. It changes nothing: it ends
with a rollback. Requests that read file records wait too, so do this on a development machine only.

1. In a first PowerShell window:

   ```powershell
   docker compose exec sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P `$MSSQL_SA_PASSWORD -d OrderFlow -Q 'DECLARE @wait datetime = DATEADD(second, 25, 0); BEGIN TRANSACTION; ALTER TABLE FileRecords ADD ShutdownCheck int NULL; WAITFOR DELAY @wait; ROLLBACK'"
   ```

2. At once, in the dashboard: **Recurring Jobs**, select `mark-stale-pending-files`, **Trigger now**. The job is under **Processing**.
3. In a second window, before the 25 seconds are over. The command returns only when the job has finished:

   ```powershell
   docker stop orderflow-microservices-host-1
   ```

4. Look at the end of the log. It has `started`, then `Application is shutting down...`, then `completed`:

   ```powershell
   docker logs --tail 20 orderflow-microservices-host-1
   ```

5. The exit code is 0:

   ```powershell
   docker inspect orderflow-microservices-host-1 --format "{{.State.ExitCode}}"
   ```

6. Start the host again:

   ```powershell
   docker start orderflow-microservices-host-1
   ```

Two harder cases, from the same steps:

- **The job needs longer than `Hangfire:StopTimeout`** (40 seconds): set `Hangfire__StopTimeout: "00:00:05"` for the host in a Compose
  override file. After 5 seconds the log says `interrupted by SqlException`, and the exit code is 0. After `docker start` the same job
  starts again at once.
- **Docker kills the host:** `docker stop -t 1 orderflow-microservices-host-1`. The exit code is 137 and the log has no end. After
  `docker start` the job runs again when `Hangfire:SlidingInvisibilityTimeout` (5 minutes) is over.

The states of the last jobs, to compare. An interrupted job has a second `Processing` under the same `JobId`, and one `Succeeded`. Hangfire
stores these times in UTC:

```powershell
docker compose exec sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P `$MSSQL_SA_PASSWORD -d OrderFlow -W -Q 'SELECT TOP 12 JobId, Name, CreatedAt FROM Hangfire.State ORDER BY Id DESC'"
```

## Troubleshooting

| What you see | Why, and what to do |
|--------------|---------------------|
| `required variable ... is missing a value` | An `.env` from before a pull misses a value. The command below lists every missing name |
| `port is already allocated` | Another program uses the port. Change it in `.env`. With `HOST_HTTP_PORT` also change `API_CLIENT_REDIRECT_URI`, and with `KEYCLOAK_HTTP_PORT` also `KEYCLOAK_PUBLIC_URL` |
| The sign-in page of Keycloak is only in English, in the look of Keycloak | The realm is older than the theme. In the console, realm `orderflow`, "Realm settings": choose the login theme `orderflow` under "Themes", and both languages under "Localization" |
| Keycloak refuses the redirect address | Keycloak reads the realm file only on its first start. After a change of a redirect address in `.env`, change it in the console too, or start from empty volumes |
| `A compatible .NET SDK was not found` | Install an SDK 10.0 from the [.NET download page](https://dotnet.microsoft.com/download/dotnet/10.0). It lives next to the newer ones |
| Nothing runs after a restart of the machine | Docker Desktop must run. Then the four containers start by themselves, unless you stopped them before: `docker compose up --detach --wait` |
| The build stands still at `dotnet restore`, or fails there with `NU1301`, `Name or service not known` or a timeout | A slow or broken connection. Start the same command again: the packages that arrived are kept, so every try gets further |
| `migrator` did not end with 0, and the host does not start | `docker compose logs migrator` names the error. A wrong password shows only after about a minute, because it tries again |
| The password of `sa` is refused | SQL Server takes `SQL_SA_PASSWORD` only when its volume is empty. Use the old password, or start from empty volumes |
| 401 in Swagger after a while | The token lives five minutes. Press **Authorize** again |
| 404 `You are not registered as a customer yet.` | `POST /api/customers` first |
| 409 when you pay | The order is already paid or was cancelled. An unpaid order is cancelled after 15 to 20 minutes |
| 429 | One order, five uploads or five payments per user per minute. The header `Retry-After` says how many seconds are left |
| The browser says "blocked by CORS policy" | The page has another origin than `WEB_ORIGIN` in `.env`. Scheme, host and port must be the same, without a slash at the end. Start the host again after a change |
| 503 for an upload | ClamAV loads its signatures, for about half a minute after its start. Try again |
| The buttons of the Hangfire dashboard do nothing | The host container is new. Reload the page |
| `NU1900` when you build or test | The check for vulnerable packages did not reach nuget.org, and Release takes warnings as errors. Try again with a connection |
| The tests end with a timeout | Docker is not running, or its disk is full |

The values that `.env` misses, marked with `<=`:

```powershell
Compare-Object (Select-String '^[A-Z_]+' .env.example).Matches.Value (Select-String '^[A-Z_]+' .env).Matches.Value
```

## The next phase

**Phase 3, Redis:** caching of products, the cart and translations, with memory limits and an answer for the day that Redis is down. It
starts when Karam has decided its risks: R-007 to R-010 and R-059 in [docs/risks.md](docs/risks.md). Its branch will be `phase-3-redis`.

## The phases

| # | Phase | Branch | Tag | What it adds |
|---|-------|--------|-----|--------------|
| 0 | Foundation | `main` (first commit) | - | Architecture documents, ADRs, glossary, context map, AGENTS.md. No code |
| 1 | Modular monolith | `phase-1-modular-monolith` | `v1-monolith` | The full DDD solution on SQL Server |
| 2 | **Vue.js frontend** (this one) | `phase-2-vue-frontend` | `v2-frontend` | A website with six screens on the API of Phase 1, served by nginx |
| 3 | Redis | `phase-3-redis` | `v3-redis` | Caching of products, cart and translations, with memory limits and fallbacks |
| 4 | RabbitMQ | `phase-4-rabbitmq` | `v4-rabbitmq` | Domain events become integration events, the listener enqueues Hangfire jobs, notifications, invoice PDFs |
| 5 | Services | `phase-5-services` | `v5-services` | Six services and a YARP gateway in one solution, typed clients, one database per service |
| 6 | Production and Seq | `phase-6-production-and-seq` | `v6-production` | CI/CD, registry, Seq logs, OpenTelemetry, backups, index maintenance |
| 7 | Security tests | `phase-7-security-tests` | `v7-security` | The Compose stack and the website tested like an attacker: ZAP, Trivy, authorization and token tests, upload abuse |
| 8 | Performance tests | `phase-8-performance-tests` | `v8-performance` | Load, contention, soak and spike tests on fixed resources, tuning with evidence |

Each phase has its own branch from `main`, reaches `main` through one squashed pull request, and gets its tag after the merge. The README on
`main` describes the latest merged phase; the earlier ones stay in the tags. The loop of every phase is in [AGENTS.md](AGENTS.md).

## Documentation

| Path | What it holds |
|------|---------------|
| [docs/commands.md](docs/commands.md) | The commands to build, test, run and add a migration |
| [docs/project-state.md](docs/project-state.md) | Where the work stands now: branches, milestones, next step, open questions, known gaps |
| [docs/risks.md](docs/risks.md) | The risk register: every risk, its status, and the decision or the options |
| [docs/decisions/](docs/decisions/) | The decisions (ADRs). One is never edited away: a new one supersedes it |
| [docs/decisions-summary.md](docs/decisions-summary.md) | One line for each decision |
| [docs/frontend.md](docs/frontend.md) | The rules for the code of the website |
| [docs/glossary.md](docs/glossary.md) | The language of each context |
| [docs/context-map.md](docs/context-map.md) | The contexts and their relationships |
| [docs/event-storming.md](docs/event-storming.md) | Domain events, commands and aggregates (draft) |
| [docs/phase-2-preparation.md](docs/phase-2-preparation.md) | What the frontend finds in the API, what is missing, and what must be decided first |
| [docs/indexes.md](docs/indexes.md) | Every index, its properties and the query it serves |
| [docs/golden-rule-tests.md](docs/golden-rule-tests.md) | The golden rules, the tests that protect them, and the findings of the last review |
| [docs/orderflow-phases-plan.pdf](docs/orderflow-phases-plan.pdf) | The working plan, phase by phase |
| [docs/docker-learning-project-plan.pdf](docs/docker-learning-project-plan.pdf) | The long reference plan (architecture, risks, patterns) |

[AGENTS.md](AGENTS.md) holds the golden rules, the conventions and the workflow. Every AI tool that works in this repository must follow it.

## License

No license. All rights reserved. The code is published for reading and reference only.
