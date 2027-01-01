# Frontend rules

The rules for the website of Phase 2, in full. [AGENTS.md](../AGENTS.md) holds the short form, "Frontend rules". Written by Karam
(2026-12-29). They apply to everything in `web/`, next to the golden rules and the session rules of AGENTS.md.

The versions are pinned in `web/package.json`.

## How to run

In the folder `web`, with Node 26 or newer. The same commands, ready to copy, are in [commands.md](commands.md), "Website".

1. `npm ci` installs the packages and the commit hook.
2. Copy `.env.example` to `.env`, once. It names the addresses of the API and of Keycloak.
3. `npm run dev` starts the website on <http://localhost:5173>. Keycloak must run to sign in, and the API as soon as a screen
   reads data. The port is fixed: Keycloak and the API know no other one.

`docker compose up --build` also starts the website, built and served by nginx, on the same port: stop the container `web` before you start the
dev server. A change of an address in the `.env` of the repository needs `--build`.

## The checks

The job "Website" of the CI runs these scripts, except the end-to-end tests, in this order, after `npm ci`. Each one ends with an error code when something is wrong. The build needs
`VITE_API_ORIGIN` and `VITE_KEYCLOAK_ORIGIN`, from `web/.env` or from the environment.

| Script | Checks |
|--------|--------|
| `npm run lint` | ESLint without a single warning, then the layout with Prettier. It changes no file |
| `npm run type-check` | The types, in the templates too |
| `npm test` | The unit tests. One of them compares `ErrorCode` with the C# file of the backend, so it needs the whole repository |
| `npm run check:client` | Generates the client again, and fails when Git shows a difference. A new client must be staged first |
| `npm run build` | The types again, and the build for production |
| `npm run test:e2e` | The whole system in a real browser. Not in the CI, and not needed for every change: see "End-to-end tests" |
| `npm run size` | The size of the build, so run it after the build. The first load, JavaScript and CSS after gzip, must stay below 250 kB (Karam, 2026-12-30). The budget is in `web/scripts/check-bundle-size.js` |

The commit hook runs ESLint and Prettier on the staged files of `web/`. The first check of CI is the same for all files, so a commit without the hook is
found there.

## The folders of `web/`

A folder belongs to a feature, not to a kind of file: the components, composables and tests of a screen are together.

| Folder | Holds |
|--------|-------|
| `src/app` | What makes one website out of the parts: `createOrderFlowApp.ts` puts the plugins together and holds the handler of unexpected errors, `App.vue` is the frame of every page |
| `src/app/router` | The routes with their roles, and the guard. Each screen is loaded when it is opened |
| `src/app/layout` | The parts of the frame: the header with the logo, the menu (in the header, and at the lower edge of a phone or a tablet), signing in and out, the choice of the colours, and the switch of the language |
| `src/features/auth` | The sign-in page |
| `src/features/products` | The products: the page with its queries, the filters, the cards with their images, and what the address keeps |
| `src/features/customers` | "My details": registering as a customer, and changing the details |
| `src/features/orders` | Create an order: the form, and the placed order. My orders, the details of an order, and paying |
| `src/features/files` | The image of a product: choosing the product, uploading with its progress, the files with their status, and the download |
| `src/shared/api` | The one HTTP layer, the error class, the texts of the errors, `useChange` for everything that changes something, `followChanges` for data that can change by itself, and the data that more than one feature reads |
| `src/shared/api/generated` | The generated client. Never edited |
| `src/shared/session` | Who is signed in: the store, the roles, the way back after the sign-in |
| `src/shared/config` | The one config module: the addresses of the API and of Keycloak, timeouts, retries, page sizes, the paths of screens and the lengths of fields |
| `src/shared/i18n` | The texts in both languages, the direction, the remembered choice of the user, and how money and times look |
| `src/shared/ui` | The look: the themes, `look.css`, the icons and the drawings. The components (such as the product search and the image of a product), rules and countdown that more than one feature uses |
| `test` | The setup of the unit tests, `renderPage` and `mockApi` for the test of a page, and the tests of the lint rules, of the polling, of `ErrorCode`, of the page sizes, of the limits of an upload and of the lengths of fields. Every other test is next to its file, as `*.test.ts` |
| `e2e` | The end-to-end tests with Playwright, and the data that they need |
| `scripts` | The checks of the size of the build and of the generated client, and the start of the end-to-end tests |

