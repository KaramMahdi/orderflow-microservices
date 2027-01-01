# Before Phase 3, Redis

What must be decided before Phase 3 starts, what Phase 2 leaves open, and what the website will need. Written at the end of Phase 2 (2027-01-01).
**Nothing here is a decision:** every line waits for Karam, and every risk gets its ADR. The options come from [risks.md](risks.md); "What the code says today" was read
in the code of this branch.

## Risks of the phase

| ID | Question | Options | What the code says today |
|----|----------|---------|--------------------------|
| R-007 | Redis is down | Read from SQL Server (fail open); fail (fail closed); a circuit breaker around the calls of the cache | `ICacheService` has no answer for it: its remark names the three open risks. The host checks no Redis in `/health` yet. For the texts of the errors the last value in memory is already the last way out (ADR-0021) |
| R-008 | The cache is stale after a change | Time to live only; removing the entry when something is written; both | See "What the product list holds" below. `ICacheService.RemoveAsync` removes one key, and a list has one key for each page, category or search, so removing "the product list" needs more than the contract has |
| R-009 | Many requests build the same entry at once | A lock per key; times to live with a random part; accept it | The product list costs several queries: the page, the count, the stock, and the exchange rates for a missing price |
| R-010 | The memory of Redis is full, and where the cart lives | `maxmemory` with `allkeys-lru`, `volatile-lru` or `noeviction`; the cart in Redis or in SQL Server | There is no cart at all: no aggregate, no endpoint, no screen. With a policy that evicts, a cart in Redis can disappear. With `noeviction` a full Redis refuses to write |
| R-059 | A text of the table is edited | An endpoint for administrators that changes the table and deletes the hash; time to live only; a message through Redis; the files again with every deploy | Nobody can edit a text today. The seed only adds and never changes a row, so a corrected file does not reach an existing database |

### What the product list holds

The plan says "cache the product list and invalidate it when a product changes". Since Phase 2 the list changes for more reasons than a product:

| In the list | Changes when |
|-------------|--------------|
| Name, price, image, active or not | A manager changes the product |
| **Available quantity** (ADR-0040) | Somebody orders, a reservation ends, a manager corrects the stock |
| **Converted price** (ADR-0044) | The job stores new exchange rates, every hour |

So R-008 has a second question: is the available quantity a part of the cached list, or read each time? It changes with every order. An old number in the list sells
nothing twice, because the order checks the real stock (ADR-0001), but a user sees it, and a refused order uses up the one order of the minute (ADR-0002).

## Other points to decide

| # | Point | Why it matters | Options |
|---|-------|----------------|---------|
| 1 | Which context owns the cart (H3 of [event-storming.md](event-storming.md)) | R-010 and the split of Phase 5 depend on it | Orders; a context of its own; Catalog |
| 2 | **Is there a cart in Phase 3, and a screen for it?** | The plan speaks of "the cart screen", but the scope of the website has none, and a new screen is a new decision (ADR-0040). Today the draft of an order lives in the form and is gone after a refresh | A cart with a seventh screen; the form of the new order keeps its draft in the cart; no cart |
| 3 | Is the cart of a visitor possible, or only of a signed-in user? | The key of the cart, and what happens when a visitor signs in | Signed-in users only; visitors too |
| 4 | Do the end-to-end tests run in the CI? | The plan runs them on the stack with Redis, and again with Redis stopped. They take about four minutes, twice | On demand, as today; in the CI as a job of its own |
| 5 | Redis and its packages | A new image, a new memory limit, and a NuGet package that only `Shared.Infrastructure` may reference | The reference PDF names `Microsoft.Extensions.Caching.StackExchangeRedis`. Its interface offers no hashes, and the plan wants one hash for the texts of a module and language, so `StackExchange.Redis` may be needed too |

The memory of Docker: the limits of today add up to about 6.6 GB for the containers that stay, and the README asks for about 7 GB. Redis comes on top.

## What the website needs in Phase 3

From `orderflow-phases-plan.pdf`, Phase 3, "Frontend changes this phase requires":

| Plan | What is there today | What is to do |
|------|---------------------|---------------|
| The cart screen follows R-010: when the cart lives in Redis, a lost cart is a normal case, shown as an empty cart with a clear message, not as an error | No cart and no screen | Wait for points 1 to 3 |
| The stale window of R-008 can be seen in the product list: a changed price can appear late. Decide whether the page shows a button to refresh, and test it | The products have no such button ("My orders" and the files have one). TanStack Query keeps a list for 30 seconds (ADR-0043), which comes on top of the window of Redis. After an order the website reads the list again, and would then get the old quantity from Redis | Decide about the button. Then the button, its texts in both languages, and its test |
| A new or edited translation reaches the messages without a release of the website: nothing may keep a text of a message for ever | The website shows the message of the API (ADR-0040) and keeps none outside the cache of TanStack Query, which is in memory. Its own texts by `ErrorCode` are in the bundle, and are used only for an answer without a message | A test that an edited text is shown with the next request |
| The Playwright suite runs again on the stack with Redis, and again with Redis stopped | `npm run test:e2e` starts the whole Compose file, so Redis will be in it | A second run with Redis stopped |

The generated client changes with every new endpoint: `web/openapi.json` and the client are made again ([commands.md](commands.md), "Website").

## Left open by Phase 2

- The questions waiting for Karam are in [project-state.md](project-state.md), and what the review of the code left is in [frontend-review.md](frontend-review.md), "For Karam".
- Everything that is known to be missing is in "Known gaps in the code" of [project-state.md](project-state.md).
- After the merge, the new branch `phase-3-redis` starts from `main`, not from the branch of Phase 2 (ADR-0019).
