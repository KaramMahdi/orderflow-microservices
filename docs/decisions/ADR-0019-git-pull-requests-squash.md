# ADR-0019: Git: main starts with the architecture, each phase reaches main through a squashed Pull Request

Date: 2026-11-24

Status: Accepted

Decided by: Karam

Risks: R-053

## Context

The project is delivered phase by phase. The branch and merge strategy decides what `main` shows
and how a phase can be reviewed and found again later.

## Options considered

- A. Phase branches chained, `main` receives the last phase at the end.
- B. Merge each finished phase into `main`.
- Merge style: squash, merge commit, or rebase.

## Decision

Option chosen: **B with squash, through Pull Requests.**

- `main` starts with the architecture and AGENTS.md only (Phase 0, no code).
- Each phase has its own branch (`phase-N-<name>`), created from `main` after the previous phase
  is merged, and its own root README.
- Each phase reaches `main` through one Pull Request, squashed into one commit.
- A phase is finished in this order: the README is written and tested from a clean clone, the Pull
  Request is merged, then the tag is created (`v1-monolith`, `v2-frontend`, `v3-redis`,
  `v4-rabbitmq`, `v5-services`, `v6-production`, `v7-security`, `v8-performance`).

## Consequences

- `main`'s README always describes the latest merged phase. Earlier READMEs stay in the tags.
- The history of `main` has one commit per phase. The detailed history lives in the Pull Requests.
- **Milestones inside a phase (decided by Karam, 2026-11-27):** each milestone has its own branch
  (`phase-1-modular-monolith-Milestone5`) from the branch of the phase, and reaches it through a squashed Pull Request.
  Only the finished phase goes to `main`.
- **Phase 2 has no milestone branches (decided by Karam, 2026-12-30):** its milestones are commits on `phase-2-vue-frontend`, and one Pull Request
  goes to `main` when all milestones and tests are done.
- **GitHub (decided by Karam, 2026-12-28):** the check "Build and test" must be green before a merge into `main` or into the branch of
  a phase, and a merged branch is deleted. Its commits stay readable in its Pull Request. The ruleset is
  called "Require CI". It has no exception, so a direct push of a commit without a green check is refused too. A new phase adds its
  branch to it.
- Pull Request checklist: the golden rules hold, the tests are green, the README was tested from a
  clean clone, the ADRs of the phase are updated (see AGENTS.md).

## Revisit when

The team grows and needs a different flow (for example several Pull Requests per phase).