- A feature may use `src/shared`, never another feature. `src/shared` knows no feature. Only `src/app` knows them all.
- `@/` stands for `src/`.
- An empty folder has a `.gitkeep`. Delete that file with the first real one.
- An error that has a text in `correlationId`, such as `ApiError`, shows it in the message for unexpected errors.

## What the website is, and what it is not

- The frontend lives in `web/`.
- It never contains business rules. The backend enforces everything. Permissions in the UI only hide what a role cannot use
  (R-035, [ADR-0037](decisions/ADR-0037-permissions-in-the-website.md)). A check in the browser, such as the size of a file, is a
  convenience: the API checks again.
- Its scope is the six screens of [ADR-0040](decisions/ADR-0040-scope-of-the-website.md). A new screen is a new decision.

## Texts and errors

- No hard-coded text. Every visible string is a vue-i18n key, in Arabic and in English. That includes labels for screen readers, the
  title of the page and the texts of empty lists.
- **Errors show the message of the API,** which is already in the language of the user
  ([ADR-0040](decisions/ADR-0040-scope-of-the-website.md), confirmed by Karam on 2026-12-29). One code can mean several things: "out of
  stock" and "already paid" are both 409.
- The website has its own text, a vue-i18n key chosen by the `ErrorCode`, only when an answer has no message. When no answer comes at
  all, there is no code either: that case has a key of its own.
- The lint fails for a text that is written into a template: plain text, a text attribute such as `label` or `aria-label`, and a string in an
  expression. `web/test/lintRules.test.ts` proves it. It does not see a text in the `<script>` part, or in a prop that is not in the list
  `TEXT_ATTRIBUTES` of `web/eslint.config.js`: add such a prop there.
- Code never compares or searches the text of a message. What the website does after an error depends on the `ErrorCode` only.

### Add a translation key

1. Add the key to `web/src/shared/i18n/messages/en.json` and, with the same name, to `ar.json`. A test fails when one of them misses it,
   when a text is empty or not translated, or when the two have different placeholders. `web/test/messageKeys.test.ts` also fails for a key that the code uses and
   nobody wrote, and for a key that nobody uses. Write the whole key as one text, or as `` `group.${value}` ``: the test finds no other form.
2. Group it by where it is used: `app`, `actions` for buttons that many screens have, `errors`, or the name of the feature, for example
   `products.search`. Write the names in camelCase.
3. Show it with `const { t } = useI18n()` and `t('products.search')`. A value goes in by name: `"found": "{count} products"` with
   `t('products.found', { count })`.
4. Look at the screen in both languages. Put a number, an id or a code inside Arabic text into `<bdi>`, or its parts can change their order.
   The same holds for a name that a user typed and for a message of the API: either can be in the other language.
   Such a name inside a sentence of ours goes in through a slot of `<I18nT>`, with a `<bdi>` in it, as in `ProductsPage.vue`. The option of a select needs a
   `<bdi>` too, and a field in which the user writes a text needs `:dir="textDirection(value)"`.

Every number, amount, time and size goes through `n` of vue-i18n or through `useFormats`, also a number inside a text: `t('products.found', { count: n(total) })`.
A time of the API is the clock of the server and has no time zone: show it only with `formatServerTime`, with the
words "server time" next to it or in the head of its column, and never calculate with it.

The texts of Vuetify itself come with the kit, in both languages. Do not translate them again.

## Values and configuration

- No hard-coded values. API paths, timeouts, page sizes and limits live in one config module.
- The paths of the single operations are part of the generated client. Nobody writes them a second time.
- The public addresses of the API and of Keycloak come from `.env`
  ([ADR-0038](decisions/ADR-0038-website-in-an-nginx-container.md)). For the Vite dev server that is `web/.env`, a copy of
  `web/.env.example`. The build and the dev server stop with a message when an address is missing.
