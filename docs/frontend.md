# Frontend rules

The rules for the website of Phase 2, in full. [AGENTS.md](../AGENTS.md) holds the short form, "Frontend rules". Written by Karam
(2026-12-29). They apply to everything in `web/`, next to the golden rules and the session rules of AGENTS.md.

Nothing is built yet: the folder `web/` comes with Milestone 3. Its commands are added to [commands.md](commands.md) then.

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
- Code never compares or searches the text of a message. What the website does after an error depends on the `ErrorCode` only.

## Values and configuration

- No hard-coded values. API paths, timeouts, page sizes and limits live in one config module.
- The paths of the single operations are part of the generated client. Nobody writes them a second time.
- The public addresses of the API and of Keycloak come from `.env`
  ([ADR-0038](decisions/ADR-0038-website-in-an-nginx-container.md)).
- Never put a secret in the frontend. Everything in the bundle is public.

## The API client and the token

- The client is generated from the OpenAPI document (R-034, [ADR-0036](decisions/ADR-0036-generated-typescript-client.md)). Never edit
  generated code: change the API and generate again.
- Never call `fetch` for the API outside the one HTTP layer. That layer adds the token and the language, and handles the errors.
- Never log the token, and never store it anywhere except where R-032 says: in memory only
  ([ADR-0034](decisions/ADR-0034-browser-token-in-memory.md)). Not in `localStorage`, `sessionStorage`, IndexedDB or a cookie, and not
  in a URL that we build.
- Cancel the requests of a screen when the user leaves it.
- Never fire requests in a loop, or in a watcher without a guard. A guard is, for example, a debounce, a check that the value really
  changed, or a request that is cancelled by the next one.

## The UI kit and CSS

- The kit is **Vuetify 3** (R-072, [ADR-0041](decisions/ADR-0041-vuetify-and-right-to-left.md)). Use it for every component. Do not mix in a second kit.
- Read the documentation of version 3, <https://v3.vuetifyjs.com/>. The main site describes version 4.
- The direction follows the language: Arabic is right to left, English is left to right. This holds from the first component on, and every
  screen is tested in both languages.
- Do not write custom CSS for what the kit already does.
- Use logical CSS properties, so that right-to-left works: `margin-inline-start`, not `margin-left`; `text-align: start`, not `left`.

## Packages and versions

- Do not guess the version or the API of a library. Check the current documentation, with the documentation MCP if it is installed. If you
  cannot check, say so and leave a TODO.
- Pin exact versions and commit the lock file.
- Add no package that Karam did not approve in the prompt. This is also true for development tools and for a small helper.

## TypeScript and code style

- TypeScript in strict mode.
- No `any`, unless a comment says why. No non-null assertion (`!`) without a comment.
- Follow the official Vue style guide in its current version, and `eslint-plugin-vue` with its recommended strict set. The exact name of the
  set is checked in the documentation when ESLint is set up (Milestone 3).
- Prefer deleting code to adding code. No premature abstraction, no unused code, no commented-out code.

## Components, composables and state

- Composition API with `<script setup lang="ts">`. Typed props and typed emits: `defineProps` and `defineEmits` with types.
- One responsibility per component. Smart components (they fetch and hold state) are separate from presentational ones (props in, events
  out).
- Keep a component under about 200 lines. Split it when it grows.
- Logic that is used twice, or that is not about drawing, goes into a composable (`useXxx`) with a unit test.
- No logic in templates beyond simple conditions.
- Local state stays in the component. Pinia is only for state that screens share: the session and the language.
- Data of the server is not copied into a Pinia store without a reason. There is one source of truth.
- Routes are lazy-loaded, one part of the bundle per screen.

## Security in the page

- Never use `v-html`, and never build HTML from the text of the server. An exception needs the written approval of Karam.
- Write nothing inline, neither scripts nor styles, so that a strict Content-Security-Policy works. nginx sends the policy
  ([ADR-0038](decisions/ADR-0038-website-in-an-nginx-container.md)), and Phase 7 tests it. It is the main defence of the token in
  memory (ADR-0034).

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
- Test the behaviour, not the implementation: Vue Test Utils, with queries in the style of Testing Library (by role and by text), never by
  CSS class or by internal state. A package of Testing Library itself needs approval, like every package.

## How a prompt ends

- Every prompt finishes with the real output of the lint, the type check, the unit tests and the build. No summaries of output.
- **At the end of every B prompt, before the commit:** review the files that the milestone changed against every rule of this file, and list
  each violation in the report, with its file and line.
- A prompts do not commit. B prompts end with a commit. Small commits, and never a push. The branch is `phase-2-vue-frontend`.
- Reply to Karam in Arabic. Write every file in English.
- Never decide an open risk. If something is not in AGENTS.md, [risks.md](risks.md) or an ADR, stop and ask Karam.
