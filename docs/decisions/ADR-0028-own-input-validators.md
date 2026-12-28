# ADR-0028: Input is checked by our own validators

Date: 2026-12-24

Status: Accepted

Decided by: Karam

Risks: none (the plan names no library; written down in Milestone 17)

## Context

The Application layer checks every input DTO before it calls the domain. The plan asks for validators and names no
library. An error has one code and one message from the Translations table (ADR-0021), so a list of errors per field has
no place to go.

## Options considered

- A. Our own classes behind one interface.
- B. The package FluentValidation.

## Decision

Option chosen: **A.** One class per input DTO implements `IInputValidator<T>` in the Application project. It throws an
`ErrorException` with `ErrorCode.ValidationFailed` and a `MessageKey` at the first rule that fails.

## Consequences

- No package, and the texts come from the same table as every other error.
- The client learns one problem at a time.
- The aggregates still check their own invariants: a validator is not the only guard.

## Revisit when

`ErrorDto` carries details per field (R-057).