- The browser calls the API directly, on another origin. Vite has no proxy ([ADR-0035](decisions/ADR-0035-website-and-api-on-different-origins.md)).
- Never put a secret in the frontend. Everything in the bundle is public.

## The API client and the token

- The client is generated from the OpenAPI document (R-034, [ADR-0036](decisions/ADR-0036-generated-typescript-client.md)). Never edit
  generated code: change the API and generate again.
- Never call `fetch` for the API outside the one HTTP layer. That layer adds the token and the language, and handles the errors. The lint fails
  for a `fetch` anywhere else. There is one exception, with its reason in the code: the session store asks Keycloak, not the API, whether it is there.
- Never log the token, and never store it anywhere except where R-032 says: in memory only
  ([ADR-0034](decisions/ADR-0034-browser-token-in-memory.md)). Not in `localStorage`, `sessionStorage`, IndexedDB or a cookie, and not
  in a URL that we build.
- Cancel the requests of a screen when the user leaves it.
- The client encodes every id in a path (`urlEncodeParameters` in `orval.config.ts`): an id can come from the address of a page, and must not lead to another
  address of the API.
- After a change of the API, write `web/openapi.json` again and run `npm run generate`. Both commands are in [commands.md](commands.md),
  "Website".
- Never fire requests in a loop, or in a watcher without a guard. A guard is, for example, a debounce, a check that the value really
  changed, or a request that is cancelled by the next one.

### The session

`useSessionStore` in `web/src/shared/session` knows who is signed in. `keycloak-js` holds the tokens, in memory only. They are not in the state of
the store, so no plugin or tool of Pinia can show or save them.

| When | What happens |
|------|--------------|
| The page opens, or is refreshed | A hidden frame asks Keycloak. A public page does not wait for it, a private one does. Without a session the user stays a visitor |
| "Sign in" | The website first asks whether Keycloak is there, then leaves for its page, in the same language. The way back is a path of this website, kept in `sessionStorage` until the return |
| A request | The token is renewed first when it ends in less than 30 seconds |
| Keycloak refuses to renew, or the API answers 401 | The tokens and the cache of TanStack Query are deleted. The sign-in page says that the session has ended, and leads back afterwards |
| Keycloak does not answer | The old token is used until its end. After that a request fails like one without an answer, and the user stays on the page |
| "Sign out" | The session at Keycloak ends too. The tokens, the user, the cache and the way back are deleted from the page as well, because the browser can show it again after "back". The user then sees the sign-in page |

Until the answer of Keycloak, `keycloak-js` keeps a random number and the secret of this one sign-in in `localStorage` (`kc-callback-…`). They are no tokens.

The page of Keycloak has its own files, in `docker/keycloak/themes/orderflow`. They have the look of a first visit, because
Keycloak cannot know the colours that the user has chosen. Change a colour in `web/src/shared/ui/defaultColors.ts` there too: a test of
`Identity.Infrastructure.Tests` compares both. Keycloak keeps a compressed copy of every style, also after a restart. After a change of the theme run
`docker compose up --detach --force-recreate keycloak`, and reload the page without the cache of the browser.

### Add a screen

Add it to `web/src/app/router/routes.ts`, with a `titleKey` and an `icon`: the text in the menu, which is also the title of the page, and its picture. `isHiddenFromMenu`
keeps a screen out of the menu. A route needs a session, unless it says `isPublic`. `roles`
names who can use it. The menu and the guard both read this one place. They are **not** a security control (R-035): the API decides.

Give the screen one `h1`. After a change of the screen the focus moves to it (`announceScreen.ts`), so a screen reader says where the user is.

### Call the API

A screen imports the operation from `@/shared/api/generated/api` and passes on the signal of TanStack Query:

```ts
const { data, error } = useQuery({
  queryKey: ['products', id],
  queryFn: ({ signal }) => getProduct(id, { signal }),
})
```

