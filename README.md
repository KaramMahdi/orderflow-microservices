# OrderFlow

OrderFlow is an order-management reference project built with full Domain-Driven Design on .NET 10,
SQL Server and Docker. The domain is kept small on purpose (products, stock, customers, orders,
payments, notifications, files), so the effort goes into architecture, infrastructure and Docker, not
into business rules.

The project is delivered phase by phase. Each phase adds one new thing on top of the previous one,
and no phase starts before its risks have a written decision (an ADR).

> **Current state: Phase 1 (modular monolith), in progress.** Phase 0 (foundation) is done: the
> architecture documents and the instructions for AI tools. Source code starts in this phase.

## Stack

.NET 10 (ASP.NET Core, EF Core), full DDD, SQL Server, Docker Compose, Keycloak, Hangfire, Mapster,
Serilog, ClamAV, and later Redis (Phase 2), RabbitMQ (Phase 3), YARP (Phase 4) and Seq (Phase 5).

## Phases

| # | Phase | Branch | Tag | What it adds |
|---|-------|--------|-----|--------------|
| 0 | Foundation | `main` (first commit) | - | Architecture documents, ADRs, glossary, context map, AGENTS.md. No code |
| 1 | Modular monolith | `phase-1-modular-monolith` | `v1-monolith` | Full DDD solution on SQL Server: Auth, Swagger, error handling, Hangfire, stock reservation, files, rate limiting, indexes, audit columns |
| 2 | Redis | `phase-2-redis` | `v2-redis` | Caching of products, cart and translations, with memory limits and fallbacks |
| 3 | RabbitMQ | `phase-3-rabbitmq` | `v3-rabbitmq` | Domain events become integration events, the listener enqueues Hangfire jobs, notifications, invoice PDFs |
| 4 | Services | `phase-4-services` | `v4-services` | Six services and a YARP gateway in one solution, typed clients, one database per service |
| 5 | Production and Seq | `phase-5-production-and-seq` | `v5-production` | CI/CD, registry, Seq logs, OpenTelemetry, backups, index maintenance |
| 6 | Security tests | `phase-6-security-tests` | `v6-security` | The Compose stack tested like an attacker: ZAP, Trivy, authorization and token tests, upload abuse |
| 7 | Performance tests | `phase-7-performance-tests` | `v7-performance` | Load, contention, soak and spike tests on fixed resources, tuning with evidence |
| 8 | Vue.js frontend (later) | `phase-8-vue-frontend` | - | The website. Not in scope now |

## Branch model

```
main (first commit: architecture + AGENTS.md, no code)
 |
 +-- phase-1-modular-monolith    -- PR (squash) --> main, tag v1-monolith
 +-- phase-2-redis               -- PR (squash) --> main, tag v2-redis
 +-- phase-3-rabbitmq            -- PR (squash) --> main, tag v3-rabbitmq
 +-- phase-4-services            -- PR (squash) --> main, tag v4-services
 +-- phase-5-production-and-seq  -- PR (squash) --> main, tag v5-production
 +-- phase-6-security-tests      -- PR (squash) --> main, tag v6-security
 +-- phase-7-performance-tests   -- PR (squash) --> main, tag v7-performance
 +-- phase-8-vue-frontend        (later, not in scope now)
```

- `main` starts with the architecture and AGENTS.md only.
- Each phase has its own branch, created from `main` after the previous phase is merged.
- Each phase has its own root README that a stranger can follow from a clean clone. After the merge,
  the README on `main` describes the latest merged phase. Earlier READMEs stay in the phase tags.
- Each phase reaches `main` through one Pull Request, squashed into one commit.
- A phase is finished in this order: README written and tested from a clean clone, Pull Request
  merged, then the tag is created.

The loop every phase follows: **Decide** (an ADR for every risk of the phase), **Branch**, **Build**
(milestones in order, each with its tests), **Document**, **Prove it** (follow the README from a clean
clone), **Merge** (Pull Request, squash), **Tag**. See [AGENTS.md](AGENTS.md) for the checklist.

## Run it with Docker

A draft: the full README of the phase comes at its end. The commands are for PowerShell, in the folder of the repository. Docker
needs about 7 GB of memory at most: ClamAV and SQL Server take most of it.

1. Copy the example of the settings:

   ```powershell
   Copy-Item .env.example .env
   ```

