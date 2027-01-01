# Project state

The open book of the project: where the work stands now. It is loaded at the start of every AI session
and updated during the work (rules in [AGENTS.md](../AGENTS.md), "Project state"). It holds the current
state only. Decisions live in [decisions/](decisions/) and risks in [risks.md](risks.md).

Last updated: 2027-01-01

## Now

| | |
|---|---|
| Phase | 2, Vue.js frontend. Started by Karam on 2026-12-29. Phase 1 is merged into `main` and tagged `v1-monolith` |
| Last finished milestone | Phase 2, Milestone 12: the end-to-end tests with Playwright (2027-01-01) |
| Current milestone | Phase 2, Milestone 13: parts A and B are finished, and the pull request is open: [number 19](https://github.com/KaramMahdi/orderflow-microservices/pull/19). The merge and the tag are left |
| In progress | The CI of the pull request, after the fix of the countdown: its first run failed once in "Website" and passed once, on the same commit |
| Next step | Karam: when the CI is green, add the check "Website" to the ruleset "Require CI", squash, and tag `v2-frontend`. Then decide what [phase-3-preparation.md](phase-3-preparation.md) lists |

## Branches

| Role | Branch | State |
|------|--------|-------|
| Working branch | `phase-2-vue-frontend` | Created from `main` (`3da8b08`) on 2026-12-29. Pushed to GitHub on 2027-01-01 |
| Base branch | `phase-2-vue-frontend` | The same branch: Phase 2 has no milestone branches and one pull request, to `main` (Karam, 2026-12-30, ADR-0019) |
| Default branch (GitHub HEAD) | `main` | `3da8b08`, Phase 1 (pull request 18), tag `v1-monolith` |
| Finished branches | `phase-1-modular-monolith`, `phase-1-modular-monolith-Milestone17` | Merged. Kept on GitHub (Karam, 2026-12-28) |

With milestone branches, as in Phase 1, their pull requests are squash-merged. Start each milestone branch from the updated base branch, never
from the previous milestone branch, or the next pull request conflicts.

## Phase 2 milestones

- [x] 1. The ADRs for R-032 to R-037 and R-072, and the scope (six screens) in the README
- [x] 2. Backend preparation, with tests: CORS from Options with the exposed headers, a stable OpenAPI document (`operationId`, the download, the
  missing errors), and the true `Retry-After` (ADR-0035, ADR-0036, ADR-0040)
- [x] 3. Scaffold: Vue 3, TypeScript, Vite, Vue Router, Pinia, ESLint, Prettier, Vitest, Vuetify 4, and vue-i18n with the direction (ADR-0042); versions pinned
- [x] 4. The generated API client, the `ErrorCode` enum and one HTTP layer, with the check in CI
- [x] 5. Screen 1, sign-in: token, route guards, sign-out, expiry, a menu for each role
- [x] 6. Screen 2, products
- [x] 7. Screen 3, create an order, with the countdown of a 429, and screen 6, "My details"
- [x] 8. Screen 4, my orders, with a status that can change and the button to pay
- [x] 9. Screen 5, upload the image of a product
- [x] 10. Arabic and English with vue-i18n, right to left
- [x] 11. Docker: the image, the nginx configuration (no `/api` proxy), the service in Compose
- [x] 12. Tests: Vitest, and Playwright on the Compose stack
- [ ] 13. README of the phase, pull request, tag `v2-frontend`

The plan has no milestone for screen 6, "My details", because ADR-0040 added it later. Karam put it into Milestone 7 (2026-12-30).
The full text of each milestone is in `orderflow-phases-plan.pdf`, Phase 2. The 17 milestones of Phase 1 are done (pull requests 1 to 18).

## Decided for the next milestones

- **Phase 2** (Karam, 2026-12-29); built are the CORS, the `operationId`s and `Retry-After` of Milestone 2: the token in memory only (ADR-0034), different origins with CORS and port 5173 (ADR-0035), a
  generated client (ADR-0036), permissions that only hide (ADR-0037), nginx without a proxy (ADR-0038), a plain single-page app (ADR-0039),
  and six screens, with a new endpoint that changes a customer and a true `Retry-After` (ADR-0040). Different from the plan: no `/api` proxy, a
  sixth screen, and messages from the API instead of from the error code.
- **The scaffold** (Karam, 2026-12-30): no proxy in Vite, although the prompt asked for one (ADR-0035 stands); two packages more than the
  prompt, `@vitejs/plugin-vue` and `jsdom`; a commit hook with husky and lint-staged; one section for `web/` in the root `.editorconfig`; TanStack Query for the
  data of the server (ADR-0043); a budget of 250 kB after gzip for the first load, without the screens that are loaded later.
- **The client** (Karam, 2026-12-30): Orval makes it (ADR-0036); a read is tried two more times without an answer or after a 5xx, and is fresh for
  30 seconds (ADR-0043). The message of the API stays the text that the user sees (ADR-0040), although the prompt said that the code decides.
- **The products screen** (Karam, 2026-12-30), built in Milestone 6, part A: the lists of products return the available quantity, which everybody sees
  (ADR-0040); the currencies are USD, EUR, SAR and AED, from Options through `GET /api/products/currencies`, and the API refuses any other one (ADR-0003);
  the products are cards with their image; the title of the page and the focus follow the screen.
- **Converted prices** (Karam, 2026-12-30, ADR-0044, supersedes "no conversion" of ADR-0003), built in Milestone 6, part A: a missing price is converted with
  the rate of Frankfurter, from USD first, then in the order of the list, to the nearest cent. It can be ordered, the order item keeps the rate, and a rate is
  used for one day. A price that the rounding would make 0.00 is 1. Milestone 7 tells the customer, only after the order is placed, when
  the price changed since the list. New: the job `update-exchange-rates`, the project `Catalog.Infrastructure`, the migration `AddExchangeRates`.
- **The order screen** (Karam, 2026-12-30), built in Milestone 7, part A: the website shows the message of the API (ADR-0040 stands, although the prompt asked for a
  translated message for each code), and the API now says the name of the product instead of its id. "My details" is built with it, with `PUT /api/customers/me`.
- **My orders** (Karam, 2026-12-31), built in Milestone 8, part A: the items of an order have the **current** name of their product, which the API reads each
  time (ADR-0040), and the button to pay comes in part A, although the prompt did not name it. An order that can still change is read
  again every 10 seconds (`config.polling`): an assumption that Karam accepted with part A.
- **The file screen** (Karam, 2026-12-31), built in Milestone 9, part A: an uploaded file becomes the image of the product at once (ADR-0040), and
  GIF is a new type of the API (ADR-0012), next to PNG, JPEG and PDF. The screen takes the three images only.
- **The time of the server** (Karam, 2026-12-31), built in Milestone 10, part A: next to a time, or in the head of its column, the page says "server time" (ADR-0040).
- **The words inside the messages of the API** (Karam, 2026-12-31), built in Milestone 10, part A: the API translates a status and the name of a field too (ADR-0021).
  A new enum or field in a message needs its `MessageKey` and its text in both languages.
- **The look of the website** (Karam, 2027-01-01, ADR-0042), built before Milestone 12: a parcel on its way, with a logo, drawings, five colours by day and by night that the user
  chooses, the menu at the lower edge of a phone and a tablet, and the font Readex Pro (the package is approved). The pages of Keycloak have the look of a first visit.
- **The direction of a name inside a message of the API** (Karam, 2027-01-01, ADR-0021), built: the API puts invisible marks around a text, for every client.
- **The website in Docker** (Karam, 2026-12-31), built in Milestone 11: no proxy from `/api` in nginx, although both prompts named one (ADR-0035 and
  ADR-0038 stand); nginx makes a nonce for every answer, for the colours of Vuetify (ADR-0042); the public addresses of the API and of Keycloak are put in while the image is built (ADR-0038).
- **The UI kit is Vuetify 4** (Karam, 2026-12-29, ADR-0042, supersedes ADR-0041), with right-to-left from day one. A first visit is in
  English, and the choice is remembered in the browser (Karam, 2026-12-30).
- **Errors in the website** (Karam, 2026-12-29): ADR-0040 stands, although the prompt of the frontend rules said "from the ErrorCode, not from text".
  The website shows the message of the API, and its own text by `ErrorCode` only without a message.
- From here on, a milestone number belongs to Phase 1.
- **Identity is Keycloak** (Karam, 2026-12-25, ADR-0025): Authorization Code with PKCE, its database in the existing
  SQL Server, registration on its page, users and roles managed in its console and through an admin endpoint of ours
  (list users, assign and remove roles, disable; no creation). It replaces ASP.NET Identity and `POST /api/auth/login`
  of the plan. The adapter for its Admin API lives in a new project, `Identity.Infrastructure`.
- **Test users per role** (Karam, 2026-12-24): `test-admin`, `test-manager` and `test-customer` in the Keycloak realm
  file, passwords from `.env`. Built in Milestone 7.
- **Milestone 6** (Karam, 2026-12-24), all built: a customer has a name; the order number is
  `ORD-2026-000123` (ADR-0024); the search ignores the case of Latin letters (ADR-0014); validators are our own
  classes (`IInputValidator<T>`), without a package; an inactive product cannot be ordered; nobody cancels an order
  by hand for now; the index `IX_Orders_CreationTime` serves the administration list; the customer sees the date of
  an order as `PlacedAt`, read from `CreationTime`.
- **Milestone 9** (Karam, 2026-12-25), all built: every XML comment is written and CS1591 is not suppressed (ADR-0015);
  the Authorize button signs in through Keycloak, and the test users stay in the realm file (ADR-0025); enums stay
  numbers in the JSON, and the OpenAPI document has their names (ADR-0021).
- **Milestone 10** (Karam, 2026-12-25), all built: every `ErrorException` below 500 is a Warning, a bare 401 is
  Information and a bare 404 is Debug (ADR-0021); the logins are in the log of Keycloak, and our host writes refused
  tokens and denied permissions to the category `Audit` (ADR-0025); the host keeps 31 log files of at most 100 MB.
  R-022 stays Open for Phase 6.
- **The expiry job skips an order it cannot release** (Karam, 2026-12-26, ADR-0001): it logs an Error and goes on with the
  orders after it. Built in Milestone 12, part A, as proposed to Karam: only an error below 500 is skipped, also one that
  the `IExceptionMapper` makes of a database conflict. When SQL Server is down or the host stops, the run ends and
  Hangfire runs it again.
- **The CHECK constraint on `StockItems` stays** (Karam, 2026-12-26, ADR-0001). The reference PDF still calls it not decided:
  the ADR is right.
- **Milestone 13** (Karam, 2026-12-27), built in part A: only an Admin or a Manager uploads; a download needs no login when
  everyone can see the record, as with a product; an Admin or a Manager reads the file records and sets the image of a
  product (ADR-0011); five uploads per user per minute, and 3 GB of memory for ClamAV (ADR-0012).
- **Milestone 14** (Karam, 2026-12-27), built in part A (ADR-0001): a declined payment keeps the order and its reservation, although
  the prompt said that the movement becomes Failed; without an answer of the provider no attempt is recorded, and the next one
  has the same key; `POST /api/payments` collects at once, and `POST /api/payments/{id}/attempts` tries again; five attempts to pay
  per user per minute, both endpoints together. The prompt of part B said again that a failure makes the movement Failed: the
  decision stands, and only the expiry job does it.
- **A job finishes abandoned payments** (Karam, 2026-12-27): without an answer of the provider, or with a refund that did not get
  through. Built after part B (ADR-0001): every five minutes, for answers that are missing for five minutes. It asks the provider and
  never collects. New column `Payments.ProviderAskedAt`, migration `AddPaymentProviderAskedAt`.
- **Milestone 15**: most of it came with the earlier milestones. New are the limit of the container logs (`json-file`, three
  files of 10 MB, the values of the reference PDF), every port, folder and address of `docker-compose.yml` in `.env`, SQL Server that
  listens on `SQL_PORT` itself, and `DockerFilesTests`. Still written in Compose: the names of the services and of the realm, the
  folders that belong to an image of others, and switches such as "no TLS between the containers".
- **A catch only where something is handled** (golden rule 20): the ten places of the solution are listed, with their reasons, in
  `ExceptionHandlingTests`, which fails for a new one. There is no listener loop yet.
- **The one-million-Guid test runs only on demand** (Karam, 2026-12-27), not with `dotnet test` and not in CI. Its command is in
  [golden-rule-tests.md](golden-rule-tests.md).
- **`private static readonly` fields are PascalCase** (Karam, 2026-12-27): the exception to `_camelCase` is in AGENTS.md and in
  `.editorconfig`. No code changed. The build does not report naming rules, the IDE does.
- **The fragmentation of the Guid keys is accepted** (Karam, 2026-12-27): ADR-0010 stays as it is.
- **The violations of the golden rules are fixed before Milestone 17** (Karam, 2026-12-27). Built, with the migration
  `MatchIndexesToTheirQueries` (rows 11 and 15 of [indexes.md](indexes.md)) and the new setting `FileStorage:StaleBatchSize`.
- **The order of the phases** (Karam, 2026-12-28, ADR-0033): the Vue.js frontend is Phase 2, and every later phase moved back by one. All phase numbers in
  the documents are the new ones, except in ADR-0023 and in the old entries of "Last verified".
- **The choices made while building** (Karam, 2026-12-28, ADR-0032): all 24 points, Q-01 to Q-24. Built: Q-03, Q-04, Q-06, Q-08, Q-21 and Q-22. Done on GitHub:
  Q-24, the 15 merged branches are deleted there; the local ones stay, and Q-23, the ruleset "Require CI" on `main` and on the branch of the phase. The others keep what was built.
- **Milestone 17**: the decisions of Karam that no ADR held are now in ADR-0026 to ADR-0031. The exception "minimal CI before Phase 6" is in
  ADR-0031 and in the README.
- **Orders and payments** (Karam, 2026-12-25): an order has no maximum number of items, and it has one payment
  (ADR-0001). Built after the Milestone 6 commit.
- **The seed only adds missing texts** and never changes an existing row (Karam, 2026-12-24, ADR-0021).
- **Every new `MessageKey`** needs its text in `src/OrderFlow.DbMigrator/Translations/` in both languages, or
  `TranslationSeedFileTests` fails.

## Waiting for Karam

| Question | Needed by |
|----------|-----------|
| Does the CI run the end-to-end tests of the website? Now they run on demand only (ADR-0031). They need about four minutes on this machine | Before the pull request of Phase 2 |
| Is an email of a customer that nobody verified good enough for notifications (ADR-0040)? | Phase 4 |
| How does a production realm leave out the test users? | Phase 6 |
| Does Phase 5 still build our own Identity service, when Keycloak does the work? | Phase 5 |
| Which context owns the cart (H3 of [event-storming.md](event-storming.md))? | Phase 3 |
| The risks of Phase 3: R-007 to R-010 and R-059, and whether there is a cart and a screen for it: [phase-3-preparation.md](phase-3-preparation.md) | Phase 3 |
| The eight points that the review of the website left: [frontend-review.md](frontend-review.md), "For Karam" | Nothing waits for them |

## Known gaps in the code

- The end-to-end tests use one browser, Chromium, and one size of screen, the desktop. Paying an order and the colours are only in the unit tests.
- The image of the website works for one pair of addresses, the ones of its build. An image in a registry needs another way (Phase 6, ADR-0038).
- axe finds no violation on any screen of the website ([frontend-review.md](frontend-review.md)), but nobody used a screen reader, and axe is not a part of the tests.
- Nobody compares a new exchange rate with the old one, and a provider that answers with old rates is not noticed (ADR-0044).
- Another page of the product list keeps the scroll position, so the user is still at its end.
- On the page of Keycloak the message of a wrong password is not tied to its field (`aria-describedby`), and its list of languages changes the page
  at once. Both are in the templates of Keycloak, which our theme does not copy.
- "Sign out" while Keycloak is down ends on an error page of the browser. The page forgets the user, but the session at Keycloak goes on: the next visit
  is signed in again when Keycloak is back.
- After a refresh of the page the placed order is gone from the screen of the new order. It is in "My orders".
- The page of an order does not say until when it must be paid: `OrderDto` has no such time. After 15 minutes the order is cancelled, and the page shows it.
- "You will get your money back" stays on the page of a cancelled order until the page is read again: a final order is no longer followed.
- A refused order also uses the one request per minute (ADR-0002): whoever orders too much of a product waits before the next try.
- A sign-in fails once with "Please try again" when the check of the cookies by `keycloak-js` takes longer than five seconds, for example with a Keycloak that has
  just started. It happened once in the trial of Milestone 7; the next try worked.
- The message of a failed change stays in its old language when the user switches the language. It is readable: it has its own direction.
- A pull request can be merged without the job "Website" of the CI, until Karam adds it to the ruleset "Require CI".
- The screen for the image of a product finds only products that are for sale: the search of the API returns no others.
- An upload has 60 seconds in all, the virus scan included: a very slow connection does not get 5 MB through. If the user leaves the screen, the upload goes on.
- After an upload while ClamAV is down, the file is "Being checked" until the job marks it as Failed, for up to two hours.
- An animated GIF moves in the products page without a way to stop it (accessibility).
- A database that was seeded before Milestone 9 keeps the old text of `Catalog.ImageNotUsable`, which does not name GIF: the seed only adds.
- The website reads at most 1000 categories, the largest page of the API. The select shows no more.
- The message of the API about a file that is too large writes the size as it is, "5242880 bytes". The one about an unknown owner of a file writes the module and the
  entity as the client sent them.
- The Arabic messages of the API call a category "تصنيف", the website calls it "فئة".
- A database gets the words inside the messages (statuses, names of fields) when the migrator runs. Before that a message has their English names.
- The digits of an Arabic number are those that the browser takes for `ar`. In Chrome and Node they are 1, 2, 3; other browsers were not checked.
- The pages of Keycloak are always blue and by day: Keycloak cannot know which colours the user has chosen on the website.
- On a phone the header shows the logo without the name of the website.
- The theme of the Keycloak pages covers signing in and registering, which were looked at. Its other pages, such as an expired link, have the same styles
  but nobody has seen them. The account page and the console keep the look of Keycloak.
- A language that the user chooses on the page of Keycloak does not come back to the website.
- A sign-out in one tab is seen in another tab only with its next request, at the latest after five minutes.
- While Keycloak is down, a private page stays empty for five seconds, then the sign-in page says it.
- `npm audit` finds six problems, two of them "high" (`js-yaml`, below Orval), all in development tools: nothing of them is in the website. The offered fixes are older versions of Orval and of `@vue/test-utils`.
- `AdjustOnHandAsync` still reads the stock and then writes `OnHand`. A reservation at the same moment is caught only by the
  CHECK constraint, and a payment that completes at the same moment loses its change of `OnHand`.
- The job of the abandoned payments sends a refund that the provider refuses again and again, with an Error in the log each time.
  Nobody is told, and there is no limit.
- The simulated provider remembers nothing: asked about an attempt it answers with its setting, never that it does not know it.
- The simulated provider also runs in every other environment: there is no other one. It says yes to everybody.
- Golden rule 18 has no test, and rules 2, 4, 8, 9, 10 and 15 are only partly covered: [golden-rule-tests.md](golden-rule-tests.md) says
  what no test sees.
- A deadlock (SQL Server error 1205) is not a known error: it answers 500, and it ends a run of the expiry job. The one
  known cause is fixed (ADR-0001).
- When a payment wins against the expiry job in the same moment, the job logs the skipped order as an Error, although
  nothing is wrong.
- A database that was seeded before Milestone 12 keeps the unused text `Catalog.InsufficientStock`: the key is now
  `OutOfStock`, and the seed only adds.
- An upload above about 28.6 MB is stopped by Kestrel: it answers 400 with the general message, not 422 with the limit.
- A large upload is kept in a temporary file of the container until the request ends: ASP.NET Core does it for every form.
- An upload while ClamAV is down leaves a Pending record and its file. The job marks the record as Failed, and the file stays.
- `RandomAccess.FlushToDisk` holds a thread until the disk has written the file: .NET has no asynchronous form. It runs once for
  each upload.
- Rejected and Failed files stay on the volume for ever (ADR-0005), infected ones included. An antivirus on the server that
  reads the volume can remove or lock them, and nothing measures how full the volume is (R-044).
- The memory of ClamAV while it loads new signatures was not measured, only after the start (962 MB).
- The image of a product can be replaced, not removed: nobody decided a way to remove it.
- Only PNG, JPEG, GIF and PDF have a signature in the code. Another type needs a line in `FileType`, not only a setting.
- A skipped run appears under "Deleted" in the Hangfire dashboard, because Hangfire has no other state for it (ADR-0008).
- The dashboard is not read-only: who can open it can delete, trigger and queue jobs. The other containers of the Compose
  network can open it too (ADR-0009).
- The keys of the dashboard forms are kept inside the container (a warning at the start). After the container is created
  again, an open dashboard page must be reloaded before its buttons work.
- A job that used all its attempts stays under "Failed" for ever, and nobody is told (Phase 6).
- If a host stands still for longer than `SlidingInvisibilityTimeout` (5 minutes) in the middle of a job, Hangfire gives the
  same job to another worker. If the lock is still held, that run is skipped, and Hangfire then marks the job, which has
  one id, as Deleted and cancels the first run. The next run of the schedule does the work.
- `OrderNumberGenerator` locks the counter row of the year until the transaction ends. Today the statement runs
  alone, before the transaction of the order. Inside it, every new order would wait for the others.
- The lists of files and of payments sort by `CreationTime`, which their index does not hold. Only the few rows of
  one record are sorted.
- `KeysetBatchReader` is tested, but no export uses it yet.
- Domain events are not dispatched. The stock items of a reservation are not tracked, so a dispatcher that reads the change
  tracker would not see their events.
- The OpenAPI document lists the same errors for every action, public ones too, with 409 for every change and 415 for every body. It has
  no 405, which no documented operation answers, and not the headers `X-Correlation-ID`, `Accept-Language` and `Retry-After`.
- A preflight has no `Access-Control-Max-Age`: a browser asks again after its default time. Nobody decided a value.
- Keycloak 26.8 warns that the switch "Full scope allowed" of a client is deprecated. The clients of the realm file use it.
- `/health` is not in the OpenAPI document: it is no controller action.
- The admin methods of the services check no role themselves: only the policies of the controllers do.
- The fallback policy asks for a signed-in user, not for a role: an endpoint whose policy was forgotten is open to every customer.
  `ControllerTests` and `AuthorizationMatrixTests` fail for it.
- Every user has the role Customer (default role of the realm), so a real administrator passes the Customer policies too:
  `GET /api/orders/mine` answers 404 (not registered as a customer), not 403.
- The migrator logs with the default console logger, not with Serilog: the prompt of Milestone 10 speaks of the host.
- Docker keeps 30 MB of the output of each container, then it deletes the oldest file: also the logins, which are only in the log of
  Keycloak.
- A line that ASP.NET Core or EF Core writes before the first middleware or after the last one has no correlation id
  ("Request starting", "Request finished", the end of a connection at Debug). The levels of the host leave them out.
- At the level Information, the category `Microsoft.AspNetCore.Hosting` logs the query string, which can hold what a user
  typed. Keep it at Warning.
- The logins are only in the log of the Keycloak container, with user name and IP address. They are not in our log file.
- Notifications have a service but no controller: the plan gives them one in Phase 4.
- Anyone can read an inactive product by its id: `IProductAppService.GetAsync` returns it on purpose.
- A duplicate value is no longer logged. Another database error is logged as a 500 with its exception, whose text can
  hold a value (R-023).
- No service sends a notification.
- The realm file also brings the test users, one of them an Admin, to any environment that imports it (ADR-0025).
- The registration page of Keycloak says when a user name exists. The login page does not.
- The SQL login of the application (`www`) is in `dbcreator`, so it could also drop the Keycloak database.
- Rows 21 and 22 of [indexes.md](indexes.md) have no reader before Phase 4. The comment of `TranslationMessageProvider` names the index of
  row 27, but SQL Server reads row 28.
- Orders and Catalog use the manager or the repository of each other directly ([context-map.md](context-map.md), until R-016).

## Last verified

2027-01-01, the fix of the countdown: for `web/` lint, type check, 617 unit tests, on Windows and in a Linux container, the build and its size (211.4 kB of 250 kB) passed, and the end-to-end tests of the orders, with the real limit of the API. The new
test failed before the change. Step 1 of the README, the clone from GitHub, works. Not checked: the .NET tests on this machine, because nothing in `src` changed.

2027-01-01, Phase 2, Milestone 13, part B, in a clean clone with exactly the files of the commit: the Release build had 0 warnings; 1456 .NET tests passed and 2 were skipped, the two that run only on demand; 616 unit tests and the 12 end-to-end tests of
the website passed. `docker compose up --build --detach --wait` ended with 0 after 189 seconds, with the caches of this machine, and every step of "Try the website", the dev server, the generation of the client, the Docker commands and the job that survives a stop worked as
the README says. In the working folder: lint, type check, the size (211.4 kB of 250 kB), axe without a violation in 96 scans, and Lighthouse on all screens ([frontend-review.md](frontend-review.md)). The new tests failed before
the change, and five faults put into the three new composables were each caught. Not checked: the clone from GitHub, because the branch is not pushed; an empty cache; a screen reader; other browsers; Linux.

2027-01-01, Phase 2, Milestone 13, part A (documents only): the steps of "Try the website" were done by a script in a real browser, on a system from empty volumes with the ports of `.env.example`, since removed: signing in through Swagger, a product, the
search, registering, an order of USD 91.00, the countdown, paying, Arabic, and an uploaded picture. The commands that generate the client changed no file. The dev server answered. All 303 relative links have a target, the four diagrams are drawn by Mermaid, and the 238
architecture tests passed. Not checked: a clean clone (part B), `npm ci` and `docker compose up --build` as the README writes them, and most rows of "Troubleshooting".

2027-01-01, Phase 2, Milestone 12, part B: `npm run test:e2e` passed three times in a row, 12 of 12 each time, in 228, 177 and 169 seconds, always from empty volumes and with nothing left behind. No test was flaky, and none waits for a fixed time. Every test was tried
against a broken system: 31 faults, 26 in a copy of the website or of its nginx, and the others in the limit of the API, its messages, Keycloak, ClamAV and the data. Each one was caught, and with the real images all tests passed again. For `web/` lint, type check, 605 unit tests, the build,
its size (211.3 kB of 250 kB) and the check of the client passed, and the 238 architecture tests. Not checked: Ctrl+C in the middle of a run, Linux, other browsers, and the rest of the .NET tests, because nothing in `src` changed.

2027-01-01, Phase 2, Milestone 12, part A: `npm run test:e2e` started a system of its own from empty volumes, and its 12 tests passed in 1.6 minutes, 3m 49s with the start and the removal. In a second whole run one
fault, put in on purpose, was the only failure: the command ended with an error, kept the output of the containers without a password in it, and still left no container and no volume. The guard of the tests caught an inline style, a picture of a foreign address and an uncaught error. For
`web/` lint, type check, 605 unit tests, the build, its size (211.3 kB of 250 kB) and the check of the client passed, and the 238 architecture tests. Not checked: Ctrl+C in the middle of a run, Linux, other browsers, and the rest of the .NET tests, because nothing in `src` changed.

2027-01-01, the new look and the direction of names in the messages of the API: the Release build had 0 warnings; 1456 .NET tests passed and 2 were skipped, the two that run only on demand. For `web/` lint, 605 unit tests, the
build with its type check, its size (211.3 kB of 250 kB) and the check of the client passed. New tests measure the contrast of all ten looks; a colour that was too pale, put in on purpose, was caught. In a real browser, with the real API, a Keycloak, a
SQL Server and a ClamAV of their own, since removed: every screen on a phone (390), a tablet (820) or a desktop (1280), in Arabic or English, by day or by night, with an order that was paid, an image that was uploaded, and the
pages of Keycloak for signing in, a wrong password and registering. Behind nginx the policy blocked nothing while the colours changed and a customer signed in. Not checked: every screen in every size, language and colour together, a real phone or iPad, Safari, a screen
reader, and a start with the `.env` and the volumes of Karam.

2027-01-01, Phase 2, Milestone 10, part B: the Release build had 0 warnings; 1455 .NET tests passed and 2 were skipped, the two that run only on demand. For `web/` lint, 473 unit tests, the build with its type check, its
size (209.7 kB of 250 kB) and the check of the client passed. In a real browser, with the real API, a Keycloak and a SQL Server of their own, since removed, all five screens and "My details" were opened in both
languages, wide (1280) and narrow (375), with Arabic, English and mixed names of products, categories, files and addresses. The menu, the header, the tables, the arrows of the pages and the buttons of the quantity turn
with the language. This trial found seven faults in the website, now fixed: the text of the search and its copy in "nothing found" had their end on the wrong side, the name of a category had no direction of its own, a postal
code such as "123 45" was turned around, a long text touched the edge of the search field, the label of the postal code was cut off, and on a narrow screen the header showed two letters of the name of the website.
The fixes were looked at again behind nginx, where nothing broke the policy of the page. One fault is open, in the messages of the API: it is the first of the gaps. Not checked: a screen reader, other browsers than the one of the app, a real phone, Linux.

2026-12-31, Phase 2, Milestone 11, part B, in a clean copy with only the files of the commit, so without the work of Milestone 10: the Release build had 0 warnings; 1441 .NET tests passed and 2 were skipped, the two that run only on demand.
For `web/` lint, 448 unit tests, the build with its type check, its size (209.7 kB of 250 kB) and the generated client passed. `docker compose up --build` in a separate project, from empty volumes, since removed, ended with 0 after 3m 14s.
Checked: eight deep links, and in a real browser a refresh on "My orders" that kept the page and the user; the headers of the page, the scripts, the 404s and the health check. This trial found one fault, now fixed with a test: a missing file outside
`/assets`, such as `/robots.txt`, got the page with 200; now it is a 404. The port of the website never reaches the host: `/api` and `/hangfire` get the page there. The dashboard answers on port 8082 of this machine only, not on 5173, not on 8080, also with a false `Host` header,
and not at the network address. The image has 103 MB, 102 of them nginx. Every layer was searched: no Node, no source file, no source map, no `.env`, and none of the nine passwords and secrets of the trial. nginx used 15 MB of 64 at rest and 7 MB at most in the samples under the load of 40 connections; its highest
value was 11 MB after a new start. Not checked: a start with the `.env` and the volumes of Karam, other browsers than the one of the app, Linux.

2026-12-31, Phase 2, Milestone 11, part A: the Release build had 0 warnings; 1454 .NET tests passed and 2 were skipped, the two that run only on demand. For `web/` lint, 470 unit tests, the build with its type check, its size (209.7 kB
of 250 kB) and the check of the client passed. Eight faults put in on purpose, among them root, a proxy, `unsafe-inline`, an open port and no memory limit, were each caught. `docker compose up --build` in a separate project, from
empty volumes, since removed, ended with 0 after 5m 43s: five containers healthy and two ended with 0. The website used 11 MB of 64 MB, and its image has 103 MB. Checked at nginx: a new nonce for every answer, the same in the policy
and in the page, no 304 for the page, a year for `/assets`, 404 for a lost file there, gzip, the user `nginx`, only 127.0.0.1. In a real browser at port 5173: signing in as an administrator and as a customer, a reload that kept the
user, an image that was uploaded and downloaded, an order that was paid, Arabic, and signing out. This trial found one fault, now fixed and covered by a test: the policy stopped the form of `keycloak-js` for signing out, so the session at Keycloak went on. An inline script, an inline
style and a call to another address, put in on purpose, were blocked, and the website itself broke no rule after the fix. Not checked: a start with the `.env` and the volumes of Karam, a clean clone, a narrow phone screen, other browsers than the one of the
app, Linux.

2026-12-31, Phase 2, Milestone 10, part A, with the words inside the messages of the API: lint, type check, 468 unit tests, the build and its size (209.7 kB of 250 kB) passed for `web/`, and the check
of the client with the new client staged. The Release build had 0 warnings; 1445 .NET tests passed and 2 were skipped, the two that run only on demand. The first full run failed one test, which still expected
the name "Content" instead of the new word "File"; after its correction the projects of the host, the database and the architecture ran again. Five of the six new tests of the
words failed before the change, and the new check for enums found a value that nobody had listed. Through the real host and a real SQL Server an Arabic message named a field and a
status in Arabic. Before this change nine faults put into copies of `web/` on purpose were each caught, among them a missing, an unused and an untranslated text, a time that moves to the zone of the browser, and a
language that is not remembered. Our texts for Keycloak have the same keys in both languages, and so has Vuetify for what the website uses. Not checked: a real browser, other browsers than Chrome, and the
new texts in the database of Karam.

2026-12-31, the encoding of ids in the paths of the client: lint, type check, 453 unit tests, the build and its size (209.7 kB of 250 kB) passed for `web/`, and the check of the client with the new
client staged. Six of the new tests failed before the change: `../categories` as the id of a product then asked for `/api/categories`. Not checked: a real browser with the real API, and the .NET tests,
because nothing in `src` changed. An id that is only `..` is not changed by the encoding: the request goes to `/api/`, which is no address of the API.

2026-12-31, Phase 2, Milestone 9, part B: in a clean copy of the files of the commit, lint, type check, 446 unit tests, the build and its size (209.7 kB of 250 kB) passed for `web/`, and the check
of the client in the repository; the Release build had 0 warnings, and 1431 .NET tests passed and 2 were skipped, the two that run only on demand. Twelve faults put into copies on purpose
were each caught, among them a file name that is written as HTML, one that keeps its path, one that turns its letters around, and an address that is not released. In a real browser, with the build for
production, the real API, a Keycloak, a SQL Server and a ClamAV of their own, since removed, in both languages, wide and narrow: files with an Arabic name, a mixed one, two with a path and one with HTML
were uploaded, shown and downloaded. No script ran, no download had a path, and every address was released. This trial found one fault, now fixed: the name of the chosen
file had no direction of its own, so an Arabic one was in the wrong order on an English page. Not checked: the saving itself, only its name and content; an infected file in the browser; a screen
reader; Linux; other browsers.

2026-12-31, Phase 2, Milestone 9, part A: lint, type check, 399 unit tests, the check of the client, the build and its size (209.7 kB of 250 kB) passed for `web/`. The Release build
had 0 warnings; 1431 .NET tests passed and 2 were skipped, the two that run only on demand. Ten faults put into copies on purpose were each caught, among them a file that is sent twice,
an upload without the token, a download that goes on after leaving, and memory that is not released. In a real browser, with the build for production, the real API, a Keycloak, a SQL Server and
a ClamAV of their own, since removed, in both languages, wide and narrow: a PNG and a JPEG that became the image, a GIF, a wrong content, an upload over a slow connection from 0% to 99%, a stopped
ClamAV with a file that was read again every 10 seconds until it was final, a 429 with its countdown, and a download with an Arabic name whose address was released. This trial found three
faults, now fixed: "being checked" for a moment before a second upload, the message "too large: 5 MB. The maximum is 5 MB", and in Arabic on a narrow screen a hint that was cut off. Not checked in the browser: an infected file, because ClamAV does not find the test virus inside an image; the saving itself, only its name and content; a 403 of a
download; a screen reader; Linux.

2026-12-31, Phase 2, Milestone 8, part B: in a clean copy of the committed files, lint, type check, 352 unit tests, the build and its size (208.5 kB of 250 kB)
passed for `web/`, and the check of the client in the repository; the Release build had 0 warnings, and 1428 .NET tests passed and 2 were skipped, the two that run only on demand.
New tests count the timers of the polling in the three screens that follow a status: one while the screen is open, none after leaving it, after five visits, with an answer that
comes too late, and once every order is final. Eight faults put into copies on purpose were each caught, among them a timer of its own that nobody clears, in the list and in the
details. In a real browser, with the build for production, the real API, a Keycloak and a SQL Server of their own, since removed, in both languages, wide and
narrow: the list with every status on three pages, no request in 25 seconds after leaving it, one timer after coming back, and five declined payments with a 429 and its countdown. A
hidden page was only simulated there: no request in 25 seconds, then one at once. This trial found one fault, now fixed: the bar of a table that moves sideways touched the last line of
a long product name. Not checked: a screen reader, a page that the browser itself hides, Linux, other browsers.

2026-12-31, Phase 2, Milestone 8, part A: lint, type check, 329 unit tests, the check of the client, the build and its size (208.6 kB of 250 kB) passed for
`web/`. The Release build had 0 warnings; 1428 .NET tests passed and 2 were skipped, the two that run only on demand.
Nine faults put into copies on purpose were each caught, among them a list that never stops asking, one that asks while the page is hidden, a second payment
instead of a new attempt, and a total that the page calculates. In a real browser, with the build for production, the real API, a Keycloak and a
SQL Server of their own, since removed, in both languages, wide and narrow: the empty list, 23 orders on three pages, a declined payment, no answer of the
provider, a payment with the keyboard, an API that was stopped and came back, and a new name of a product in an old order. The list asked every 10 seconds,
showed a status that was changed in the database, and then asked no more. This trial found four faults, now fixed: a cut-off date, a green with too little contrast,
an order number on two lines, and an old "declined" next to a new error. Not checked in the browser: a hidden page and the 429 of paying, which only the
tests have; a screen reader; Linux.

2026-12-31, Phase 2, Milestone 7, part B: in a clean copy of the committed files, lint, type check, 289 unit tests, the build and its size (207.7 kB of 250 kB) passed
for `web/`, and the check of the client in the repository; the Release build had 0 warnings, and 1427 .NET tests passed and 2 were skipped, the two that run only on demand.
New tests give the order screen 14 refusals of the API, each in both languages with the real text of the translation files, and an answer whose amounts do not add up. Eleven
faults put into a copy on purpose were each caught, among them a total and a line sum that the page calculates itself. In a real browser, with the build for production, the
real API, a Keycloak and a SQL Server of their own, since removed, in both languages on a narrow and a wide screen: products with Arabic, English and mixed names, a refused
order without stock, the countdown, a double click that made one order, a total equal to the one in the database, a price that changed, and changed details. The sign-in
page with its two new colours was opened in Arabic. This trial and the new tests found five faults, now fixed: a missing amount was shown as 0, an English address had its full stop at the
wrong end on an Arabic page, a mixed name had no direction of its own in the search, a long English name lost its start there, and an Arabic message on an English page had
its full stop at the wrong end. Not checked: a screen reader, Linux, other browsers, and the host in Compose.

2026-12-30, Phase 2, Milestone 7, part A: lint, type check, 259 unit tests, the check of the client, the build and its size (207.7 kB of 250 kB) passed for `web/`. The
Release build had 0 warnings; 1427 .NET tests passed and 2 were skipped, the two that run only on demand. Ten faults put into a copy on purpose were each caught, among them
no guard for a double click, no countdown, a status that never changes and no notice of another price. In a real browser, with the build for production, the
real API, a Keycloak and a SQL Server of their own, since removed: the customer registered in Arabic with the keyboard; an order above the stock got 409 with the
Arabic name of the product and left nothing in the database; a double click made one order; after a 429 the countdown ran to its end and the button worked again; a price that
changed under the open form was named after the order; a status changed in the database was shown; with the API stopped the page said that the order may exist.
Also on a narrow screen in Arabic. This trial found three faults, now fixed: messages below the end of the screen, two colours with too little contrast, and a
lost focus after "New order".

2026-12-30, Phase 2, Milestone 6, part B: in a clean copy of the committed files, lint, type check, 215 unit tests, the build and its size (205.1 kB of 250 kB)
passed for `web/`; the Release build had 0 warnings, and 1413 .NET tests passed and 2 were skipped, the two that run only on demand. New tests answer the requests of
a fast typist in every order: only the newest answer is shown, and the older requests are cancelled. Five faults put in on purpose were each caught: the last
answer that arrives wins, no cancelling, a request during the typing, one page too few, old products under an error. In a real browser, with the build for
production, the real API and a SQL Server of its own, since removed: both languages on a wide screen with Arabic, English and mixed names, Arabic also on a narrow one, the pages from right
to left, the empty state, no answer of the API, and one request for six fast letters. This trial found two faults, now fixed: the kit cut off the tails of Arabic
letters in the names, and the menu lost its mark when the address had a search. Not checked: a screen reader, a real slow network, Linux, other browsers.
2026-12-30, Phase 2, Milestone 6, part A, with the converted prices, the images, the title and the focus: lint, type check, 204 unit tests, the check of the
client, the build and its size (205.1 kB of 250 kB) passed for `web/`. The Release build had 0 warnings; 1413 .NET tests passed and 2 were skipped, the two that
run only on demand. No model change is pending. After the decision about the price of 1 all .NET tests
ran again. Seven faults put into a copy on purpose were each caught before it: the own price ignored, a free product, the wrong rounding, an old
rate used, a rate that is not saved, a price that is not marked, a time that is not updated. In a real browser, with the dev server, the real API, the real
Frankfurter and a SQL Server of its own, since removed: the job ran at the start and stored three rates, and the products showed their own, their converted and
their missing prices, in both languages, also on a narrow screen. Not checked: an order with a converted price over real HTTP, only in the tests; the host in Compose;
the migration on the volume of Karam; a screen reader; the build for production in a browser; Linux.
2026-12-30, Phase 2, Milestone 6, part A: lint, type check, 196 unit tests, the check of the client, the build and its size (205.0 kB of 250 kB) passed for `web/`; the Release
build had 0 warnings, and 1372 .NET tests passed, without the two that run only on demand. In a real browser, with the dev server, the real API and a SQL Server of its own, since
removed: the list, the search with one request for twelve letters, a refresh that kept it, a page that no longer exists, the empty state of a search and an error of the API, no
answer of the API, a category chosen with the keyboard, Arabic, and a narrow screen in Arabic. This trial found a fault, "back" to a page of a longer category went to page 1,
which is fixed and has a test. Not checked: the build for production in a browser, a screen reader, a signed-in user on this page, Linux.
2026-12-30, Phase 2, Milestone 5, part B: in a clean copy of the committed files, lint, type check, 162 unit tests, the build and its size (202.4 kB of 250 kB) passed for `web/`. The Release build had 0 warnings; 1360 .NET tests passed and 2 were skipped, the two that run only on demand, in 5m 13s. The first full run
found a fault of part A: the host tests did not have the theme of Keycloak, so three failed. Twelve faults
put into a copy on purpose were each caught: the token in the console, in a storage and in an address, a sign-out that keeps the user, the token, the
cache or the way back, one that speaks of an ended session, one that deletes the tokens too early, no renewal, and two in the guard. With the
build for production, one real Keycloak container and a real browser: signing in with the keyboard only, a wrong password, two refreshes that kept the user,
signing out, and "back" afterwards, which loaded the page again without the user. No token was in the storages, the cookies, the addresses or the page. The browser did
not show the kept page after "back", so that case is only proven by a unit test. Not checked: a screen reader, a browser that blocks the cookies
of the frame, Linux.
2026-12-30, Phase 2, Milestone 5, part A: lint, type check, 158 unit tests, the check of the client, the build and its size (202.4 kB of 250 kB) passed for
`web/`; the Release build had 0 warnings, and the 224 architecture tests and the 54 of Identity passed. The pages
of Keycloak were looked at in both languages: signing in, and in Arabic a wrong password and registering with wrong values; the narrow screen in English. The
theme was also proven with the real Compose file. In a separate Compose project, from empty volumes, since removed, with the dev server and a real browser: the three test users
signed in through Keycloak, came back to the private page that they had asked for, and saw the menu of their role, the customer in Arabic, the others in English. The
storages held no token. After a refresh the customer was still signed in. Real calls gave 200, 403 and 404 with the messages of the API. The token was
renewed twice, with the clock of the page moved forward. A sign-out in one tab ended the session of the other one with its next request. With
Keycloak stopped the products page opened, and the sign-in page said it. Not checked: the build for production in a browser, a browser that blocks the cookies of
the frame, Linux, and the rest of the .NET tests.
2026-12-30, Phase 2, Milestone 4: lint, type check, 111 unit tests, the check of the client, the build and its size (173.9 kB of 250 kB) passed for `web/`; the
223 architecture tests, and the 20 tests of the OpenAPI document. Faults put in on purpose were each caught: seven in the HTTP layer, five in `ErrorCode` on
either side, and for the client a changed document, an edit by hand and a client that is not in Git. Nothing in the website calls the API yet, so the
build leaves the HTTP layer and the client out: the size will grow with the first screen. Not checked: a call to the real API, Linux, and the rest of the .NET tests,
because Docker was not running.
2026-12-30, Phase 2, Milestone 3: lint, type check, 46 unit tests, the build and its size (172.9 kB of 250 kB) passed for `web/`, and the 223 architecture
tests. In a browser the dev server showed the empty layout in English (left to right) and in Arabic (right to left), and the choice held after a reload. In a
separate clone `npm ci` worked with npm 8.5.0, and the commit hook let a good commit pass and stopped a bad one. Not checked: a call from the website to the
API, Linux, and the rest of the .NET tests.
2026-12-30, Phase 2, Milestone 2: Release build with 0 warnings; 1351 tests passed and 1 was skipped, the Guid test, in 5m 15s. Six faults put into a copy
of the code on purpose (an action without an operation id, the CORS after the rate limits, an origin and two header names as text, an origin in the shared
settings) were each caught. In a separate Compose project, from empty volumes, since removed: `docker compose up --build` ended with 0, and
without `WEB_ORIGIN` Compose stops with its message. In a real browser a page of `http://localhost:5173` read the Arabic 401 and its `X-Correlation-ID`, and
a page of port 5174 got nothing. Not checked there: a 429 and a download, which only the tests have, and the `.env` of Karam.
2026-12-28, Milestone 17 part B, in two clean clones of the local branch, with their own project and image names: the README was followed as it
is written. The first two starts failed at `dotnet restore`, because the connection broke and every try began from nothing. With the build
cache the start took 444 seconds, and 157 in the second clone. The walkthrough was clicked in Chrome, up to the paid order; also a file and its
image, a declined payment, a provider without an answer, the job that survives `docker stop`, and `down` and `up`. In the second clone
`dotnet test --solution` passed 1297 tests and skipped 1, in 6m 15s (host 402, Application 147, EF Core 114, Identity 50, shared infrastructure 25,
payments infrastructure 12, domain 338, architecture 209). Publishing the image without a network worked. Not checked: a restart of the
machine, Linux or macOS, most rows of "Troubleshooting", and the migration on the volume of Karam. By mistake the local images
`orderflow-host:local` and `orderflow-migrator:local` were built again from this branch; the containers and the data of Karam were not changed.
2026-12-28, the pinned SDK: with 10.0.405 a full Release build had 0 warnings, and the same 1294 tests passed. The SDK image on this machine
(10.0.404) accepts `global.json` too; the images were not built again with it.
2026-12-28, the decisions of ADR-0032: Release build with 0 warnings; 1294 tests passed and 1 was skipped, the Guid test (host 402,
Application 147, EF Core 114, Identity 50, shared infrastructure 25, payments infrastructure 12, domain 338, architecture 206). No model change is pending. Without the fallback policy one test
failed, and with the usual one, which also answers 401 for an unknown address, eleven. In a separate Compose project, from empty volumes, since
removed: `docker compose up --build` ended with 0, the last migration ran and both indexes were gone; 405 answered in both languages, 404
and 401 as before. The main process of each of the four containers was ended: Docker started all of them again, and they were healthy.
Not checked: a real restart of the machine, the new migration on the volume of Karam, and the new CI trigger, which needs a push.
2026-12-28, Milestone 17 part A (documents only): Release build with 0 warnings; 1279 tests passed and 1 was skipped, the Guid test (host 395,
Application 147, EF Core 116, Identity 49, shared infrastructure 25, payments infrastructure 12, domain 336, architecture 199). No model
change is pending. In a separate Compose project, from empty volumes, since removed: `docker compose up --build` ended with 0; the walkthrough
of the README, sent to the API with tokens from the sign-in page of Keycloak, gave the answers that the README names; the URLs answered, and
the dashboard only on its own port. Then the plans of the real queries were read on 200,000 orders ([indexes.md](indexes.md), note L). Every
relative link of the documents has a target, and the three diagrams have a valid syntax. Not checked: the clicks in Swagger itself, the
override file with a failing payment, most rows of "Troubleshooting", `migrations add`, and a clean clone (part B).
2026-12-27, the fixes of the review: Release build with 0 warnings; 1273 tests passed and 1 was skipped, the Guid test (host 395, Application
147, EF Core 116, Identity 49, shared infrastructure 25, payments infrastructure 12, domain 336, architecture 193). No model
change is pending. With the two indexes as they were before, both tests of `IndexPlanTests` failed: the sort and the lookup were real, on an
empty database and with an index hint. `docker compose up --build` in a separate project, from empty volumes, ended with 0 after 487 seconds:
the migration ran, the two indexes have their new columns, the host logged its three schedules, and no password was in the logs of the
host and the migrator. Not checked: the migration on the existing volume of Karam.
2026-12-27, Milestone 16 part B: the whole suite three times in a row, each time in a new folder with only the files that Git would
have, restored and built from nothing (Release, 0 warnings): 1263 passed, 0 failed and 1 skipped (the Guid test) in every run, in
7m 48s, 6m 38s and 7m 04s, with all eight test projects at the same time. No flaky test. The packages came from the NuGet cache of
the machine, and the images of the containers were there already. The Guid test ran alone and passed: version 7 60.0 s and 99.29 %,
random 56.4 s and 99.33 %. The code was read against the 20 rules; nothing in `src` changed. Docker Compose was not run.
2026-12-27, Milestone 16 part A: Release build with 0 warnings; 1263 tests passed and 1 was skipped, the one-million-Guid test that runs
on demand (host 394, Application 144, EF Core 114, Identity 49, shared infrastructure 25, payments infrastructure 12, domain 335,
architecture 190). `dotnet ef migrations has-pending-model-changes` (tool 10.0.16) found no change. The Guid test ran on its own
and passed. Faults put into a copy of the code on purpose were caught by every new kind of check: references, packages, versions,
raw SQL, a query without the executer, DTOs, Mapster, literals, blocking calls, risks, ids, index names, an open controller. The
authorization matrix was only run on the real code, not against a fault. Docker Compose was not run: nothing in `src` changed.
2026-12-27, Milestone 15 part B, on a clean clone in its own folder, with the uncommitted changes of the commit, `.env` copied from the
example and filled in, and other names for the two images: `docker compose up --build` ended with 0 after 561 seconds (every NuGet
package was downloaded: the files of a clone on Windows have CRLF, so the build cache did not match). A job of 18 seconds finished
before `docker stop` returned (exit code 0). With `StopTimeout` 5 seconds, for this check only, a job was interrupted, was queued
again under the same id, ran after the start and succeeded once. While a new ClamAV container loaded its signatures, uploads
answered 503 in Arabic, and 201 after about half a minute. The commands of the README draft were run as they are written.
2026-12-27, Milestone 15 part A: Release build with 0 warnings; 1169 tests passed (architecture 98, the others as below). Six
faults put into the Docker files on purpose (project not copied, root user, no memory limit, variable missing in the example, a real
value for a password, `.env` in the build context) were each caught. `docker compose up --build` in a separate project, from
empty volumes, twice: with the values of the example, and with another value for every port and folder. Six containers: four
healthy, two ended with 0. Order, payment, rate limit, Arabic errors and an upload through ClamAV worked. After `down` and `up` the
file was still there. Every image has tzdata, and every container its memory limit, its log limit and the same time. Only the API
is published on every address; Keycloak and the dashboard only on 127.0.0.1. No password in the layers of our two images or in the
log of the host. Memory: host 131 MB of 512 MB, Keycloak 770 MB of 1 GB, SQL Server 1.2 GB of 2 GB, ClamAV 954 MB of 3 GB. Not
checked: a start with the `.env` and the volumes of Karam.
2026-12-27, the job of the abandoned payments: Release build with 0 warnings; 1148 tests passed (host 393, Application 143, EF Core
114, Identity 49, shared infrastructure 25, payments infrastructure 12, domain 335, architecture 77). Five faults put into the
code on purpose (failed change kept, job that collects, order asked as a customer, time saved after the call, provider error that
ends the run) were each caught.
Compose in a separate project, from empty volumes, with images built by their own Dockerfiles, the job every minute and a wait of
two minutes (for this check only): while the provider was down the job logged an Error and the payment kept waiting; a decline was
recorded and the order stayed Confirmed; collected money paid the order that still waited, and went back for the order that had
expired. One more run changed nothing. No password, secret or token in the log of the host. Memory: host 123 MB of 512 MB.
2026-12-27, Milestone 14 part B: Release build with 0 warnings; 1128 tests passed (host 393, Application 129, EF Core 112,
Identity 49, shared infrastructure 25, payments infrastructure 10, domain 333, architecture 77). In the first full run disk C was
full and Docker Desktop stopped: the host and the EF Core tests failed, and passed when they ran again. Eight faults put into
copies of the code on purpose (stock not completed, order not marked as paid, late payment not refunded, closed payment that
accepts attempts, retry that ignores the order, lost inner exception, timeout not translated, one more catch) were each caught.
Compose in a separate project, from empty volumes, with images built by their own Dockerfiles: a payment completed the movement
and paid the order, and a second one got 409; without an answer 503 in Arabic, with the original exception in the log; five
declined attempts kept the order waiting, the sixth got 429, and after the reservation expired (one minute, for this check only)
the movement was Failed and the order Cancelled. No password, secret or token in the log of the host.
2026-12-27, Milestone 13 part B: Release build with 0 warnings; 1093 tests passed (host 383, Application 118, EF Core 112,
Identity 49, shared infrastructure 25, domain 331, architecture 75), the last run after the change for Rejected files. 18 new tests go from the request to the disk and back with a
real SQL Server and a real ClamAV. Faults put into two copies of the code on purpose (a hash of the first block only, a Rejected
file that is served, an owner without an answer that means yes, a job that is too early, no scan result, no signature check, the
extension of the user, a higher size limit, an order for every customer, a byte[] in the record) were each caught by a test.
Compose in a separate project, from empty volumes, with images built by their own Dockerfiles: upload, anonymous download with the
same bytes, an Arabic name and a name with `../`, EICAR and EICAR in a PDF 422, too large 422, the sixth upload of a minute 429,
a customer 403, no token 401, the list of the records, and the product image. The host was killed while a file was
being scanned: the record stayed Pending, the job marked it as Failed, and the file stayed (a timeout of one minute and a job
every minute, set for this check only). No log line had a file name or a token. Memory: ClamAV 954 MB of 3 GB, host 110 MB
of 512 MB. Part A also showed 503 while ClamAV is stopped, and a file that survives a new host container. Karam's own containers
were not changed.
2026-12-27, Milestone 12 part B: Release build with 0 warnings; 979 tests passed (host 331, Application 95, EF Core 111,
Identity 49, domain 319, architecture 74), in several runs. Four concurrency tests ran 20 times each in a copy of the code:
the last unit, products in both directions, the mix of operations, payments against the job. The first repetition found a
deadlock between orders and payments of the same two products, now fixed and covered by two tests; the 80 rounds after the
fix passed. Seven faults put into the copy on purpose (no stock condition, no status condition, a counter that is not
lowered, no user, no time, no rollback, a job that takes recent reservations) were each caught. Docker Compose was not run.
2026-12-26, Milestone 11: Release build with 0 warnings; 954 tests passed (host 331, Application 82, EF Core 103, Identity 49,
domain 316, architecture 73). Faults put into a copy of the code on purpose (the dashboard on every port, a lock key per run,
a lost renewal of the fetch, a retry of every error, one attempt too many, no correlation id, no time to finish) were each
caught by a test. Compose in a separate project, from an empty volume, with images built by their own Dockerfiles: the
dashboard answered only on its own port, and the published port was closed on the address of the network card. The host was
stopped during a job three times: the job finished first (exit code 0), it was interrupted and ran again after the start, and
the host was killed (exit code 137) and the job ran again after the invisibility timeout (`StopTimeout` 5 seconds and
`SlidingInvisibilityTimeout` 30 seconds, set for the last two only). With a lifetime of one minute, set
for this check only, the job cancelled an unpaid order and gave its stock back. No container log held a password, a secret, a
token, an email, a street or a search text. Memory: host 144 MB of 512 MB. Karam's own containers and images were not changed.
Earlier: a stack trace, a wrong level, a token in the log and a missing correlation id were each caught by a test, and the
log file survived a new container (Milestone 10). Not proven there: the new log file at midnight or at 100 MB, and the
deletion after 31 files.
Earlier: in a real browser, Swagger signed in through Keycloak (Milestone 9).
A customer ordered and paid in Compose, and a second order got 429 (Milestone 8). A second run of the migrator
added nothing (Milestone 6). With a wrong connection string the migrator exited with 1 and the host did not start
(Milestone 5).

## Working notes

- The end-to-end tests are a Compose project of their own, `orderflow-e2e`, with the images `:e2e`. They stay on the disk for a faster next run; `docker image rm` removes them.
- Karam's local `.env` has every line of `.env.example` since 2027-01-01 (17 were added, with the values of the example). Another old `.env` needs them too, or Compose
  stops with a message that names the missing one.
- After a change of the Keycloak theme, `docker compose up --detach --force-recreate keycloak`: it keeps a compressed copy of the old styles, also after a restart. Then reload its
  page without the cache of the browser. Karam must do this once for the new look.
- The container `web` and the dev server use the same port, 5173: stop one of them.
- The dev server and the build of the website need `web/.env`, a copy of `web/.env.example`. Karam's machine has it since 2026-12-30, with
  `VITE_KEYCLOAK_ORIGIN` of Milestone 5.
- TypeScript is 6.0.3, not 7: `typescript-eslint` 8.79.0 accepts nothing from 6.1 on.
- `npm` on Karam's machine is 8.5.0, an old global one that hides the 11.20.0 of Node 26. Both work. The lock file was written with 11.20.0, so change it with that one:
  `node "C:\Program Files\nodejs\node_modules\npm\bin\npm-cli.js" install`. Never run `npm ci --dry-run` with 8.5.0: it ignores the option and deletes `node_modules`.
- Disk C of Karam's machine fills up. On 2026-12-28 the build cache of Docker (11 GB) was deleted and its data file compacted from 20 to 9 GB, both with
  the approval of Karam: about 19 GB are free. The next `docker compose up --build` downloads the packages again. The data file does not shrink
  by itself: run `fstrim` on `/mnt/docker-desktop-disk` in the Docker machine, stop Docker and WSL, then `compact vdisk` in `diskpart` as
  administrator. When the disk is full, Docker Desktop stops and the tests fail with a timeout.
- An existing `.env` needs `CLAMAV_IMAGE=clamav/clamav:1.5` and `CLAMAV_MEM_LIMIT=3g` (Milestone 13), or Compose stops with a
  message. Karam's local `.env` has them since 2026-12-27. The image is about 400 MB.
- The answer of the payment provider is the setting `Payments:SimulatedProvider:Outcome`: `Success`, `Failure` or `Timeout`. Compose does
  not set it, so its host has `Success`. A new start of the host is needed after a change.
- `dotnet run` of the host keeps the files in `src/OrderFlow.HttpApi.Host/data/files` and looks for ClamAV on
  `localhost:3310`. Compose does not publish that port, so an upload then answers 503.
- The EICAR test virus exists only in memory in the tests, in two parts in the source: Windows Defender removes a file with it.
- An existing `.env` needs `HANGFIRE_DASHBOARD_PORT=8082` and `STOP_GRACE_PERIOD=60s` (Milestone 11), or Compose stops with
  a message. Karam's local `.env` has them since 2026-12-27.
- `dotnet run` of the host listens on 5074 and on 8082 (dashboard). Port 8082 is taken while the Compose host runs.
- `dotnet test` needs Docker running (Testcontainers).
- `global.json` asks for an SDK 10.0. The machine of Karam has 10.0.405 since 2026-12-28, next to 11.0.101.
- An existing `.env` needs `DOTNET_RUNTIME_IMAGE`, `MIGRATOR_IMAGE`, `MIGRATOR_MEM_LIMIT` and
  `SQL_DATABASE=OrderFlow` (Milestone 5). Karam's local `.env` has them.
- An existing `.env` also needs the Keycloak block of `.env.example`, with the passwords of the test users, and
  `KEYCLOAK_IMAGE` (Milestone 7). Karam's local `.env` has them since 2026-12-25.
- Run at most two test projects that start a database at the same time. With three, a commit in SQL Server once waited
  longer than its timeout on Karam's machine.
- The database of Karam has the realm without the theme and without Arabic. Change it once in the console, realm `orderflow`, "Realm settings": the login
  theme `orderflow` under "Themes", and Arabic and English under "Localization". Without it, everything works in the old look.
- Keycloak reads the realm file on the first start only. After a change of the file, delete the realm in the console or
  use an empty volume. The first start takes about a minute and a half.
- With a wrong SQL server name or password the migrator fails only after about a minute: EF Core retries.
- On a slow connection the first `docker compose up --build` takes many minutes, or fails when the connection breaks. Start it again: since
  Milestone 17 the packages are in a build cache (`orderflow-nuget`) that survives a failed build.
- The global `dotnet-ef` is 7.0.2, too old for this project. For a migration, install 10.0.16 in a temporary
  folder with `dotnet tool install dotnet-ef --version 10.0.16 --tool-path <folder>`.
- The login of Swagger opens a second window, which the browser pane of the Claude app does not do. Use a real browser.
- `gh` is not installed. Pull requests are opened and merged in the built-in browser, where Karam is signed in to
  GitHub, and only when Karam asks. The app cannot follow their CI: read the checks on the page.

## Log

Newest first, one line per event. Keep the last 15; older history is in Git.

- 2027-01-01: The first CI of the pull request failed once: the countdown of a 429 could show its last second twice. Fixed with a test, and pushed with the approval of Karam.
- 2027-01-01: Karam had the branch pushed and the pull request 19 to `main` opened.
- 2027-01-01: Phase 2, Milestone 13, part B finished and committed with part A: the website is reviewed against every rule, a clean clone works by the README alone, and the text of the pull request is written.
- 2027-01-01: Phase 2, Milestone 13, part A written: the README describes Phase 2, and the glossary, the context map and the indexes know the website.
- 2027-01-01: Phase 2, Milestone 12 finished and committed: every end-to-end test failed against a fault put in on purpose, and the suite passed three times in a row.
- 2027-01-01: Karam had part B of Milestone 12 done after part A.
- 2027-01-01: Phase 2, Milestone 12, part A built, not committed: one command starts a clean system, tests it in a real browser and removes it.
- 2027-01-01: The new look of the website approved by Karam and committed: Karam found a first version too much and a second one too plain, and chose the third, with parcels.
- 2027-01-01: Karam decided that the API marks the direction of a name inside its messages. Built, and committed with the new look. The missing lines of the local `.env` are added.
- 2027-01-01: Phase 2, Milestone 10 finished and committed: every screen is checked in both languages, and seven faults with mixed text and narrow screens are fixed.
- 2026-12-31: Phase 2, Milestone 11 finished and committed, without the open work of Milestone 10: the container of the website is proven, and a missing file is a 404.
- 2026-12-31: Karam approved Milestone 11, part A.
- 2026-12-31: Phase 2, Milestone 11, part A built, not committed: nginx serves the website in Compose, with a strict policy, and signing in and out works through it.
- 2026-12-31: Karam decided: no proxy in nginx, a nonce made by nginx for every answer, and the public addresses at build time.
- 2026-12-31: Karam approved Milestone 10, part A.
