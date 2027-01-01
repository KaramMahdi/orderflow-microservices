# Phase 1: modular monolith

The description of the pull request `phase-1-modular-monolith` into `main`, to be squashed (ADR-0019). Tag after the merge: `v1-monolith`.

## Summary

One application with all seven contexts, built with full DDD on .NET 10 and SQL Server, that follows the 20 golden rules. A clean clone
reaches a running system with `docker compose up --build --detach --wait` and the README alone.

- **Orders and stock:** an order reserves its stock with one conditional UPDATE, so the last unit is sold once. A reservation that is not
  paid within 15 minutes is released by a job.
- **Payments** with a simulated provider: yes, no, or no answer. A late payment is refunded, and a job finishes what stayed open.
- **Files** on a volume, checked by signature, scanned by ClamAV, served to whoever may see the record.
- **Sign-in** with Keycloak, three roles, a policy on every endpoint, Swagger with an Authorize button.
- **Errors** as a code and a message in Arabic or English, from a table.
- **Operations:** Hangfire inside the host with its dashboard on localhost only, structured logs, rate limits, six audit columns, soft delete.
- **Docker:** six containers (four that run, two that do one job), named volumes, health checks, memory and log limits, no root user.

## Decisions

33 ADRs, all by Karam: [docs/decisions/](../decisions/). Every risk of Phase 1 is decided ([docs/risks.md](../risks.md)). The ones that
shape the phase:

- Stock by a reserved counter and movements (0001), one order per user per minute instead of idempotency (0002), money as decimal with one
  currency per order (0003), server local time (0004), nothing is deleted (0005).
- `IQueryable` from repositories (0007), no CQRS and no MediatR (0018), Hangfire inside the host (0008), files on disk with ClamAV (0011, 0012).
- Keycloak instead of ASP.NET Identity (0025), a Translations table and an `ErrorDto` with two fields (0021).
- The choices made while building (0032), and the new order of the phases (0033).

## Deviations from the plan

| Plan | What was built | Where |
|------|----------------|-------|
| ASP.NET Identity, our own JWT, a login endpoint | Keycloak with Authorization Code and PKCE, a project `Identity.Infrastructure`, and an endpoint that manages users and roles | ADR-0025 |
| The migrator seeds the test users | They are in the Keycloak realm file | ADR-0025 |
| A payment that is not made marks the movement as Failed | A declined payment keeps the order and its reservation, and can be tried again. Only the expiry job marks it as Failed | ADR-0001 |
| Two jobs | A third one finishes payments whose provider did not answer | ADR-0001 |
| Domain events are dispatched after a save | They are raised and not dispatched, until Phase 4 | ADR-0032 |
| GitHub Actions in Phase 6 | A minimal CI, build and test, since the first milestone | ADR-0031 |
| One pull request per phase | Also one per milestone, squashed into the branch of the phase | ADR-0019 |
| Version 7 Guids, to fragment less | Used, but with one million rows the fragmentation was the same as with random ones (about 99.3 %). Accepted | ADR-0010 |
| The one-million-row test runs with the others | It runs on demand | ADR-0031 |
| The index list of the reference | Four of ASP.NET Identity were not needed, some were added, and two that nothing read were dropped | [indexes.md](../indexes.md) |
| The order of the phases in ADR-0023 | The Vue.js frontend is Phase 2 | ADR-0033 |

## Test report

`dotnet test --solution OrderFlow.sln --configuration Release`, run in the clean clone: 1298 tests, **1297 passed, 0 failed, 1 skipped**
(the one-million-row insert, which runs on demand), in 6 minutes 15 seconds. The Release build has no warning.

| Project | Passed |
|---------|--------|
| `OrderFlow.HttpApi.Host.Tests` | 402 |
| `OrderFlow.Domain.Tests` | 338 |
| `OrderFlow.Architecture.Tests` | 209 |
| `OrderFlow.Application.Tests` | 147 |
| `OrderFlow.EntityFrameworkCore.Tests` | 114, and 1 skipped |
| `Identity.Infrastructure.Tests` | 50 |
| `Shared.Infrastructure.Tests` | 25 |
| `Payments.Infrastructure.Tests` | 12 |

The proof from a clean clone, 2026-12-28, on Windows with Docker Desktop:

- The clone was made from the local repository, because the last commits were not pushed. It had its own Compose project and image
  names, so that the containers and the data of Karam stayed as they were. Everything else was done as the README says.
- **The first two starts failed:** the connection broke while the images downloaded their packages, and each try began from nothing. The
  packages now live in a build cache that survives a failed build. The next start ended with 0 after 444 seconds, with nothing in the
  cache: four containers healthy, two ended with 0. A second clone, with the final files, started at the first try after 157 seconds.
- The walkthrough was clicked in Chrome, from an empty database to a paid order: sign-in through Keycloak, change of the user, category,
  product, stock, search, customer, order, 429, payment, file upload, image, download, the message in Arabic.
- A declined payment, a provider without an answer, the job that survives `docker stop`, and `down` and `up` with the data still there.
- Memory after the start: ClamAV 953 MB of 3 GB, SQL Server 1.2 GB of 2 GB, Keycloak 759 MB of 1 GB, host 138 MB of 512 MB.

Not proven: a real restart of the machine, Linux or macOS, most rows of "Troubleshooting", and the new migration on a database that has data.

## Known limits

The full list is under "Known gaps in the code" in [docs/project-state.md](../project-state.md). The most important:

- The rate limit is not idempotency: a retry after the minute makes a second order. `Retry-After` always says 60 seconds.
- A change of the stock by hand can lose a sale that completes in the same moment.
- A refund that the provider refuses is tried for ever, and nobody is told.
- There is no backup (R-044), no TLS between the containers, and Compose runs the host in `Development`. Not for production.
- The realm file brings test users, one of them an administrator, to every environment that imports it.
- Swagger is open in every environment (ADR-0015). The dashboard has no login and is protected by its address only (ADR-0009).
- The system has not been attacked or measured yet: Phases 7 and 8.
- `docker compose up` from an older `.env` stops when a new value is missing, and says which one.

## Checklist

- [x] The golden rules hold (architecture tests green)
- [x] All tests green, integration tests on a real SQL Server
- [x] `docker compose up` works from a clean clone; memory checked with `docker stats`
- [x] The README is written, tested from a clean clone, and links the ADRs
- [x] ADRs, `docs/indexes.md`, glossary and context map updated
- [x] No secrets in the repository, only `.env.example`

What must be decided before Phase 2 is in [docs/phase-2-preparation.md](../phase-2-preparation.md).

🤖 Generated with [Claude Code](https://claude.com/claude-code)