2. Replace every `<...>` in `.env`: the time zone, the license of SQL Server, and the passwords. The comments say what each one
   needs. This lists what is left:

   ```powershell
   Select-String -Path .env -Pattern '^[A-Z_]+=<'
   ```

3. Build the images and start everything. It returns when every container is healthy. The first time takes many minutes:

   ```powershell
   docker compose up --build --detach --wait
   ```

4. Look at the containers. `sqlserver`, `keycloak`, `clamav` and `host` are healthy; `sqlserver-init` and `migrator` did their work
   and ended with 0:

   ```powershell
   docker compose ps --all
   ```

After a pull, an existing `.env` can miss a value, and Compose then stops with its name. This lists every missing one (`<=`):

```powershell
Compare-Object (Select-String '^[A-Z_]+' .env.example).Matches.Value (Select-String '^[A-Z_]+' .env).Matches.Value
```

### Look inside

The memory of each container against its limit:

```powershell
docker stats --no-stream $(docker compose ps --quiet)
```

The time of each container. All have the time zone `SERVER_TIMEZONE` ([ADR-0004](docs/decisions/ADR-0004-server-local-time.md)):

```powershell
foreach ($name in 'sqlserver', 'keycloak', 'clamav', 'host') { "$name $(docker compose exec $name date '+%F %T %z')" }
```

The log of one container, here the host. Docker keeps `CONTAINER_LOG_MAX_FILE` files of `CONTAINER_LOG_MAX_SIZE` for each:

```powershell
docker compose logs --tail 50 --follow host
```

### Stop it

The data stays in the volumes, and `docker compose up --detach --wait` brings everything back:

```powershell
docker compose down
```

**Warning:** with `--volumes` the databases, the uploaded files and the log files are deleted for good:

```powershell
docker compose down --volumes
```

## Try it with Swagger

1. Start the system as above.
2. Open <http://localhost:8080/swagger> (the port is `HOST_HTTP_PORT`). A lock marks every call that needs a token.
3. Press **Authorize**. The client id `api` is already filled in; leave the client secret empty. Press **Authorize**
   again: the login page of Keycloak opens.
4. Sign in as `test-admin`, `test-manager` or `test-customer`. The passwords are the `TEST_..._PASSWORD` values of your
   `.env`. Swagger then sends the token with every call, until the page is reloaded or the token expires (five minutes).
5. Call `GET /api/orders`: 200 as an administrator, 403 as `test-customer`, and 401 without a token. Every error has
   the same body: a code and a message, in the language of `Accept-Language`.

To try another role, sign out of Keycloak first: open <http://localhost:8081/realms/orderflow/account> (the port is
`KEYCLOAK_HTTP_PORT`), or use a private window. **Logout** in Swagger only forgets the token, so Keycloak would sign the
same user in again.

The orders made from Swagger have the source Api, because the token belongs to the client `api`. The OpenAPI document
itself is at `/openapi/v1.json`. Decisions: [ADR-0015](docs/decisions/ADR-0015-swagger-in-every-environment.md),
[ADR-0025](docs/decisions/ADR-0025-keycloak-identity-server.md).

## Files

`POST /api/files` uploads a file for a record as an administrator or a manager: a multipart form with `ModuleName` (`Catalog`
or `Orders`), `EntityName` (`Product` or `Order`), `EntityId` and `File`. PNG, JPEG and PDF are allowed, up to 5 MB
(`FileStorage` in `appsettings.json`), and five uploads per user per minute. The answer comes after the virus scan. To show an
image in the catalog, call `PUT /api/products/{id}/image` with the id of the file. `GET /api/files/{id}/content` downloads the file.
While ClamAV loads its signatures, an upload answers 503: try again. To see it, replace the container, upload at once in
Swagger, and again after half a minute:

```powershell
docker compose up --detach --no-deps --force-recreate clamav
```

Decisions:
[ADR-0011](docs/decisions/ADR-0011-file-storage-naming-and-access.md),
[ADR-0012](docs/decisions/ADR-0012-upload-safety-and-consistency.md).

## The background jobs

