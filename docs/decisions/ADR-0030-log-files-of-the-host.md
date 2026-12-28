# ADR-0030: How many log files the host keeps

Date: 2026-12-25

Status: Accepted

Decided by: Karam

Risks: none (R-022 stays Open for Phase 6; written down in Milestone 17)

## Context

Serilog writes to the console and to a file on the volume `hostlogs`. Seq comes in Phase 6, and R-022 (log storage grows
without limit) is decided then. The files need a limit from the first day.

## Options considered

- A. 31 files of at most 100 MB.
- B. The defaults of the Serilog file sink.
- C. No deletion for now.

## Decision

Option chosen: **A.** A new file every day, and also when a file reaches 100 MB. The oldest is deleted when there are more
than 31. The values are in `appsettings.json` (`Serilog:WriteTo:File`).

## Consequences

- The volume holds at most about 3.1 GB of logs.
- 31 files are 31 days only while no day needs a second file.
- The output of each container is limited by Docker, apart from this: `CONTAINER_LOG_MAX_SIZE` and `CONTAINER_LOG_MAX_FILE` in
  `.env`. The logins are only in the log of the Keycloak container (ADR-0025), so they live as long as that log.
- Deleting old log files is no exception to ADR-0005: they are not data of the application.

## Revisit when

Phase 6, with R-022 and Seq.
