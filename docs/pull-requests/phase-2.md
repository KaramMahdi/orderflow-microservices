# Phase 2: Vue.js frontend

The description of the pull request `phase-2-vue-frontend` into `main`, to be squashed (ADR-0019). Tag after the merge: `v2-frontend`.

## Summary

A website in Arabic and English on the API of Phase 1, in a container of its own. A clean clone reaches a running website with
`docker compose up --build --detach --wait` and the README alone.

- **Six screens:** sign in, products, new order, my orders (with paying), product image, my details.
- **How it is built:** a plain Vue 3 single-page app in TypeScript, with Vuetify 4, Pinia for the session, TanStack Query for the data of the server, and
  vue-i18n. The API client is generated from the OpenAPI document, and the CI fails when it is old.
- **Sign-in** on the page of Keycloak, in the look and the language of the website. The token lives in memory only. nginx sends a strict
  Content-Security-Policy with a new nonce for every answer.
- **Ready for Phase 4:** an order is shown with a status that can change, and it is read again while it can.
- **Errors** show the message of the API in the language of the user, and a 429 counts the seconds down that are really left.
- **What the API got for it:** CORS from Options, an `operationId` for every operation, a true `Retry-After`, `PUT /api/customers/me`,
  `GET /api/products/currencies`, the available quantity in the lists, converted prices with a job for the exchange rates, GIF, and translated words inside the messages.
- **Docker:** a seventh container, `web`: nginx with the built files, 103 MB, no Node and no source in it, a memory limit of 64 MB, not as root.

## Decisions

Eleven new ADRs (0034 to 0044), all by Karam: [docs/decisions/](../decisions/). Every risk of Phase 2 is decided ([docs/risks.md](../risks.md)).

- The token in memory (0034), different origins with CORS (0035), a generated client (0036), permissions that only hide (0037).
- nginx without a proxy (0038), a plain single-page app (0039), the scope of six screens (0040).
- Vuetify 4 with right-to-left and the look (0042, supersedes 0041), TanStack Query (0043), converted prices (0044, changes 0003).
- Changed on the way: ADR-0012 (GIF), ADR-0021 (words and names inside a message).

## Deviations from the plan

| Plan | What was built | Where |
|------|----------------|-------|
| Five screens | Six: "My details" registers and changes the customer, because an order needs one | ADR-0040 |
| nginx and the dev server pass `/api` on to the host, so one origin and no CORS | No proxy. The browser calls the API from another origin, with CORS from Options. Phase 5 changes the address of the API at build time, not a proxy target | ADR-0035, ADR-0038 |
| A login form of our own | One button that leads to the page of Keycloak, with our theme and Arabic texts | ADR-0025, ADR-0034 |
| The text of an error comes from its code, never from the message | The message of the API is shown. Our own text by `ErrorCode` is used only without a message, or without an answer | ADR-0040 |
| A product list and a search | The list starts with a category, and the search looks in all of them. Prices in every currency, converted when a product has none | ADR-0040, ADR-0044 |
| Uploading a file | Only the staff, only the image of a product, which the upload sets at once. No screen shows the files of an order | ADR-0011, ADR-0040 |
| My orders | Also the details of an order, and paying | ADR-0040 |
| `Retry-After` on every 429 | It existed, and always said 60 seconds. Now it says what is left | ADR-0040 |
| No UI kit, and no library for the data of the server, is named | Vuetify 4, TanStack Query, and the font Readex Pro | ADR-0042, ADR-0043 |
| Arabic, English and right to left in Milestone 10 | From the first component on. Milestone 10 completed and checked them, and was committed after Milestone 11 | ADR-0042 |
| End-to-end tests | They run on demand, on a system of their own, and not in the CI | ADR-0031 |
| Nothing about it | Five colours by day and by night, drawings, and a logo | ADR-0042 |
| Nothing about it | The project `Catalog.Infrastructure`, the job `update-exchange-rates`, and the migration `AddExchangeRates` | ADR-0044 |

## Test report

All of it was run on 2027-01-01, on Windows with Docker Desktop, in the clean clone that is described below.

| Check | Result |
|-------|--------|
| `dotnet build OrderFlow.sln --configuration Release` | 0 warnings, 0 errors |
| `dotnet test --solution OrderFlow.sln --configuration Release` | 1458 tests: **1456 passed, 0 failed, 2 skipped**, in 5m 46s. The two run on demand: the one-million-row insert, and the one that writes the OpenAPI document |
| `npm test` | **616 passed, 0 failed**, in 36 files |
| `npm run test:e2e` | **12 passed, 0 failed**, in 219 seconds with the start and the removal of a system of its own |
| `npm run lint`, `npm run type-check`, `npm run build` | No warning, no error |
| `npm run check:client` | The generated client is up to date |
| `npm run size` | 211.4 kB of 250 kB for the first load, after gzip |
| `npm audit --omit=dev` | 0 vulnerabilities. With the development tools: 6 (4 moderate, 2 high), none of them in the bundle |
| axe-core 4.14.1, 96 scans | 0 violations of WCAG 2.2 AA and of the best practices. One was found and fixed |
| Lighthouse 13.9.1, desktop | Performance 99 to 100, accessibility 100, best practices 100, SEO 82 to 83 |
| Lighthouse 13.9.1, simulated phone with slow 4G | Performance 59 to 84, accessibility 100, best practices 100, SEO 82 to 83 |