A failed request is always an `ApiError`, with the `code`, the message of the API, the `correlationId` and, after a 429, `retryAfterSeconds`.
Show it with `errorText(error, t)` from `@/shared/api/errorText`.

| What happens | What the HTTP layer does |
|--------------|--------------------------|
| 401 | Ends the session, opens the sign-in page, and throws the error |
| 403, 404 and every other code | Throws the error |
| 429 | Throws the error, with the seconds of `Retry-After` |
| No answer, a broken one, or one that takes too long | Throws an `ApiError` without a code |
| The screen cancelled the request | Throws no `ApiError`: nobody waits for it any more |

Put the language (`useLanguage`) into the key of a query whose error the page shows: the message of the API is in the language of the request.

A failed read is tried again by the rule in [ADR-0043](decisions/ADR-0043-tanstack-query.md), a change never.

### Send a change

Everything that changes something, such as an order, goes through `useChange` from `@/shared/api/useChange`:

```ts
const { run, error, isPending, secondsLeft } = useChange({ name: 'create-order', send: createOrder })
```

- A second click does nothing until the answer is there, so a double click sends one request. A disabled button alone is too late for that.
- After a 429, `secondsLeft` counts the seconds of `Retry-After` down. Disable the button until it is 0. `ChangeError` shows the message and the seconds.
- `onFailure` is for a change that may have done something although it failed, such as a payment without an answer: read the data again there.
- Without an answer, nobody knows whether the API did the work. Say so when a second try could do it twice.
- Put the message before the button: after it, it is below the end of a small screen.
- Check a form with `isFormValid` before you send it. It moves the focus to the first wrong field. This is a convenience: the API checks again.

A status is what the API said last. Read it from the API, never work it out, and have a text for a number that the website does not know.

### Follow a status that can change

Spread `followChanges` (`src/shared/api/followChanges.ts`) into the options of the query, with a function that says whether its data can still change.
For orders, `liveOrders` does that. It reads again every `config.polling.statusMs`, only while something can change. TanStack Query asks nothing while the page is hidden, asks at once when the user comes back, and stops when the
user leaves the screen. An error that can pass does not stop it, a 4xx does. Never write a timer for this in a component.

Add a new screen that follows a status to the list `SCREENS` of `web/test/polling.test.ts`. It counts the timers that run, and fails for one that is left behind.

### Send and receive a file

- **Upload:** pass `onUploadProgress` to the generated operation, and it gets the part that is sent, from 0 to 1. The HTTP layer then uses `XMLHttpRequest`,
  because `fetch` does not tell the progress. Everything else is the same: the token, the language, the errors and the time limit.
- At 1 the file is sent, not accepted: the API scans it before it answers. Say that the check goes on.
- **Download:** the operation returns a `File` with the name of the header `Content-Disposition`, or without a name when the header has none. A plain link
  cannot send the token. `useDownload` of `src/features/files` saves the file, releases its address, and cancels the request when the user leaves.
- **The name of a file** is what somebody typed: the API keeps it as it is, also `../../photo.png` or `<img onerror=…>`. Show it and save it only through
  `safeFileName` of `src/features/files`, inside `<bdi>`. It keeps the last part of a path, writes `_` for the signs that a file system or HTML reads, and
  removes the signs that turn the letters around, so `photo.exe` cannot look like a picture.
- Too large, not allowed and infected all have the code 422: only the message of the API tells them apart.

## The UI kit and CSS

- The kit is **Vuetify 4** (R-072, [ADR-0042](decisions/ADR-0042-vuetify-4.md)). Use it for every component. Do not mix in a second kit.
- Read the documentation of version 4, <https://vuetifyjs.com/>. Examples for version 3 can be wrong.
- The direction follows the language: Arabic is right to left, English is left to right. This holds from the first component on, and every
  screen is tested in both languages.
- A first visit is in English. The choices of the user are remembered in the browser: the language and the colours, never the token.
- Arabic letters go lower than Latin ones. A title of the kit that hides its overflow (`VCardTitle`) cuts off their tails: give it the class
  `overflow-visible`. No unit test sees this, only a look at the screen.
