# Before Phase 2, the Vue.js frontend

What the website will find in the API of Phase 1, what is missing, and what Karam must decide first. Written at the end of Phase 1
(2026-12-28). Every fact was checked against the running system. Nothing here is a decision: a decision goes into an ADR.

The scope of the phase is in `orderflow-phases-plan.pdf`: five screens (sign-in, products, create an order, my orders, upload a file).

## Risks to decide

Their options are in [risks.md](risks.md), "Before Phase 2". The phase does not start before each one has an ADR.

| ID | Question | What Phase 1 already fixes |
|----|----------|----------------------------|
| R-032 | Where does the browser keep the token, and what happens on a page refresh? | Keycloak issues it, with Authorization Code and PKCE (ADR-0025). The access token lives 5 minutes. A refresh token works once, so two tabs that share one get in each other's way. The option "a cookie issued by the API" of the plan would need a new part in our host |
| R-033 | One origin or several? | The host has no CORS code: a preflight request answers 405. Keycloak is another origin in both cases. It allows the origin of `WEB_CLIENT_REDIRECT_URI`, today `http://localhost:5173`, and refuses others |
| R-034 | How do the client and the API stay in sync? | The OpenAPI document is complete enough to read, not yet to generate from: see below |
| R-035 | Permissions in the UI are not security | The API enforces every role, and `AuthorizationMatrixTests` proves it for every endpoint. The roles are in the claim `roles` of the token |
| R-036 | How is the website served? | Port 8080 belongs to the host. A new container needs its own port and memory limit, and `DockerFilesTests` allows only the API on every address |
| R-037 | Single-page app or server-side rendering? | Nothing in the API depends on it |

## What the backend must prepare

### The OpenAPI document

- It is served at `/openapi/v1.json`, in every environment. Every endpoint has a summary, its success status and seven errors with `ErrorDto`.
  Every enum has its numbers and its names (`x-enum-varnames`).
- **Missing: `operationId`.** None of the 41 operations has one, so a generator invents the names of its methods.
- **Wrong: the download.** `GET /api/files/{id}/content` is described as a JSON object `FileStreamResult`, with `Stream` and three more
  types of .NET. It must be a binary body.
- **Missing: the errors 405, 409, 415 and 503,** and the headers `X-Correlation-ID`, `Accept-Language` and `Retry-After`.
- Nothing notices a change of the document. The plan proposes a check in CI (R-034).

### CORS from Options

There is none, on purpose (Q-01 of [ADR-0032](decisions/ADR-0032-choices-made-while-building-phase-1.md)). With one origin, the website
needs none. With several, the list of origins, methods and headers comes from Options, and the preflight must be answered before the
authorization and the rate limits.

### The header `X-Correlation-ID`

It is in every response, also in an error. A page of the same origin can read it. A page of another origin cannot, until
`Access-Control-Expose-Headers` names it. The same is true for `Retry-After`, for `Content-Disposition` (the name of a download) and for
`Location`.

### Downloading a file

- It works with the Bearer token, and without one for the files of a product. The answer is an attachment with its original name, Arabic
  names included, and with `nosniff`.
- A link or an `<img>` cannot send a token. That is no problem for the images of products. The file of an order must be fetched by
  script and saved from memory.
- Not checked: an `<img>` that shows such an attachment in a real page.

### 429 and `Retry-After`

- Every 429 has the header, and three endpoint groups can answer it: creating an order, uploading, and paying.
- **The value is always the whole window, 60 seconds,** also when only a few seconds are left. The limiter of ASP.NET Core reports it
  that way. A countdown built on it makes the user wait up to a minute too long.
- To decide: accept it as an upper bound, or let the host compute what is really left.

## Open points that need an answer

The plan was written before Keycloak and before the API was built. These points do not fit together yet:

| # | Point | Why it matters | Options |
|---|-------|----------------|---------|
| 1 | **Registering as a customer has no screen** | An order needs a customer record first (`POST /api/customers`: name, email, address). Without it, creating an order answers 404 | A part of the order screen; a sixth screen; a record made by the API itself |
| 2 | **Paying has no screen** | An order that nobody pays is cancelled after 15 minutes. From the five screens, every order ends that way | A button in "my orders"; a sixth screen; leave paying to Swagger in this phase |
| 3 | **Only the staff may upload** (ADR-0011) | The upload screen is of no use to a customer, and a file always belongs to a product or an order | A screen for the staff, for product images; let customers upload to their own orders (a new rule) |
| 4 | **The sign-in screen is the page of Keycloak** | The plan describes a login form of our own. The password must stay on the page of Keycloak (ADR-0025) | A screen with one button that leads there; the look and the Arabic texts of the Keycloak page too |
| 5 | **One code for many errors** | "Out of stock", "no price in this currency" and "already paid" are all 409. The plan wants the message from the code alone | Show the message of the API, which is already translated; add a key to `ErrorDto` (an option of ADR-0021) |
| 6 | **The product list needs a category**, and the search needs a text | There is no list of all products. An empty search answers 422 | The screen starts with a category; allow the list without one |
| 7 | **Times have no time zone** (ADR-0004) | `placedAt` is the local time of the server, without an offset. A browser reads it as its own local time | Show it as it is; send the offset |
| 8 | **Signing out** | Keycloak sends the browser back only to the callback address. Any other address answers 400 | Use the callback address; add one to the realm file |
| 9 | **The realm file is read once** | A new redirect address reaches no existing volume | Change it in the console; start from empty volumes |

Smaller things to remember when nginx stands in front of the host: it accepts bodies of 1 MB unless told otherwise, and uploads may have 5 MB;
and the host builds the address of a new record (`Location`) from the header `Host` that nginx passes on.
