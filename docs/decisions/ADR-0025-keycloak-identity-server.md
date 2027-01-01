# ADR-0025: Keycloak is the identity server

Date: 2026-12-25

Status: Accepted

Decided by: Karam

Risks: R-021

## Context

Milestone 7 issues JWTs, so a signing key is needed now, not in Phase 5 where R-021 was listed. The plan builds
Identity ourselves in Phase 1 (ASP.NET Core Identity, our own JWT, `POST /api/auth/login`) and names Keycloak only
as an optional replacement of the Identity service in Phase 5.

## Options considered

- A. A symmetric signing key from the environment. The simplest, enough for one host. Every service that validates
  a token could also create one.
- B. Asymmetric keys with our own key endpoint. Services only validate. We write and rotate the keys ourselves.
- C. Keycloak, a separate identity server. It owns the keys, their rotation, the passwords and the login pages. It
  is one more container, and the heaviest option for memory.

Four more questions followed from C:

- Login: the Authorization Code flow with PKCE, or `POST /api/auth/login` that passes the password to Keycloak.
- Storage: a database in the existing SQL Server container, or a separate PostgreSQL container.
- Registration: the Keycloak page, or our own endpoint that calls the Keycloak Admin API.
- Managing users and roles: only the Keycloak console, or also an admin endpoint of our API.

## Decision

Option chosen: **C, Keycloak, from Milestone 7 (Phase 1).**

- **Login: Authorization Code with PKCE.** Users type the password on the Keycloak page only. There is no
  `POST /api/auth/login`, and the password grant stays off for every client. The Keycloak documentation repeats
  RFC 9700: that flow must not be used.
- **The pages of Keycloak look like the website and speak its language (decided by Karam, 2026-12-30).** The question was a login form of our
  own. It needs the password grant, which is closed above, and it could not keep the user signed in after a refresh (ADR-0034). So the page stays the
  one of Keycloak, with a theme in `docker/keycloak/themes/orderflow`: the bar, the colours and the font of the website, in Arabic and in English.
  The website sends its language along.
- **Storage: the existing SQL Server container**, with a separate database and a separate login. Keycloak supports
  SQL Server 2022 and ships its driver.
- **Registration: the Keycloak page.** After the first login the user completes the customer profile through our
  API.
- **Managing users and roles: the Keycloak console and an admin endpoint of our API**, for the Admin role only.
  The endpoint lists users, assigns and removes roles, and disables users. It does not create users: that stays on the
  registration page and in the console, so our API never handles a password.
- **The adapter that calls the Keycloak Admin API lives in its own project, `Identity.Infrastructure`**, as
  Payments.Infrastructure does (ADR-0020). It references `.Application` and `.Domain`.
- **Order of work:** the service and the adapter are built and tested against a real Keycloak in Milestone 7, the
  controller in Milestone 8 with the other controllers.

## Consequences

- ASP.NET Core Identity is not used. Our database has no users, roles, password or refresh token tables, and no
  signing key is kept in `.env`. The host only validates tokens, with the public keys that Keycloak publishes.
- This replaces parts of the plan: ASP.NET Identity, the login endpoint and the Identity stores of Milestone 7.
- The roles stay Admin, Manager and Customer, and the policies stay in our code. Keycloak supplies the roles.
- ADR-0013 holds: the source comes from the `client_id` claim. Keycloak now puts it in the token and rejects an
  unknown client. A test must prove that the claim is present in the access token of each client.
- Swagger's Authorize button signs in through Keycloak instead of taking a pasted token (ADR-0015 otherwise holds).
- The user id is the Keycloak subject, a Guid. `Customer` keeps it as `UserId`, as it does today.
- A signed-in user may have no customer yet. Endpoints that need one must answer that case clearly.
- The admin endpoint calls the Keycloak Admin API with a service account of its own client, apart from the clients
  of the apps. Its secret comes from `.env`.
- That service account is the most sensitive credential of the host. The Keycloak role `manage-users` covers every
  user of the realm and the mapping of roles, so whoever steals the secret could make an account an Admin. The
  account gets the smallest permission that works, it is never used for anything else, and Phase 7 tests it.
  Checked when built (Keycloak 26.8.4): `manage-users` is enough, and with it the account cannot change the realm
  or give anyone the role `realm-admin`. Fine-grained permissions are not used: the account must be able to assign
  Admin anyway.
- Keycloak 26.8.2 and later accept a token at the Admin API only when its client has the client scope
  `kc-admin-api`. The realm file gives it to the service account and to no app.
- The access token names the user by id only, with the roles and the client. The name and the email come only when
  an app asks for the scopes `profile` and `email`.
- A user can be disabled while a token is still valid. The access token lives five minutes for that reason.
- Every user who registers gets the role Customer through the default role of the realm, so it cannot be removed
  from one user. The admin endpoint assigns and removes Admin and Manager.
- Administrators cannot disable themselves or remove their own role Admin through our API (Karam, 2026-12-25), so
  nobody locks themselves out by mistake. The Keycloak console does not have this limit.
- Every change made through the endpoint is logged with the admin's user id, because Keycloak itself sees only the
  service account.
- **Login events (decided by Karam, 2026-12-25):** the password is typed on the Keycloak page, so only Keycloak sees a
  login. Its log has every refused login, and one setting in Compose adds the successful ones; a line holds the user and
  the IP address. Our host writes every refused token, every denied permission and every change of a role or a user to
  the log category `Audit`.
- **An endpoint without an attribute needs a token (decided by Karam, 2026-12-28):** the fallback policy asks for a signed-in
  user. A public endpoint must say so with `AllowAnonymous`.
- Users stay in Keycloak only. The endpoint keeps no copy of them in our database.
- Keycloak manages its own tables. The rules on repositories, audit columns, soft delete and Guid keys (golden
  rules 3, 13, 15 and 19, ADR-0005) do not apply to its database, as with the Hangfire tables.
- The realm, the clients, the roles and the test users come from a realm file in the repository, without secrets.
  Keycloak imports it at startup and skips a realm that already exists, so a later change of the file does not
  reach an existing volume.
- The test users are `test-admin`, `test-manager` and `test-customer`, one for each role. Their passwords come from
  `.env`. They exist wherever the realm file is imported, so a production realm must not have them.
- The theme only adds styles and four texts to `keycloak.v2`, the theme of Keycloak, and copies none of its pages. An update of Keycloak can
  rename the classes that the styles use: look at the pages after an update. The two colours are written in the theme and in
  `web/src/shared/ui/defaultColors.ts`, and a test compares them.
- The theme is for signing in and registering. The console and the account page keep the look of Keycloak.
- Passwords are hashed by Keycloak (Argon2id). The secret of a client is not: Keycloak keeps it as plain text in its
  database, so the database and its backups are as sensitive as `.env`.
- The login page gives the same answer to a wrong password, an unknown user and a disabled user with a wrong
  password. The registration page does say that a user name exists. That comes with registration on the Keycloak page.
- Memory: the Keycloak documentation asks for a container limit of at least 750 MB, and recommends 2 GB for small
  production deployments. The limit comes from `.env` and is checked with `docker stats`.
- `docker compose up` needs Keycloak healthy before a user can sign in. If it is down, nobody can sign in, and the
  host can validate tokens only while it still has the public keys.
- The image version is pinned in `.env.example`, after checking the current release.

## Open points

Recorded in [risks.md](../risks.md), "Open points inside decided risks".

## Revisit when

Keycloak costs too much memory next to the other containers, or Phase 5 gives a reason for our own Identity service.
