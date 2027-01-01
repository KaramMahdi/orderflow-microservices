# ADR-0037: Permissions in the website only hide

Date: 2026-12-29

Status: Accepted

Decided by: Karam

Risks: R-035

## Context

The website shows different things to a customer and to the staff. Whoever has a browser can change what the website does, so nothing
that it hides is protected.

## Options considered

- A. The API enforces everything, and the website hides what the role cannot use.
- B. The website hides nothing, and the API answers 403.

## Decision

Option chosen: **A.** The website reads the claim `roles` of the access token and hides menus, screens and buttons.

## Consequences

- No rule exists only in the website. A new rule is built and tested in the API first.
- The website must still handle a 403: a role can change while a token is valid.
- The rules for hiding repeat the policies of the API, in one place of the website.
- Every user has the role Customer, also the staff (ADR-0025), so "is a customer" does not mean "is not staff".
- Tests: `AuthorizationMatrixTests` proves the API for every role. The tests of the website check the menu of each role.

## Revisit when

The permissions become finer than three roles.
