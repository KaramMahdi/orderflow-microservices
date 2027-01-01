# Review of the website

The whole folder `web/` against every rule of "Frontend rules" in [AGENTS.md](../AGENTS.md) and [frontend.md](frontend.md), at the end of Phase 2 (2027-01-01).
Read were the code, the tests, the scripts, the settings, the Dockerfile and the nginx configuration. The generated client was only checked for being generated.

"Met" means that no violation was found. "Partly" names every violation that was found. A line number is the one of this commit.

- [The rules](#the-rules)
- [Fixed in this review](#fixed-in-this-review)
- [For Karam](#for-karam)
- [The numbers](#the-numbers): npm audit, size, accessibility, Lighthouse

## The rules

| # | Rule | Result | Violations, or how it was checked |
|---|------|--------|-----------------------------------|
| 1 | No business rules | Met | The total, the status, the available quantity and every price come from the API. The checks of a form and of a file are repeated by the API |
| 2 | No hard-coded text | Met | The lint finds a text in a template, `messageKeys.test.ts` a missing or an unused key. The names of the two languages in the switch are in the message files too |
| 3 | No hard-coded values | Partly | Protocol numbers in the code: `web/src/shared/api/http.ts:111` (204) and `web/src/shared/session/sessionStore.ts:24` (400). Each one is used once. In the tests: the time limits of `web/e2e/files.e2e.ts:17` and `web/e2e/orders.e2e.ts:52,72` |
| 4 | Generated API client, one HTTP layer | Met | `npm run check:client` finds no difference. One `fetch` outside the layer, `web/src/shared/session/sessionStore.ts:94`: it asks Keycloak, and the rule names it as the exception |
| 5 | Token in memory only, no secrets | Met | The storages hold the language, the colours and the way back after the sign-in. The one `console.error` (`web/src/app/createOrderFlowApp.ts:26`) writes an error, which holds no token. `web/.env.example` has two public addresses |
| 6 | One UI kit, both directions, logical CSS | Met | Vuetify 4 only. No `left` or `right` in the CSS. Every screen was opened in both languages |
| 7 | Packages pinned and approved | Met | Every version in `web/package.json` is exact, and the lock file is committed. axe and Lighthouse were run from outside the repository, so no package was added |
| 8 | TypeScript strict | Met | No `any`, no `!`, no `@ts-` comment. Two casts, each with its reason: `web/src/shared/api/http.ts:55`, `web/src/shared/ui/vuetify.ts:19` |
| 9 | Official Vue style guide | Met | `flat/recommended-error`, no warning. One `eslint-disable`, with its reason: `web/src/shared/session/sessionStore.ts:94`. Four drawings have no script, because they have no logic |
| 10 | One responsibility, smart apart from presentational | Partly | `web/src/features/orders/OrderSummary.vue:47` only shows an order, but contains `OrderPayment`, which calls the API. `web/src/features/orders/DraftLines.vue:59` and `web/src/shared/ui/AddressFields.vue:30,41,51,60` write into the object that they were given, instead of sending an event |
| 11 | Under about 200 lines | Met | The longest is `ProductsPage.vue` with fewer than 150 |
| 12 | Logic that is not about drawing is in a composable with a unit test | Partly | In a page: `web/src/features/products/ProductsPage.vue:31-90`, `web/src/features/orders/CreateOrderPage.vue:30-58`, `web/src/features/orders/OrderPayment.vue:30-77`, `web/src/features/files/UploadImage.vue:32-86`. Composables that only the tests of their pages cover: `useDownload`, `useMyOrder`, `useProductsAddress`, `useAppearance`, `useMenuItems`, `useCurrencies`, `useMyCustomer`, `useLanguage` |
| 13 | Simple conditions in templates | Met | |
| 14 | State: local, Pinia for the session, TanStack Query for the server | Met | One store, `web/src/shared/session/sessionStore.ts`. No data of the API is copied into it |
| 15 | Safe page | Met | No `v-html`, no inline script or style. The end-to-end tests fail when the policy blocks something |
| 16 | Lazy routes, requests cancelled, none without a guard | Partly | Every read is cancelled. An upload is not: `web/src/features/files/UploadImage.vue:63-66` goes on when the screen is left. An order and a payment go on too, on purpose: cancelling would not say whether they were done |
| 17 | Accessibility | Partly | axe finds nothing any more, see [the numbers](#accessibility). An animated GIF moves without a way to stop it (`web/src/features/products/ProductCard.vue`), and on the page of Keycloak the message of a wrong password is not tied to its field |
| 18 | Performance | Partly | The size is within the budget, images have a size and are lazy-loaded, and lists are paged. But a card loads the picture as it was uploaded, up to 5 MB: the API has no small version. On a phone the scores are below 90, see [the numbers](#lighthouse) |
| 19 | Less code | Met | After this review no unused component, export, text or key is known |
| 20 | Tests of behaviour, queries by role and text | Partly | `web/e2e/languages.e2e.ts:6,36` reads the element `html`, which has no role. `querySelector` in `web/src/app/appearance.test.ts:120`, `web/src/features/files/ProductImagePage.test.ts:375,384,394` and `web/src/features/files/saveFile.test.ts:50` proves that something is **not** in the page, or reads a `meta` element |

## Fixed in this review

Each change of behaviour got its test first, and the test failed before the change.

| What | Where |
|------|-------|
| The box of the colours was announced as a menu and had no name for its parts. Now it is a dialog with a group (found by axe) | `web/src/app/layout/AppearanceMenu.vue` |
| An empty list was announced before the first product of an order (found by axe) | `web/src/features/orders/DraftLines.vue` |
| The page that is no longer there, the value in the address, and the pause in the typing were each written two or three times. They are three composables now, with tests: `usePageCount`, `useAddressValue`, `useTypingPause` | `web/src/shared/ui` |
| The path of the first page was written three times, the key of the product lists three times, and a page number once as a literal | `config.paths.products`, `PRODUCTS_KEY`, `FIRST_PAGE` |
| A component had a colour of its own, the shadow of a card | `web/src/shared/ui/look.css`, `web/src/features/products/ProductCard.vue` |
| Three types were exported and used nowhere else | `web/src/shared/session/sessionStore.ts`, `web/src/shared/ui/themes.ts` |

## For Karam

Not fixed, because each one is larger, or a decision. None of them stops the merge.

| # | Point | Options |
|---|-------|---------|
| 1 | The data logic of four pages is in the page (rule 12) | Move it into composables with tests of their own; or accept it, because the tests of the pages cover it |
| 2 | `OrderSummary` contains `OrderPayment`, and two parts of the form write into their object (rule 10) | A slot and events; or accept it |
| 3 | An upload goes on when the user leaves (rule 16) | Cancel it; go on, as today |
| 4 | Small versions of the pictures (rule 18) | The API makes them, which needs a package for images; a lower limit than 5 MB; as today |
| 5 | The first load on a phone (rule 18) | Load Keycloak and parts of the kit later; as today |
| 6 | Six warnings of `npm audit` in development tools, two of them "high" | Wait for new versions of Orval and `@vue/test-utils`; an `overrides` in `package.json` for `js-yaml`; npm's own "fix" is an older Orval, 7.11.2 |
| 7 | Lighthouse misses a description of the page | Add one; or leave it, because ADR-0039 says that no search engine has to find this website. It would be a text outside the message files, in one language. The second finding, "robots.txt is not valid", is no fault of the website: the Content-Security-Policy stops the request of Lighthouse itself |
| 8 | An animated GIF cannot be stopped (rule 17) | Show the first picture only; refuse animated ones; as today |

## The numbers

Measured on 2027-01-01 on the machine of Karam, with the image of the website behind nginx, the real API, Keycloak, SQL Server and ClamAV, 24 products and one order.
The plan speaks of five screens. All six are here, and the details of an order.

### npm audit

What the browser gets, `npm audit --omit=dev`:

```text
found 0 vulnerabilities
```

Everything, the development tools included, `npm audit`:

```text
glob  9.0.0 - 15.0.13
Severity: moderate
Glob : `ignore` patterns lack the braceExpandMax limit applied to `pattern` - https://github.com/advisories/GHSA-qxr8-q827-836c
Glob: includeChildMatches:false ignore pattern built from unescaped directory name leaks children and suppresses siblings - https://github.com/advisories/GHSA-ph72-6qx5-m2gq
Glob: Bypass of childrenIgnored() in GlobWalker.#step() and Processor.processPatterns() for Literal Path Prefixes - https://github.com/advisories/GHSA-w4g8-mp59-hhc3
Depends on vulnerable versions of minimatch
fix available via `npm audit fix`
node_modules/glob
  js-beautify  1.14.9 - 2.0.3
  Depends on vulnerable versions of editorconfig
  Depends on vulnerable versions of glob
  node_modules/js-beautify

js-yaml  4.0.0 - 4.3.2
Severity: high
js-yaml: Uncontrolled Resource Consumption - https://github.com/advisories/GHSA-2xrw-5p2q-h55j
fix available via `npm audit fix --force`
Will install orval@7.11.2, which is a breaking change
node_modules/js-yaml
  orval  >=7.12.1
  Depends on vulnerable versions of js-yaml
  node_modules/orval

minimatch  7.0.0 - 11.0.7
Severity: moderate
minimatch has potential denial of service via globparts amplification - https://github.com/advisories/GHSA-g3hv-75wg-m249
minimatch: minimatch.escape() output matches more or less than the literal input - https://github.com/advisories/GHSA-c859-jr93-m5j4
fix available via `npm audit fix`
node_modules/editorconfig/node_modules/minimatch
node_modules/glob/node_modules/minimatch
  editorconfig  1.0.3 - 3.0.2
  Depends on vulnerable versions of minimatch
  node_modules/editorconfig
    js-beautify  1.14.9 - 2.0.3
    Depends on vulnerable versions of editorconfig
    Depends on vulnerable versions of glob
    node_modules/js-beautify
  glob  9.0.0 - 15.0.13
  Depends on vulnerable versions of minimatch
  node_modules/glob

6 vulnerabilities (4 moderate, 2 high)

To address issues that do not require attention, run:
  npm audit fix

To address all issues (including breaking changes), run:
  npm audit fix --force
```

None of these packages is in the bundle. Those below `@vue/test-utils` run in the unit tests only, and the one below Orval reads our own `openapi.json`.

### Size

`npm run size`, JavaScript and CSS of the first load after gzip:

```text
First load: 211.4 kB of 250 kB (gzip)
```

### Accessibility

axe-core 4.14.1 through Playwright, with the rules of WCAG 2.0, 2.1 and 2.2 in the levels A and AA, and the best practices. Each row was scanned at 1280 and at 390 pixels, in English
and in Arabic, by day and by night, in the blue of a first visit: 96 scans. In italics: what a screen shows only after an action.

| Screen, or state of one | Scans | Violations | Rules passed, 1280 | Rules passed, 390 |
|---|---|---|---|---|
| sign in | 8 | 0 | 32 | 30-31 |
| products | 8 | 0 | 46 | 46 |
| new order | 8 | 0 | 41 | 40 |
| my orders | 8 | 0 | 42 | 42 |
| product image | 8 | 0 | 49 | 49 |
| my details | 8 | 0 | 40 | 39 |
| order details | 8 | 0 | 41 | 40 |
| *nothing found* | 8 | 0 | 39 | 38 |
| *colours open* | 8 | 0 | 47 | 47 |
| *product list open* | 8 | 0 | 45 | 44 |
| *order with a line* | 8 | 0 | 43 | 42 |
| *wrong field* | 8 | 0 | 40 | 39 |

Before this review there was one violation, `region` (moderate), in *colours open*, in all eight looks.

axe left four rules undecided, for a person to look at:

| Rule | Where | What was found |
|------|-------|----------------|
| `color-contrast` | The texts of the buttons, everywhere | axe cannot see through a layer that the kit puts over a button. `themes.test.ts` measures the contrast of the colours of all ten looks |
| `aria-valid-attr-value` | The buttons of closed menus and selects | `aria-controls` names a box that the kit makes only when it opens |
| `scrollable-region-focusable` | *Product list open* | The list of the kit scrolls with the arrow keys of its field |
| `target-size` | *Product list open*, 390, Arabic | A field that lies under the open list |

Not checked: a screen reader, and the other four colours with axe.

### Lighthouse

Lighthouse 13.9.1 with Chrome 159, headless, every run with an empty cache, as on a first visit. All screens but "products visitor" and "sign in" with a signed-in administrator. FCP, LCP, TBT and CLS are the first
and the largest paint, the blocked time and the movement of the layout.

A phone: the standard simulation of Lighthouse, a slow 4G network and a processor four times slower. Three runs each:

| Screen | Run | Performance | Accessibility | Best practices | SEO | FCP | LCP | TBT | CLS | Speed index |
|---|---|---|---|---|---|---|---|---|---|---|
| sign in | 1 | 81 | 100 | 100 | 82 | 2.4 s | 3.4 s | 320 ms | 0.003 | 2.4 s |
| sign in | 2 | 84 | 100 | 100 | 82 | 2.3 s | 3.3 s | 250 ms | 0.003 | 2.3 s |
| sign in | 3 | 82 | 100 | 100 | 82 | 2.4 s | 3.4 s | 300 ms | 0.003 | 2.4 s |
| products visitor | 1 | 71 | 100 | 100 | 83 | 2.4 s | 3.5 s | 680 ms | 0 | 2.4 s |
| products visitor | 2 | 68 | 100 | 100 | 83 | 2.4 s | 3.3 s | 930 ms | 0 | 2.4 s |
| products visitor | 3 | 72 | 100 | 100 | 83 | 2.4 s | 3.4 s | 690 ms | 0 | 2.4 s |
| products | 1 | 75 | 100 | 100 | 83 | 2.4 s | 3.3 s | 550 ms | 0.013 | 2.4 s |
| products | 2 | 66 | 100 | 100 | 83 | 2.5 s | 3.4 s | 1,000 ms | 0.013 | 2.5 s |
| products | 3 | 72 | 100 | 100 | 83 | 2.4 s | 3.4 s | 710 ms | 0.013 | 2.4 s |
| new order | 1 | 68 | 100 | 100 | 82 | 2.4 s | 4.4 s | 540 ms | 0.013 | 2.4 s |
| new order | 2 | 69 | 100 | 100 | 82 | 2.3 s | 4.4 s | 520 ms | 0.013 | 2.3 s |
| new order | 3 | 68 | 100 | 100 | 82 | 2.4 s | 4.4 s | 540 ms | 0.013 | 2.4 s |
| my orders | 1 | 76 | 100 | 100 | 82 | 2.3 s | 4.1 s | 330 ms | 0.013 | 2.3 s |
| my orders | 2 | 77 | 100 | 100 | 82 | 2.4 s | 4.1 s | 300 ms | 0.013 | 2.4 s |
| my orders | 3 | 78 | 100 | 100 | 82 | 2.3 s | 4.1 s | 300 ms | 0.013 | 2.3 s |
| product image | 1 | 77 | 100 | 100 | 83 | 2.4 s | 3.7 s | 400 ms | 0 | 2.4 s |
| product image | 2 | 81 | 100 | 100 | 83 | 2.3 s | 3.5 s | 320 ms | 0.013 | 2.3 s |
| product image | 3 | 77 | 100 | 100 | 83 | 2.4 s | 3.6 s | 440 ms | 0 | 2.4 s |
| my details | 1 | 75 | 100 | 100 | 82 | 2.4 s | 4.2 s | 360 ms | 0.013 | 2.4 s |
| my details | 2 | 76 | 100 | 100 | 82 | 2.3 s | 4.2 s | 340 ms | 0.013 | 2.3 s |
| my details | 3 | 67 | 100 | 100 | 82 | 2.5 s | 4.5 s | 550 ms | 0 | 2.5 s |
| order details | 1 | 59 | 100 | 100 | 82 | 2.3 s | 4.2 s | 1,170 ms | 0.013 | 2.3 s |
| order details | 2 | 79 | 100 | 100 | 82 | 2.3 s | 4.2 s | 230 ms | 0.013 | 2.3 s |
| order details | 3 | 61 | 100 | 100 | 82 | 2.6 s | 4.5 s | 810 ms | 0.013 | 2.6 s |

A desktop, one run each:

| Screen | Performance | Accessibility | Best practices | SEO | FCP | LCP | TBT | CLS | Speed index |
|---|---|---|---|---|---|---|---|---|---|
| sign in | 100 | 100 | 100 | 82 | 0.5 s | 0.8 s | 20 ms | 0.001 | 0.5 s |
| products visitor | 99 | 100 | 100 | 83 | 0.5 s | 0.8 s | 40 ms | 0 | 0.8 s |
| products | 100 | 100 | 100 | 83 | 0.5 s | 0.7 s | 20 ms | 0.005 | 0.6 s |
| new order | 99 | 100 | 100 | 82 | 0.5 s | 1.0 s | 10 ms | 0.005 | 0.5 s |
| my orders | 99 | 100 | 100 | 82 | 0.6 s | 1.0 s | 40 ms | 0.005 | 0.6 s |
| product image | 99 | 100 | 100 | 83 | 0.5 s | 0.8 s | 10 ms | 0.005 | 0.6 s |
| my details | 99 | 100 | 100 | 82 | 0.5 s | 0.9 s | 0 ms | 0.005 | 0.5 s |
| order details | 99 | 100 | 100 | 82 | 0.5 s | 1.0 s | 0 ms | 0.016 | 0.6 s |

What costs the time on a phone, in every run:

- The page is drawn by JavaScript (ADR-0039). Of its largest file, 196 kB as nginx sends it, a large part is not used on the first screen: Vue, Vuetify, vue-i18n, Keycloak and both languages.
- The CSS, 55 kB as nginx sends it, comes before the first paint: about 0.4 seconds.
- On the products, the images of the API have no time to live in the cache of the browser, so each visit loads them again.

What lowers the score for SEO, in every run: no description of the page, and a `robots.txt` that Lighthouse could not ask for, because the policy of the page stops its request. The fifth category of Lighthouse 13,
"agentic browsing", is 50 in every run: its files for AI agents, such as `llms.txt`, do not exist, and nobody asked for them. The cache for the way back of the browser was switched off by the command line of the measurement.
