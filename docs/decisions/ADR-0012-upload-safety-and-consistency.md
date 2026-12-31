# ADR-0012: Upload safety and file-database consistency

Date: 2026-11-24

Status: Accepted

Decided by: Karam

Risks: R-042, R-043

## Context

Uploads can be unsafe (malware, a wrong type, oversized). A crash between writing the file and
saving the record can leave the disk and the database out of sync.

## Options considered

R-042 (unsafe or oversized uploads):

- A. An allow-list checked against the real content signature, plus size limits.
- B. An antivirus scan (a ClamAV container) before the file becomes Active.
- C. Both.

R-043 (out of sync after a crash):

- A. Record Pending first, write the file, mark Active, with a cleanup job for stale Pending.
- B. Write the file first, then the metadata, with a reconciliation job.
- C. An outbox.

## Decision

Option chosen: **R-042 C (both) and R-043 A (Pending first).**

1. A `FileRecord` is created with a new Guid, status **Pending**.
2. The stream is written under the unique name.
3. Size and SHA-256 are saved, and ClamAV scans the stream.
4. Clean: status **Active**. Infected or not allowed: status **Rejected**, never served.
5. A thin Hangfire job marks stale Pending records as **Failed**. It deletes nothing.

**Upload limit** (Karam, 2026-12-27): five uploads per user per minute, with the rate limiter of ADR-0002. The number and the
window come from Options. A refused upload counts too, and the answer is 429 with `Retry-After`.

Limits, allowed content types, the root path, the Pending timeout and the scan settings come from
Options.

## Implementation

Built in Milestone 13.

- **The client is nClam 9.0.0** (Apache-2.0, no dependencies on .NET 10), behind our own `IFileScanner`. It speaks the
  `INSTREAM` command of the daemon and sends the stream in chunks. It has three weak points, all handled in
  `ClamAvFileScanner`: the connection has no time limit, the client has a size limit of its own (25 MB), and its buffer of
  128 KB would be in the large object heap for every scan, so ours is 64 KB. Its last
  release is from February 2024, but the protocol is stable. ClamAV.Net is not at version 1 yet, and the other packages
  are old, previews, or part of another framework.
- **The declared type must be in the allow-list, and the first bytes of the saved file must be the signature of that type.**
  Known types: PNG, JPEG, GIF (Karam, 2026-12-31) and PDF. A type that is not known cannot be allowed by configuration alone: the host does not start.
- **What fails before the file is written leaves no record:** a type that is not allowed, an empty or too large file, a record
  that does not exist. A wrong signature or malware leaves a Rejected record with its
  size and SHA-256 (confirmed by Karam, 2026-12-27), and the file stays on disk.
- **`MaxUploadBytes` is 5 MB and can be at most 25 MB**, the `StreamMaxLength` of the daemon.
- **No clear answer is never "clean":** when ClamAV is down, too slow or answers with an error, the upload gets 503. The
  record stays Pending, and the job marks it as Failed.
- **A record leaves Pending once.** The upload and the job both use one conditional UPDATE (`WHERE Status = Pending`), without
  a row version (ADR-0001). An upload that loses against the job answers 409.

## Consequences

- ClamAV needs a lot of RAM for its signatures: its container gets its own memory limit, checked with
  `docker stats`: 3 GB, the minimum of its documentation (confirmed by Karam, 2026-12-27). It used 962 MB after the start (2026-12-27); the update of the
  signatures was not measured. It needs time to load signatures, so uploads wait or answer 503 until it is healthy.
- The scan streams the file to the ClamAV daemon; the file never loads whole into memory.
- A Failed or Rejected file stays on disk (ADR-0005).
- Tests: EICAR is rejected, a content type that disagrees with the signature is rejected, an oversize
  file is rejected, a Pending or Rejected file is never served, the stale-Pending job.

## Revisit when

Upload volume or scan latency becomes a problem (Phase 8 measurements).
