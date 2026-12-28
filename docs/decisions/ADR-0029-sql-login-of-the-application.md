# ADR-0029: The application has its own SQL login

Date: 2026-11-25

Status: Accepted

Decided by: Karam

Risks: none (a gap found while building; written down in Milestone 17)

## Context

The first version of the Compose file connected the host to SQL Server as `sa`, the administrator of the whole server.

## Options considered

- A. An own login from Phase 1.
- B. `sa` until Phase 6.

## Decision

Option chosen: **A.** The host and the migrator use the login `www` (`SQL_APP_LOGIN`). Its password comes from `.env`.

## Consequences

- The one-shot container `sqlserver-init` creates the login as `sa` before the migrator and Keycloak start. It can run again
  without harm, and it brings the password in line with `.env`.
- The login is in the server role `dbcreator`, so the migrator can create the database, which the login then owns. It is not an
  administrator of the server.
- `dbcreator` may also drop other databases of the same server, the one of Keycloak included (ADR-0025).
- Keycloak has a login of its own.

## Revisit when

Phase 5 gives every service its own database, or Phase 6 separates the rights of the migrator from those of the host.
