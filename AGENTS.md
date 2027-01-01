# AGENTS.md

Instructions for AI tools working in this repository. Read this file first, every session. Detail lives
in `docs/`; this file links to it instead of copying it.

## Project state

[docs/project-state.md](docs/project-state.md) is the open book of the project: the working branch, the base
branch, the last finished milestone, the next step and the questions waiting for Karam. Its content is
imported here:

@docs/project-state.md

- **Start of a session:** if the content is not shown above, read the file before anything else. Compare its
  branches with `git status` and `git log`. If they differ, Git is right: correct the file and tell Karam.
- **When Karam asks where we are** (for example "وين كنا؟", "أين كنت؟", "ما آخر ما وصلنا إليه؟", "ما المرحلة؟"):
  read the file again, check it with `git status` and `git log`, then answer at once in Arabic, without asking
  back. Say, in this order: the phase and the current milestone, the last thing finished, what is in progress
  or not committed, the working branch and its base branch, the next step, and what waits for Karam.
- **During the work:** update the file in the same turn as the change, not at the end of the session. Update it
  when a branch, commit, push or pull request changes, when a step or milestone starts or finishes, when Karam
  decides something, when a question or a gap appears or closes, and after a full build and test run.
- Write only what is verified. Keep it short: replace old text, and keep 15 lines in the log.
- Never put secrets in it. A decision still needs its ADR; this file only points to it.
- It is committed with the work it describes, not in commits of its own.

## Project summary and current phase

OrderFlow is an order-management reference system built with full DDD on .NET 10, SQL Server and
Docker, delivered phase by phase (see [README.md](README.md)).

- **Current phase: 2 (Vue.js frontend).** Started by Karam. Branch `phase-2-vue-frontend`.
  Phase 0 (foundation) and Phase 1 (modular monolith, tag `v1-monolith`) are done.
- **Next phase: 3 (Redis).** Not started. It starts only when Karam says so.
- Bounded contexts: Orders, Catalog, Customers, Payments, Notifications, Identity, Files
  ([context map](docs/context-map.md), [glossary](docs/glossary.md)).
- **Decisions:** one line per ADR in [docs/decisions-summary.md](docs/decisions-summary.md), all by Karam. Read it before you plan or change anything. Risks and open points: [docs/risks.md](docs/risks.md).

## The 20 golden rules

1. Controllers contain no logic. They bind a DTO, call one Application Service method and return the result.
2. All logic lives in Application Services, Domain Managers and the domain model.
3. All database access goes through repositories. DbContext is injected nowhere else. Reads use IQueryable, executed through IAsyncQueryableExecuter.
4. Everything shared between projects lives in Domain.Shared.Layer.
5. Every DTO lives in its proper place: Application.Contracts for a context, Domain.Shared.Layer for generic ones. The Domain never sees a DTO.
6. Mapping uses Mapster, only inside Application Services.
7. NuGet versions are declared once, in Directory.Packages.props.
8. No hard-coded values: Options, constants, enums, and the Translations table for messages.
9. Log generously and structurally ([LoggerMessage], ILogger<T>). Never log secrets.
10. Memory-conscious and best practice by default. Measure before micro-optimizing.
11. No phase starts before its risks have a written decision (an ADR) made by me.
12. All background work runs as Hangfire jobs, inside the Host. Jobs are thin and idempotent.
13. Every identifier is a Guid.
14. No file content in the database. Files live on the server under a unique name, linked to their record.
15. Index the key columns and define their properties. Every list or search query names its index.
16. Every request has a source (Web, Mobile, Api) taken from the client_id claim in the JWT.
17. Swagger is available in every environment, with a Bearer Authorize button.
18. Every phase has its own branch and its own README. Pull Requests are squashed into main.
19. Six audit columns on every table, defined once in Entity: CreatorId, CreationTime, LastModifierId, LastModificationTime, DeletedBy, DeletedAt. All nullable. Soft delete only.
20. No try/catch unless something is actually handled. One shared handler turns every error into an ErrorDto (a code and a message from the Translations table).

"Me" in rule 11 is Karam, the owner of this repository.

## Solution structure

One solution: `OrderFlow.sln`.

Common projects:

| Project | Holds |
|---------|-------|
| `Domain.Shared.Layer` | Base types (Entity with audit columns, AggregateRoot, ValueObject), abstractions (repositories, unit of work, IAsyncQueryableExecuter, IRequestContext, IFileStorage, IFileScanner, ICacheService, IMessagePublisher, IFileOwnerAccessChecker), shared DTOs, integration events, constants, ErrorCode, ErrorDto, ErrorException, MessageKey |
| `Shared.AspNetCore` | Shared middleware for every host: error handling, CorrelationId, request context, language |
| `Shared.Infrastructure` | Redis, RabbitMQ, file storage and virus scanner adapters, written once |