- A table has the class `data-table`, and every cell has a `data-label` with the name of its column. On a phone each row is then a box, and every value has its name.
- The kit cuts a long name in a list (`VListItem`) off, and on an Arabic page it cuts the **start** of an English one. Give the text
  the class `text-wrap`. No unit test sees this either.
- A field in which the user writes in any language gets `:dir="textDirection(value)"` (`src/shared/ui/textDirection.ts`).
- Text needs a contrast of 4.5 to 1: white on a colour, and a colour on its own pale ground (`VChip`). The green and the orange of the kit are too
  light for it, so the theme has darker ones.
- Do not write custom CSS for what the kit already does. The look over the kit is one file, `web/src/shared/ui/look.css` (Karam, 2027-01-01, [ADR-0042](decisions/ADR-0042-vuetify-4.md)).
- Use logical CSS properties, so that right-to-left works: `margin-inline-start`, not `margin-left`; `text-align: start`, not `left`.

### The look

The idea is one: a parcel on its way to an address. Surfaces are quiet, one main colour speaks, and drawings show parcels, never photos of others.

- **Colours:** five palettes, each by day and by night, in `themes.ts`. A component uses the names of the theme (`primary`, `accent`, `hero`, `surface-light`) and never a colour
  of its own. Only the drawings have fixed colours, such as the brown of cardboard. To add a palette, add it to `PALETTES` and `COLORS`, and its name to
  `appearance.palettes` in both languages. `themes.test.ts` measures the contrast of every palette.
- **Boxes:** the class `panel`. An address has `airmail` too, and a total is a `receipt`.
- **Movement:** something arrives once, and then it stays still. Every duration is a part of `--arrival`, which is 0 for a user who wants no movement
  (`prefers-reduced-motion`). Nothing moves for ever.
- **Drawings** are SVG in a component, `aria-hidden`, with attributes and not with `style`, which the Content-Security-Policy blocks. The one of `DeliveryArt.vue` is also in the theme of Keycloak
  (`img/delivery.svg`), and the logo of `BrandMark.vue` in `src/app/icon.svg` and `img/logo.svg`: change all of them together.
- **Sizes:** look at a phone (375), a tablet (820), and a desktop (1280), in both languages, by day and by night.

## Packages and versions

- Do not guess the version or the API of a library. Check the current documentation, with the documentation MCP if it is installed. If you
  cannot check, say so and leave a TODO.
- Pin exact versions and commit the lock file.
- Add no package that Karam did not approve in the prompt. This is also true for development tools and for a small helper.

## TypeScript and code style

- TypeScript in strict mode.
- No `any`, unless a comment says why. No non-null assertion (`!`) without a comment.
- Follow the official Vue style guide in its current version, and `eslint-plugin-vue` with its recommended strict set, which is
  `flat/recommended-error`. Prettier does the layout, so the layout rules of the plugin are off.
- TypeScript stays at 6.0 until `typescript-eslint` accepts 7 (version 8.79.0 needs a version below 6.1).
- Prefer deleting code to adding code. No premature abstraction, no unused code, no commented-out code.

## Components, composables and state

- Composition API with `<script setup lang="ts">`. Typed props and typed emits: `defineProps` and `defineEmits` with types.
- One responsibility per component. Smart components (they fetch and hold state) are separate from presentational ones (props in, events
  out).
- Keep a component under about 200 lines. Split it when it grows.
- Logic that is used twice, or that is not about drawing, goes into a composable (`useXxx`) with a unit test.
- No logic in templates beyond simple conditions.
- Local state stays in the component. Pinia is only for state that screens share: the session and the language.
- Data of the server is not copied into a Pinia store without a reason. There is one source of truth: the cache of TanStack Query
  ([ADR-0043](decisions/ADR-0043-tanstack-query.md)). Its query functions call the HTTP layer and pass on the signal that cancels a request.
- Routes are lazy-loaded, one part of the bundle per screen.
- The page of a list and everything else that a refresh has to keep is in the address: `useAddressValue` (`src/shared/ui`) reads it, and keeps its value while the
  page is left. `usePageCount` leads from a page that is no longer there to the last one. `useTypingPause` waits for a pause in the typing before it searches.

