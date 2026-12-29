# Before Phase 2, the Vue.js frontend

What the website will find in the API of Phase 1, what is missing, and what Karam decided about it. Written at the end of Phase 1
(2026-12-28). Every fact was checked against the running system. The decisions of 2026-12-29 are in ADR-0034 to ADR-0040; this file only
points to them.

The scope of the phase is in [ADR-0040](decisions/ADR-0040-scope-of-the-website.md): the five screens of `orderflow-phases-plan.pdf` (sign-in, products,
create an order, my orders, upload a file) and a sixth one, "My details".

## Risks

All six are decided.

| ID | Question | What Phase 1 already fixes | Decision |
|----|----------|----------------------------|----------|
| R-032 | Where does the browser keep the token, and what happens on a page refresh? | Keycloak issues it, with Authorization Code and PKCE (ADR-0025). The access token lives 5 minutes. A refresh token works once, so two tabs that share one get in each other's way. The option "a cookie issued by the API" of the plan would need a new part in our host | [ADR-0034](decisions/ADR-0034-browser-token-in-memory.md) |
| R-033 | One origin or several? | The host has no CORS code: a preflight request answers 405. Keycloak is another origin in both cases. It allows the origin of `WEB_CLIENT_REDIRECT_URI`, today `http://localhost:5173`, and refuses others | [ADR-0035](decisions/ADR-0035-website-and-api-on-different-origins.md) |
| R-034 | How do the client and the API stay in sync? | The OpenAPI document is complete enough to read, not yet to generate from: see below | [ADR-0036](decisions/ADR-0036-generated-typescript-client.md) |
| R-035 | Permissions in the UI are not security | The API enforces every role, and `AuthorizationMatrixTests` proves it for every endpoint. The roles are in the claim `roles` of the token | [ADR-0037](decisions/ADR-0037-permissions-in-the-website.md) |
| R-036 | How is the website served? | Port 8080 belongs to the host. A new container needs its own port and memory limit, and `DockerFilesTests` allows only the API on every address | [ADR-0038](decisions/ADR-0038-website-in-an-nginx-container.md) |
| R-037 | Single-page app or server-side rendering? | Nothing in the API depends on it | [ADR-0039](decisions/ADR-0039-plain-single-page-app.md) |

## What the backend must prepare

This is how it was found on 2026-12-28. "Built" says what Milestone 2, part A, changed.

### The OpenAPI document

- It is served at `/openapi/v1.json`, in every environment. Every endpoint has a summary, its success status and seven errors with `ErrorDto`.
  Every enum has its numbers and its names (`x-enum-varnames`).
- **Missing: `operationId`.** None of the 41 operations has one, so a generator invents the names of its methods.
- **Wrong: the download.** `GET /api/files/{id}/content` is described as a JSON object `FileStreamResult`, with `Stream` and three more
  types of .NET. It must be a binary body.
- **Missing: the errors 405, 409, 415 and 503,** and the headers `X-Correlation-ID`, `Accept-Language` and `Retry-After`.
- Nothing notices a change of the document. The plan proposes a check in CI (R-034).
- **Built:** the 41 operations have an `operationId` (`OperationIds`), the download is a binary body, every operation has 503, a change has 409, and an operation
  with a body has 415. 405 is left out on purpose: it is the answer to a method that has no operation. The document no longer names the address of the host
  (`servers`), which made it different on every machine. Still missing: the three headers, and the check in CI (Milestone 4).

### CORS from Options

There is none yet (Q-01 of [ADR-0032](decisions/ADR-0032-choices-made-while-building-phase-1.md)). The website gets its own origin
([ADR-0035](decisions/ADR-0035-website-and-api-on-different-origins.md)), so the list of origins, methods and headers comes from Options, and the preflight must be answered before the
authorization and the rate limits.

**Built:** the section `Cors` of the settings has the origins, the methods and the headers. The origins have no default: `appsettings.Development.json`
and `WEB_ORIGIN` of `.env` name them. A wildcard, a path or a slash at the end stops the start. The answer to a preflight has no
`Access-Control-Max-Age`, so a browser keeps it for its own default time (5 seconds by the standard).