Hangfire runs inside the host. Its dashboard is at <http://localhost:8082/hangfire> (the port is
`HANGFIRE_DASHBOARD_PORT`), only from the machine that runs Docker, and it asks for no login. **Recurring Jobs** lists the
schedules, and **Trigger now** runs one at once. A run that was skipped, because the same job was still running, is
listed under **Deleted**. Decisions: [ADR-0008](docs/decisions/ADR-0008-hangfire-in-host-and-job-rules.md),
[ADR-0009](docs/decisions/ADR-0009-hangfire-dashboard-localhost-only.md).

### Stop the host while a job runs

The real jobs take milliseconds, so the first command holds a table lock for 25 seconds and makes one wait. It changes
nothing: it ends with a rollback. Requests that read file records wait too, so do this on a development machine only.

1. In a first PowerShell window:

   ```powershell
   docker compose exec sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P `$MSSQL_SA_PASSWORD -d OrderFlow -Q 'DECLARE @wait datetime = DATEADD(second, 25, 0); BEGIN TRANSACTION; ALTER TABLE FileRecords ADD ShutdownCheck int NULL; WAITFOR DELAY @wait; ROLLBACK'"
   ```

2. At once, in the dashboard: **Recurring Jobs**, select `mark-stale-pending-files`, **Trigger now**. The job is under
   **Processing**.
3. In a second window, before the 25 seconds are over:

   ```powershell
   docker stop orderflow-microservices-host-1
   ```

4. The command returns only when the job has finished. Then look at the end of the log and at the exit code, which is 0:

   ```powershell
   docker logs --tail 20 orderflow-microservices-host-1
   ```

   ```powershell
   docker inspect orderflow-microservices-host-1 --format "{{.State.ExitCode}}"
   ```

   The log has `started`, then `Application is shutting down...`, then `completed`.

5. Start the host again, and look at the history of the last jobs. An interrupted job has a second `Processing` under the same
   `JobId`, and one `Succeeded`. Hangfire stores these times in UTC:

   ```powershell
   docker start orderflow-microservices-host-1
   ```

   ```powershell
   docker compose exec sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P `$MSSQL_SA_PASSWORD -d OrderFlow -W -Q 'SELECT TOP 12 JobId, Name, CreatedAt FROM Hangfire.State ORDER BY Id DESC'"
   ```

Two harder cases, from the same steps:

- **The job needs longer than `Hangfire:StopTimeout`** (40 seconds): set `Hangfire__StopTimeout: "00:00:05"` for the host in
  a Compose override file. After 5 seconds the log says `interrupted by SqlException`, and the exit code is 0. After
  `docker start` the same job starts again at once, still with `attempt 1`.
- **Docker kills the host:** `docker stop -t 1 orderflow-microservices-host-1`. The exit code is 137 and the log has no
  end. After `docker start` the job runs again when `Hangfire:SlidingInvisibilityTimeout` (5 minutes) is over.

## Documentation (`docs/`)

| Path | What it holds |
|------|---------------|
| [docs/project-state.md](docs/project-state.md) | Where the work stands now: branches, milestones, next step, open questions |
| [docs/risks.md](docs/risks.md) | The risk register: every risk, its status (Decided or Open), and the decision or the options |
| [docs/decisions/](docs/decisions/) | Architecture Decision Records, one per decision group (ADR-0001 onward) |
| [docs/glossary.md](docs/glossary.md) | The ubiquitous language of each bounded context |
| [docs/context-map.md](docs/context-map.md) | The bounded contexts, their subdomain type and their relationships |
| [docs/event-storming.md](docs/event-storming.md) | Domain events, commands, aggregates and contexts (draft) |
| [docs/indexes.md](docs/indexes.md) | The index catalog: every index, its properties and the query it serves |
| [docs/golden-rule-tests.md](docs/golden-rule-tests.md) | The golden rules, the tests that protect them, and the findings of the last review |
| [docs/orderflow-phases-plan.pdf](docs/orderflow-phases-plan.pdf) | The working plan, phase by phase |
| [docs/docker-learning-project-plan.pdf](docs/docker-learning-project-plan.pdf) | The long reference plan (architecture, risks, patterns) |

The documents grow phase by phase. A decision is never edited away: a new ADR supersedes the old one.

## For AI tools

[AGENTS.md](AGENTS.md) holds the golden rules, the solution structure, the conventions, the
decisions summary and the workflow. Every AI tool working in this repository must follow it.

## License

No license. All rights reserved. The code is published for reading and reference only.
