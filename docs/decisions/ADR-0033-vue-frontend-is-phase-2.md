# ADR-0033: The Vue.js frontend is Phase 2

Date: 2026-12-28

Status: Accepted

Decided by: Karam

Risks: none (a planning decision; supersedes ADR-0023)

## Context

[ADR-0023](ADR-0023-phase-order.md) put the frontend last, after the security and the performance tests. Karam has changed
`orderflow-phases-plan.pdf`: the frontend comes right after the monolith. The change was found while the README of Phase 1 was proven,
and the documents still had the old order.

## Options considered

- A. Keep ADR-0023: the frontend is Phase 8.
- B. Follow the new plan: the frontend is Phase 2, and every later phase says what it changes in the frontend.

## Decision

Option chosen: **B.** Every other phase moves back by one:

| Phase | Name | Branch | Tag | Number before |
|-------|------|--------|-----|---------------|
| 1 | Modular monolith | `phase-1-modular-monolith` | `v1-monolith` | 1 |
| 2 | Vue.js frontend | `phase-2-vue-frontend` | `v2-frontend` | 8 |
| 3 | Redis | `phase-3-redis` | `v3-redis` | 2 |
| 4 | RabbitMQ | `phase-4-rabbitmq` | `v4-rabbitmq` | 3 |
| 5 | Services | `phase-5-services` | `v5-services` | 4 |
| 6 | Production and Seq | `phase-6-production-and-seq` | `v6-production` | 5 |
| 7 | Security tests | `phase-7-security-tests` | `v7-security` | 6 |
| 8 | Performance tests | `phase-8-performance-tests` | `v8-performance` | 7 |

- **The scope of Phase 2 is closed:** five screens (sign-in, products, create an order, my orders, upload a file). A new screen is a
  new decision. [ADR-0040](ADR-0040-scope-of-the-website.md) added a sixth one, "My details" (Karam, 2026-12-29).
- **From Phase 3 on, a phase lists the frontend changes that it needs and builds them itself,** so the website does not lag behind.
- Both test phases run on the Compose stack and include the frontend.

## Consequences

- The phase numbers in all documents, in the earlier ADRs and in the comments of the code were moved on the same day. Only ADR-0023
  keeps the old ones. The long reference, `docker-learning-project-plan.pdf`, has older numbers too: where it differs, the plan wins.
- **R-032 to R-037 must be decided before Phase 2 starts.** They were the last ones, and are now the next ones.
- The CORS question (Q-01 of [ADR-0032](ADR-0032-choices-made-while-building-phase-1.md)) is decided in Phase 2, with R-033.
- The frontend is built on a backend that has not been attacked or measured yet. Phases 7 and 8 do both, with the frontend.
- The cart needs its owner only for Redis, so before Phase 3.
- The plan still describes the login of ASP.NET Identity. Keycloak replaced it (ADR-0025), so R-032 and the sign-in screen must
  be read with Keycloak in mind.

## Revisit when

A backend phase turns out to be needed before the frontend.