### The header `X-Correlation-ID`

It is in every response, also in an error. A page of the same origin can read it. A page of another origin cannot, until
`Access-Control-Expose-Headers` names it. The same is true for `Retry-After`, for `Content-Disposition` (the name of a download) and for
`Location`.

**Built:** all four are exposed, also in an error.

### Downloading a file

- It works with the Bearer token, and without one for the files of a product. The answer is an attachment with its original name, Arabic
  names included, and with `nosniff`.
- A link or an `<img>` cannot send a token. That is no problem for the images of products. The file of an order must be fetched by
  script and saved from memory.
- **Built:** a test for the type and the name of a download with a Bearer token. The endpoint itself did not change.
- Not checked: an `<img>` that shows such an attachment in a real page.

### 429 and `Retry-After`

- Every 429 has the header, and three endpoint groups can answer it: creating an order, uploading, and paying.
- **The value is always the whole window, 60 seconds,** also when only a few seconds are left. The limiter of ASP.NET Core reports it
  that way. A countdown built on it makes the user wait up to a minute too long.
- Decided: the host computes what is really left ([ADR-0040](decisions/ADR-0040-scope-of-the-website.md)). **Built:** `UserWindowLimiter`.

## Points where the plan and the API did not fit

The plan was written before Keycloak and before the API was built. Karam decided these points on 2026-12-29
([ADR-0040](decisions/ADR-0040-scope-of-the-website.md), the last one in [ADR-0035](decisions/ADR-0035-website-and-api-on-different-origins.md)):

| # | Point | Why it matters | Options | Decision |
|---|-------|----------------|---------|----------|
| 1 | **Registering as a customer has no screen** | An order needs a customer record first (`POST /api/customers`: name, email, address). Without it, creating an order answers 404 | A part of the order screen; a sixth screen; a record made by the API itself | A sixth screen, "My details", which also changes the name, the address and the email |
| 2 | **Paying has no screen** | An order that nobody pays is cancelled after 15 minutes. From the five screens, every order ends that way | A button in "my orders"; a sixth screen; leave paying to Swagger in this phase | A button in "my orders" |
| 3 | **Only the staff may upload** (ADR-0011) | The upload screen is of no use to a customer, and a file always belongs to a product or an order | A screen for the staff, for product images; let customers upload to their own orders (a new rule) | A screen for the staff, for product images |
| 4 | **The sign-in screen is the page of Keycloak** | The plan describes a login form of our own. The password must stay on the page of Keycloak (ADR-0025) | A screen with one button that leads there; the look and the Arabic texts of the Keycloak page too | One button that leads there; the page keeps its default look |
| 5 | **One code for many errors** | "Out of stock", "no price in this currency" and "already paid" are all 409. The plan wants the message from the code alone | Show the message of the API, which is already translated; add a key to `ErrorDto` (an option of ADR-0021) | Show the message of the API |
| 6 | **The product list needs a category**, and the search needs a text | There is no list of all products. An empty search answers 422 | The screen starts with a category; allow the list without one | The screen starts with a category |
| 7 | **Times have no time zone** (ADR-0004) | `placedAt` is the local time of the server, without an offset. A browser reads it as its own local time | Show it as it is; send the offset | Show it as it is |
| 8 | **Signing out** | Keycloak sends the browser back only to the callback address. Any other address answers 400 | Use the callback address; add one to the realm file | Use the callback address |
| 9 | **The realm file is read once** | A new redirect address reaches no existing volume | Change it in the console; start from empty volumes | No new address: the container and Vite both use port 5173 |

nginx does not stand in front of the host ([ADR-0038](decisions/ADR-0038-website-in-an-nginx-container.md)). If a later phase puts a proxy there: nginx accepts bodies of
1 MB unless told otherwise, and uploads may have 5 MB; and the host builds the address of a new record (`Location`) from the header `Host`.