## Security in the page

- Never use `v-html`, and never build HTML from the text of the server. An exception needs the written approval of Karam.
- Write nothing inline, neither scripts nor styles, so that a strict Content-Security-Policy works. nginx sends the policy
  ([ADR-0038](decisions/ADR-0038-website-in-an-nginx-container.md)), and Phase 7 tests it. It is the main defence of the token in
  memory (ADR-0034). The dev server sends no policy: what it blocks is seen only in the container.
- A new address that the page calls, frames or loads images from must be added to the policy in `web/nginx/nginx.conf.template`.

## Part of "done"

Accessibility:

- Every field has a label, and everything works with the keyboard, with a visible focus.
- Roles are correct and the contrast is enough. No information is only in a colour: a status also has its text.
- Use the accessible components of the kit instead of building them again.

Performance:

- Watch the size of the bundle. No huge dependency for a small job.
- Images have their size and are lazy-loaded. Lists are paged
  ([ADR-0006](decisions/ADR-0006-paging.md)).

## Tests

- Tests are written together with the code.
- Test the behaviour, not the implementation: Testing Library for Vue and Vue Test Utils, with queries by role and by text, never by CSS
  class or by internal state.

### End-to-end tests

`npm run test:e2e` (`web/scripts/e2e.js`) starts an OrderFlow of its own with Docker Compose, runs the tests of `web/e2e` in Chromium, and removes it again with its data. The
website comes from nginx, and the API, Keycloak, SQL Server and ClamAV are the real ones. The values come from `.env.example`. The passwords are new in every run.

Run them in the folder `web`, with Docker running. What stands after `--` goes to Playwright:

| Command | What it does |
|---------|--------------|
| `npm run test:e2e` | Every test, on a clean system. About four minutes, the first time longer |
| `npm run test:e2e -- orders` | Only the files with this name |
| `npm run test:e2e -- -g "signs out"` | Only the tests with this text in their name |
| `npx playwright show-trace --port 0 test-results/<folder>/trace.zip` | The trace of a failed test, step by step, in your browser |

- **One run at a time:** every start of the command removes the system of the last one, also when that one is still running.
- **Files:** a test is `*.e2e.ts`, so Vitest leaves it alone. `data.setup.ts` puts the data in first, through the API. Its products are in `data.ts`.
- **Users** are the three of the realm file. The limits of the API are the real ones and count for each user: one order per minute. `test-customer` places the normal order, `test-manager`
  runs into the limit, and `test-admin` uses up its order with the Arabic error. A test that places another order needs a minute of waiting.
- **Use `test` of `fixtures.ts`:** it has `signIn`, and it fails every test in which the Content-Security-Policy blocks something or an error is not caught.
- **The texts** in the tests are written out, in both languages. They are what the user reads, so a changed text has to change its test.
- **Never wait for a time,** such as `waitForTimeout`. Wait for what the user sees: `await expect(...)` tries again until it is true.
- **A new test has to fail once.** Break the feature on purpose, see the test fail at the right line, and put the feature back.
- **After a failure** `web/test-results` has a picture and a trace of each failed test, and `containers.log` with the output of the containers. Git ignores the folder.
  A trace holds the passwords of that one run, which are worth nothing afterwards.
- Playwright and its browser have one fixed version together. The command downloads the browser when it is missing. It needs about 330 MB in the folder of the user.

## How a prompt ends

- Every prompt finishes with the real output of the lint, the type check, the unit tests and the build. No summaries of output.
- **At the end of every B prompt, before the commit:** review the files that the milestone changed against every rule of this file, and list
  each violation in the report, with its file and line.
- A prompts do not commit. B prompts end with a commit. Small commits, and never a push. The branch is `phase-2-vue-frontend`.
- Reply to Karam in Arabic. Write every file in English.
- Never decide an open risk. If something is not in AGENTS.md, [risks.md](risks.md) or an ADR, stop and ask Karam.