axe, Lighthouse, lint, build and size were run in the working folder, with the same files. Every number is in [docs/frontend-review.md](../frontend-review.md).

| Project | Passed |
|---------|--------|
| `OrderFlow.HttpApi.Host.Tests` | 465, and 1 skipped |
| `OrderFlow.Domain.Tests` | 364 |
| `OrderFlow.Architecture.Tests` | 238 |
| `OrderFlow.Application.Tests` | 167 |
| `OrderFlow.EntityFrameworkCore.Tests` | 120, and 1 skipped |
| `Identity.Infrastructure.Tests` | 56 |
| `Shared.Infrastructure.Tests` | 25 |
| `Payments.Infrastructure.Tests` | 12 |
| `Catalog.Infrastructure.Tests` | 9 |

The proof from a clean clone:

- The clone was made from the local repository, because the branch was not pushed: the address of GitHub in step 1 of the README is the one step that was not tried. It had its own
  Compose project and image names, so that the containers and the data of Karam stayed as they were. Everything else was done as the README says.
- `docker compose up --build --detach --wait` ended with 0 after 189 seconds, with the packages and the base images in the cache of this machine: five containers healthy, two
  ended with 0.
- "Try the website" was done in a real browser by a script: signing in through Swagger, a category, a product and its stock, the search in the address, changing the user, "My details",
  an order of USD 91.00, the countdown after a 429, paying, uploading a picture, and Arabic. The policy of the page blocked nothing.
- "Work on the website": `npm ci`, the dev server with a product of the API, and the client, generated again without a change of a file.
- The commands of "Docker concepts", the job that survives `docker stop` (it ended 20 seconds later, exit code 0), and `down` and `up` with the data still there.
- No password or secret of `.env` was in the logs of the containers.
- Memory after the start: ClamAV 953 MB of 3 GB, SQL Server 781 MB of 2 GB, Keycloak 606 MB of 1 GB, host 100 MB of 512 MB, website 4 MB of 64 MB.
- One thing in the README was wrong and is corrected: two tests are skipped, not one.

Not proven: a build with an empty cache, a restart of the machine, Linux or macOS, most rows of "Troubleshooting", and the migration `AddExchangeRates` on the database of Karam.

## Known limits

The full list is under "Known gaps in the code" in [docs/project-state.md](../project-state.md), the ones that a user meets are in the README, and what the review of the
code left open is in [docs/frontend-review.md](../frontend-review.md). The most important:

- The website works only on the machine that runs Docker, and its image fits one pair of addresses, the ones of its build.
- A script that gets into the page could ask Keycloak for a token of its own. The Content-Security-Policy is the defence, and Phase 7 attacks it.
- A wrong exchange rate is a wrong price until the next answer of the provider: nobody compares it.
- A refused order uses up the one order of the minute, and nobody can cancel an order by hand.
- An upload goes on when the user leaves the screen, and the cards load the picture as it was uploaded, up to 5 MB.
- Only Chromium was tested. Nobody used a screen reader, a real phone, Firefox or Safari.
- The job "Website" of the CI has never run on GitHub: the branch was not pushed before this pull request.

## Before the merge

- [ ] Push the branch and open the pull request
- [ ] The jobs of the CI are green, "Website" for the first time
- [ ] Add the check "Website" to the ruleset "Require CI"
- [ ] Squash into `main`, then the tag `v2-frontend`

An existing machine needs the new lines of `.env.example` in its `.env`, and a Keycloak realm from before this phase gets the theme and Arabic by hand: both are
in the README, "Troubleshooting".

## Checklist

- [x] The golden rules hold (architecture tests green)
- [x] All tests green, integration tests on a real SQL Server, end-to-end tests in a real browser
- [x] `docker compose up` works from a clean clone; memory checked with `docker stats`
- [x] The README is written, tested from a clean clone, and links the ADRs
- [x] ADRs, `docs/indexes.md`, glossary and context map updated
- [x] The website is reviewed against every frontend rule
- [x] No secrets in the repository, only `.env.example`

What must be decided before Phase 3 is in [docs/phase-3-preparation.md](../phase-3-preparation.md).

🤖 Generated with [Claude Code](https://claude.com/claude-code)