Per context, the same set: `.Domain.Shared`, `.Domain`, `.Application.Contracts`, `.Application`,
`.EntityFrameworkCore`, `.HttpApi`, `.HttpApi.Client`, `.HttpApi.Host`, `.DbMigrator`.

- Phase 1 uses the prefix `OrderFlow.*` for one set, with the contexts as modules (folders).
- Phase 5 splits it into Identity, Catalog, Orders, Payments, Notifications and Files, plus `Gateway`.
- Payments also has `Payments.Infrastructure` (the payment provider adapter), Identity has
  `Identity.Infrastructure` (the Keycloak Admin API adapter, ADR-0025), and Catalog has `Catalog.Infrastructure` (the exchange rates, ADR-0044).
- `OrderFlow.Domain.Shared` (per context) is not `Domain.Shared.Layer` (common). Do not mix them.

Project reference rules (checked by architecture tests):

- `HttpApi` and `HttpApi.Client` reference only `Application.Contracts`.
- `Domain` references only the two Domain.Shared projects (its context's `.Domain.Shared` and `Domain.Shared.Layer`).
- `EntityFrameworkCore` references `Domain`, never `Application`.
- `HttpApi.Host` is the only project that knows everything.
- `Domain`, `Application`, `Application.Contracts` and `HttpApi.Client` never reference the Redis or RabbitMQ packages.

## Naming and code conventions

Enforced by [.editorconfig](.editorconfig) where possible.

- File-scoped namespaces. Nullable reference types enabled (set in `Directory.Build.props`, Phase 1).
- PascalCase for types, methods and properties. camelCase for locals and parameters.
  `_camelCase` for private fields, except `private static readonly` fields, which are PascalCase like
  constants. `I` prefix for interfaces. `Async` suffix for async methods.
- Suffixes: `AppService` (Application Service), `Manager` (Domain Manager), `Repository`,
  `Dto`, `IntegrationEvent`, `Options` (configuration classes, each with a `SectionName` constant).
- Constants classes instead of literals: `MessageKeys`, `Modules`, `IndexNames`, `RateLimitPolicies`,
  `ApiHeaders`, `AuditColumns`, role, claim and policy names (all in Domain.Shared.Layer or the
  context's `.Domain.Shared`).
- Enums stored in the database have explicit numbers that are never reordered.
- Index names use `IX_` and `UX_` prefixes, live in `IndexNames`, and are recorded in [docs/indexes.md](docs/indexes.md).
- Code and names follow the [glossary](docs/glossary.md). When the language changes, the code changes.
- Domain: small aggregates, invariants in the root, no public setters, business-named methods,
  other aggregates referenced by Guid only, one repository per aggregate root.
- Errors: throw `ErrorException(ErrorCode, MessageKey, args)`. The Domain never sets an HTTP status
  or writes a message text.
- Read the time through `TimeProvider` (server local time, ADR-0004), so it stays testable.

## Frontend rules

The website lives in `web/`. This is the short form: read [docs/frontend.md](docs/frontend.md), the rules in full, before any work there. The session rules below hold too.

- **No business rules:** the backend enforces everything. UI permissions only hide what a role cannot use (R-035).
- **No hard-coded text:** every visible string is a vue-i18n key, in Arabic and English. Errors show the message of the API; our own text, by `ErrorCode`, only without a message or an answer (ADR-0040).
- **No hard-coded values:** API paths, timeouts, page sizes and limits live in one config module.
- **API client:** generated from the OpenAPI document, never edited. Never call `fetch` for the API outside the one HTTP layer.
- **Token:** in memory only, never logged or stored elsewhere (R-032). **No secrets:** everything in the bundle is public.
- **One UI kit,** for every component: Vuetify 4 (R-072, ADR-0042). No second kit, no custom CSS for what the kit does. The direction follows the language, and every screen is tested in Arabic and English. Logical CSS properties (start/end, not left/right).
- **Packages:** check versions and APIs in the current documentation (its MCP if installed), or say so and leave a TODO. Pin versions, commit the lock file, add no package that Karam did not approve in the prompt.
- **TypeScript strict:** no `any` and no `!` without a comment that says why. Official Vue style guide, and `eslint-plugin-vue` with its recommended strict set.
- **Components:** `<script setup lang="ts">`, typed props and emits, one responsibility, smart ones separate from presentational ones, under about 200 lines.
- **Logic** that is used twice or is not about drawing: a composable (`useXxx`) with a unit test. Templates have simple conditions only.
- **State:** local in the component. Pinia only for what screens share (session, language). Server data has one source of truth: TanStack Query (ADR-0043).
- **Safe page:** no `v-html`, no HTML from server text (exceptions: written approval of Karam). No inline scripts or styles, for a strict Content-Security-Policy.
- **Requests:** routes lazy-loaded per screen. Cancel requests when a screen is left. None in a loop, or in a watcher without a guard.
- **Done includes accessibility** (labels, keyboard, visible focus, roles, contrast, nothing only in colour) **and performance** (bundle size, images sized and lazy-loaded, paged lists).
- **Less code:** prefer deleting. No premature abstraction, no unused or commented-out code.
- **Tests** with the code, of behaviour: queries by role and text, not by CSS class or internal state. Finish with the real output of lint, type check, unit tests and build.
- **End of every B prompt, before the commit:** review the changed files against every rule here, and list each violation with file and line in the report.

## Workflow

Phases (ADR-0033): 1 modular monolith, 2 Vue.js frontend, 3 Redis, 4 RabbitMQ, 5 services, 6 production and Seq,
7 security tests, 8 performance tests. From Phase 3 on, a phase also builds the frontend changes that it needs.

The loop for every phase:

1. **Decide:** every risk of the phase has an Accepted ADR in `docs/decisions/` (made by Karam).
2. **Branch:** `phase-N-<name>` from `main` (for example `phase-1-modular-monolith`).
3. **Build:** the milestones in order; each milestone ends with its tests.
4. **Document:** the phase README, the ADRs, `docs/indexes.md`, the glossary, the context map.
5. **Prove it:** clone the branch into a new folder and follow the README literally. Fix every failing step.
6. **Merge:** one Pull Request, reviewed against the checklist, squashed into `main`.
7. **Tag:** `v1-monolith`, `v2-frontend`, `v3-redis`, `v4-rabbitmq`, `v5-services`, `v6-production`, `v7-security`, `v8-performance`.

README per phase: each phase branch has its own root README (what the phase adds, architecture
diagram in Mermaid, how to run it, URLs, test users from `.env`, Swagger steps, links to the phase's
ADRs, tests, Docker concepts, troubleshooting, links to the previous and next phase). No secrets in a
README; point to `.env.example`.

Pull Request checklist:

- [ ] The golden rules hold (architecture tests green).
- [ ] All tests green: domain unit tests, integration tests on a real SQL Server container, architecture tests.
- [ ] `docker compose up` works from a clean clone; memory checked with `docker stats`.
- [ ] The phase README is written, tested from a clean clone, and links the phase's ADRs.
- [ ] The ADRs, `docs/indexes.md`, the glossary and the context map are updated.
- [ ] No secrets in the repository (only `.env.example`).

## Session rules

These rules apply to every working session. "Me" and "my" mean Karam.

- Reply to me in Arabic. Write every file in English.
- Do only the current prompt. Do not add features outside the plan. If something seems missing, ask.
- **Never decide an open risk yourself.** If something is Open or not covered by AGENTS.md, docs/risks.md or the ADRs, stop, list the options and ask me.
- **Never start a phase before its risks have an Accepted ADR.**
- **Do not invent decisions.** If it is not in an ADR or the plans, mark it Open and ask.
- If AGENTS.md, the ADRs, the PDFs and a request disagree, list the disagreement and ask me; do not choose silently.
- Do not guess package versions or library APIs. Check the current documentation. If you cannot check, say so and leave a TODO.
- Keep every golden rule. Nothing hard-coded: Options, constants, enums.
- Write the tests together with the code of each milestone.
- NuGet versions only in Directory.Packages.props.
- Small commits with clear messages. Never push, add remotes, or create branches or tags unless I ask. Never force push.
- Finish with the real output of dotnet build, dotnet test, and docker compose up --build when it applies. No summaries of output.
- Every prompt ends with a report in Arabic: what you built, what you did not do, every deviation from the plan, every assumption, and what you need from me. Then stop.
- A prompts (Build) stop for my review and do not commit. B prompts (Prove) end with a commit.
- Phase branch: phase-2-vue-frontend (the working branch is in docs/project-state.md). Plan: docs/orderflow-phases-plan.pdf. Reference: docs/docker-learning-project-plan.pdf (read only the section you need).

## Commands

Run them in the folder of the repository. More, such as one test class or a log: [docs/commands.md](docs/commands.md).

| What | Command |
|------|---------|
| Build | `dotnet build OrderFlow.sln --configuration Release` |
| Test (Docker must run) | `dotnet test --solution OrderFlow.sln --configuration Release` |
| Test one project | `dotnet test --project test/OrderFlow.Domain.Tests --configuration Release` |
| Run | `docker compose up --build --detach --wait` |
| Stop, keep the data | `docker compose down` |
| Install the EF tool | `dotnet tool install dotnet-ef --version 10.0.16 --tool-path <folder>` |
| Add a migration | `<folder>/dotnet-ef migrations add <Name> --project src/OrderFlow.EntityFrameworkCore --startup-project src/OrderFlow.EntityFrameworkCore` |

Never run `docker compose down --volumes` without asking Karam: it deletes the data.
