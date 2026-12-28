# ADR-0032: The choices made while building Phase 1

Date: 2026-12-28

Status: Accepted

Decided by: Karam

Risks: none (the open points Q-01 to Q-24 of Milestone 17)

## Context

While Phase 1 was built, small choices were made that no ADR and no plan covered. Milestone 17 listed them as Q-01 to Q-24, each with
its options and a proposal. This ADR holds the answers in one place. Where an answer changes the text of another ADR, that ADR says it too.

## Options considered

For each point: keep what the code does, or change it. The table names what was chosen, and what was not when it is not obvious.

## Decision

Karam accepted the proposal for every point.

### Changed in the code or the setup

| ID | Decision |
|----|----------|
| Q-03 | An endpoint without an attribute needs a token (fallback policy, ADR-0025). `/health` says that it is anonymous |
| Q-04 | `ErrorCode` has 405 and 415, with their texts in both languages (ADR-0021) |
| Q-06 | `restart: unless-stopped` for the four containers that keep running. The two that do one job stay ended |
| Q-08 | The indexes of rows 10 and 18 of [indexes.md](../indexes.md) are dropped until a query needs them. Rows 21 and 22 stay for Phase 3 |
| Q-21 | The .NET SDK is pinned to 10.0 in `global.json`: any 10.0 SDK works, a newer major version is not used |
| Q-22 | CI runs for a push only on `main` and on the branch of the phase (ADR-0031) |
| Q-23 | "Build and test" is a required check on GitHub (ADR-0019) |
| Q-24 | A merged branch is deleted on GitHub (ADR-0019) |

### Kept as built: behavior

| ID | Decision |
|----|----------|
| Q-05 | A refused order also uses the one permit of the minute (ADR-0002) |
| Q-07 | Categories and stock stay actions of `ProductsController` |
| Q-09 | An inactive product can be read by its id, by everybody (ADR-0026) |
| Q-10 | A payment for an order that is not Confirmed answers 409 |
| Q-11 | A product without a price in the currency of the order answers 409. The same product twice in one order answers 422 |
| Q-12 | A category is not renamed, a product does not move to another category, and its image is replaced but not removed, until somebody needs it |
| Q-13 | A disabled user is enabled again only in the Keycloak console |

### Kept as built: values

| ID | Decision |
|----|----------|
| Q-15 | Realm: a password of at least 8 characters that is not the user name or the email; protection against guessing; an access token of 5 minutes; a refresh token that works once; no reset of a forgotten password |
| Q-16 | Hangfire: 5 workers; 3 more attempts after 30 seconds, 2 minutes and 10 minutes; the history of jobs for 7 days; 40 seconds for a running job when the host stops |
| Q-17 | Jobs: 100 orders and 100 payments in a batch; a payment is abandoned after 5 minutes; an upload is stale after 60 minutes, checked every hour |
| Q-18 | Files: at most 5 MB; PNG, JPEG and PDF |
| Q-19 | The lengths of the texts, for example 200 for a name and 64 for a SKU |
| Q-20 | Compose runs the host in `Development`, without TLS between the containers, until Phase 5 |

### Left to a later phase

| ID | Decision |
|----|----------|
| Q-01 | No CORS code before Phase 8. It is decided there, with R-033 (ADR-0023 is corrected) |
| Q-02 | Domain events are raised and not dispatched. Phase 3 decides it, with the outbox (R-012) |
| Q-14 | Orders and Catalog keep the direct calls to each other until R-016 is decided, before Phase 4 |

## Consequences

- **The fallback policy asks only for a signed-in user, not for a role.** It is a safety net: every action still names its policy,
  and `ControllerTests` fails for one that does not. An unknown address stays a 404 and a wrong method is a 405, for a
  caller without a token too, because they reach no endpoint of ours. The actions read the format of the body after the token, so a
  wrong format is a 415 only for a caller who may use the action.
- **Restart:** a container that somebody stopped by hand stays stopped. After a restart of the machine Docker starts all four at
  once, without the order of `depends_on`. Checked: a host that starts while SQL Server is stopped keeps running, `/health` answers 503,
  and it was healthy again 11 seconds after SQL Server was started.
- **Dropped indexes:** the migration `DropUnusedIndexes` removes them from an existing database. "Sales per product" and "reserved
  quantity per product" need an index again when a query for them is written.
- **SDK:** `global.json` has the version 10.0.100 with `rollForward: latestFeature`, so the newest installed 10.0 SDK builds. A machine
  with only an SDK 11 cannot build the solution. The images take the file too, so an SDK image must also be a 10.0.
- **Values:** all of them are in Options, in the realm file or in constants, so a later change is small. A longer text needs a migration.

## Revisit when

A point is needed by its phase, or a value turns out to be wrong in use.
