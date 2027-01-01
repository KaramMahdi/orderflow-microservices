# ADR-0031: Test tools, and a minimal CI from Phase 1

Date: 2026-11-27

Status: Accepted

Decided by: Karam

Risks: none (an exception to the plan; written down in Milestone 17)

## Context

The plan asks for unit, integration and architecture tests in every phase and names no tools for all of them. It places GitHub
Actions in Phase 6. The milestones of Phase 1 are merged through pull requests, which are safer with a check.

## Options considered

- CI: a small workflow now, or none before Phase 6.
- The architecture tests: NetArchTest or ArchUnitNET.
- The one-million-row Guid test (ADR-0010): with every run of the tests, or on demand.

## Decision

- **xUnit v3 (2026-11-25)** for every test project, and **ArchUnitNET (2026-11-25)** for the architecture tests.
- **A minimal CI now (2026-11-27):** restore, Release build and all tests, on every pull request and on every push to `main` and
  to the branch of the phase. Before 2026-12-28 a push to a milestone branch counted too, so its commits were checked twice. This is an exception to the plan. Phase 6 adds the rest: migrations, images, a registry and secrets.
- **A job for the website (2026-12-30):** "Website" runs the lint, the type check, the unit tests, the check of the generated client, the build and
  its size, next to "Build and test" and at the same time.
- **Playwright (2027-01-01)** for the end-to-end tests of the website, in Chromium, against the whole system behind nginx. They run on demand, `npm run test:e2e`. Nobody
  has decided yet whether the CI runs them.
- **The one-million-row Guid test runs only on demand (2026-12-27),** neither with `dotnet test` nor in CI. It takes more than two
  minutes and loads the disk. Its command is in [docs/commands.md](../commands.md).

## Consequences

- The integration tests start real containers (SQL Server, Keycloak, ClamAV) through Testcontainers, so `dotnet test` needs
  Docker, on a developer machine and in CI.
- The workflow has a read-only token and no secret, so R-025 is not touched.
- A milestone branch is checked only when its pull request is open. A new phase adds its branch to `.github/workflows/ci.yml`.
- A change that hurts the Guid keys is noticed only when somebody runs that test.

## Revisit when

Phase 6 extends the pipeline.
