# Decisions summary

One line per decision (ADR), for a quick look. The ADR itself is what counts. A new ADR gets its line here.

All Accepted, decided by Karam. Full register: [risks.md](risks.md).

- [ADR-0001](decisions/ADR-0001-stock-reservation.md): stock reserved as StockMovements, atomic by a Reserved counter; job every 5 min releases reservations older than 15 min (R-001, R-001b).
- [ADR-0002](decisions/ADR-0002-duplicate-orders-rate-limiting.md): duplicate orders limited by rate limiting, one create-order per user per minute (R-002).
- [ADR-0003](decisions/ADR-0003-money-and-currencies.md): decimal Money, several currencies, one currency per order, one price per currency (R-003, R-063); the currencies come from Options, and any other one is refused. Its "no conversion" is superseded by ADR-0044.
- [ADR-0004](decisions/ADR-0004-server-local-time.md): server local time, same TZ in every container (R-004).
- [ADR-0005](decisions/ADR-0005-no-deletion-soft-delete-only.md): nothing deleted, soft delete only, no ExecuteDelete (R-005, R-050, R-031 exception).
- [ADR-0006](decisions/ADR-0006-paging.md): paging default 10, maximum 1000, from Options (R-006).
- [ADR-0007](decisions/ADR-0007-iqueryable-and-executer.md): IQueryable from repositories, executed through IAsyncQueryableExecuter (R-027).
- [ADR-0008](decisions/ADR-0008-hangfire-in-host-and-job-rules.md): Hangfire inside the Host; no overlap, never killed, idempotent, limited attempts (R-029, R-030).
- [ADR-0009](decisions/ADR-0009-hangfire-dashboard-localhost-only.md): Hangfire dashboard only on 127.0.0.1, own internal port (R-031).
- [ADR-0010](decisions/ADR-0010-guid-identifiers.md): Guid always, CreateVersion7, one-million-row test (R-038, R-039).
- [ADR-0011](decisions/ADR-0011-file-storage-naming-and-access.md): files on a volume, Files service, Guid names, module/date folders, owner access check (R-040, R-041, R-061, R-062).
- [ADR-0012](decisions/ADR-0012-upload-safety-and-consistency.md): size limit, signature allow-list, ClamAV; Pending, then Active (R-042, R-043).
- [ADR-0013](decisions/ADR-0013-request-source-from-client-id.md): request source from the client_id claim; anonymous is Unknown (R-045).
- [ADR-0014](decisions/ADR-0014-product-search-like-prefix.md): product search with LIKE 'abc%' on an indexed NormalizedName column (R-046).
- [ADR-0015](decisions/ADR-0015-swagger-in-every-environment.md): Swagger in every environment; built-in OpenAPI document with Swagger UI (R-048).
- [ADR-0016](decisions/ADR-0016-nullable-audit-columns.md): all six audit columns nullable (R-049).
- [ADR-0017](decisions/ADR-0017-shared-projects.md): Shared.Infrastructure and Shared.AspNetCore (R-051, R-055).
- [ADR-0018](decisions/ADR-0018-no-cqrs-no-mediatr.md): no CQRS, no MediatR; Application Services (R-052).
- [ADR-0019](decisions/ADR-0019-git-pull-requests-squash.md): phase branches, squashed Pull Requests into main, a tag per phase (R-053).
- [ADR-0020](decisions/ADR-0020-one-solution-and-payments-infrastructure.md): one big solution; Payments.Infrastructure (R-054, R-060).
- [ADR-0021](decisions/ADR-0021-errors-translations-and-errordto.md): Translations table per service; ErrorDto code + message; memory or empty fallback (R-056, R-057, R-058).
- [ADR-0022](decisions/ADR-0022-naming-and-solution-layout.md): Domain.Shared.Layer and the DealerOperations-style split; no Hangfire project.
- [ADR-0023](decisions/ADR-0023-phase-order.md): superseded by ADR-0033.
- [ADR-0024](decisions/ADR-0024-order-number-format.md): order number `ORD-2026-000123`: the year and a six-digit number that starts again every year.
- [ADR-0025](decisions/ADR-0025-keycloak-identity-server.md): Keycloak is the identity server from Milestone 7; Authorization Code with PKCE, a database in the existing SQL Server, registration on the Keycloak page, plus an admin endpoint for users and roles (R-021); its pages have the look and the language of the website.
- [ADR-0026](decisions/ADR-0026-categories-and-active-products.md): one category per product, unique names; an inactive product cannot be ordered.
- [ADR-0027](decisions/ADR-0027-order-and-customer-rules.md): items only when the order is placed, no maximum; nobody cancels by hand; one customer per user.
- [ADR-0028](decisions/ADR-0028-own-input-validators.md): input validators are our own classes, without a package.
- [ADR-0029](decisions/ADR-0029-sql-login-of-the-application.md): the application has its own SQL login, not `sa`.
- [ADR-0030](decisions/ADR-0030-log-files-of-the-host.md): the host keeps 31 log files of at most 100 MB (R-022 stays Open).
- [ADR-0031](decisions/ADR-0031-test-tools-and-minimal-ci.md): xUnit v3, ArchUnitNET, Playwright and a minimal CI; the one-million-Guid test on demand.
- [ADR-0032](decisions/ADR-0032-choices-made-while-building-phase-1.md): the choices made while building Phase 1 (Q-01 to Q-24), for example the fallback policy, the restart policy and the values.
- [ADR-0033](decisions/ADR-0033-vue-frontend-is-phase-2.md): the Vue.js frontend is Phase 2; every later phase moves back by one.
- [ADR-0034](decisions/ADR-0034-browser-token-in-memory.md): the browser keeps the token in memory only, with `keycloak-js` (R-032).
- [ADR-0035](decisions/ADR-0035-website-and-api-on-different-origins.md): website and API on different origins, CORS from Options; the website is `http://localhost:5173` (R-033).
- [ADR-0036](decisions/ADR-0036-generated-typescript-client.md): a TypeScript client generated from the OpenAPI document with Orval, checked in CI (R-034).
- [ADR-0037](decisions/ADR-0037-permissions-in-the-website.md): the API enforces every permission; the website only hides (R-035).
- [ADR-0038](decisions/ADR-0038-website-in-an-nginx-container.md): an nginx container serves the website, files only, no proxy to the API; the public addresses are put in at build time, and nginx makes a CSP nonce for every answer (R-036).
- [ADR-0039](decisions/ADR-0039-plain-single-page-app.md): a plain Vue single-page app, no server-side rendering (R-037).
- [ADR-0040](decisions/ADR-0040-scope-of-the-website.md): six screens (My details is new); customers change their details; `Retry-After` is the time really left; everybody sees the available stock and the image; messages and order items say the current name of a product; an uploaded file becomes the image of its product at once (PNG, JPEG, GIF).
- [ADR-0041](decisions/ADR-0041-vuetify-and-right-to-left.md): superseded by ADR-0042.
- [ADR-0042](decisions/ADR-0042-vuetify-4.md): Vuetify 4 is the only UI kit; Arabic and English, right-to-left from day one, all screens tested in both; a first visit is in English, and the choice is remembered (R-072). The look over the kit: one file of CSS, five colours by day and by night that the user chooses, the font Readex Pro (2027-01-01).
- [ADR-0043](decisions/ADR-0043-tanstack-query.md): TanStack Query holds the data of the server in the website; nothing of it is copied into Pinia.
- [ADR-0044](decisions/ADR-0044-converted-prices.md): a missing price is converted with the rate of Frankfurter, which a job stores; it can be ordered, the order keeps the rate, and a rate is used for one day (R-063).

Open points are at the end of [risks.md](risks.md).
