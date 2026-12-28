# ADR-0011: File storage, naming, linking and access

Date: 2026-11-24

Status: Accepted

Decided by: Karam

Risks: R-040, R-041, R-061, R-062

## Context

No file content is stored in the database (golden rule 14). It must be decided where files
physically live, who owns them, how they are named and linked to their business record, who may
open them, and where the storage adapter lives.

## Options considered

R-040 (where files live): a Docker named volume on local disk; a bind mount or network share;
S3-compatible storage (MinIO container); cloud blob storage. Also: a dedicated Files service, or the
shared file abstraction used by each service.

R-041 (naming and linking): name = a Guid per upload plus a validated extension; folders by module
and date, or flat; the file record links to the business record (ModuleName, EntityName, EntityId), or
the business record keeps a FileId, or both.

R-061 (access to a file owned by a record in another service): Files checks the token roles and the
file's creator only; Files asks the owning service whether the user may read the record (typed
client); the owning service issues a short-lived signed link that Files verifies.

R-062 (where the file storage adapter lives): stays in Shared.Infrastructure; moves into the Files
service; the other adapters stay shared either way.

## Decision

- **R-040:** a Docker named volume, owned by a dedicated Files context (a module in Phase 1, its own
  service from Phase 5). Other contexts call it through its HttpApi.Client and keep at most a file Guid.
- **R-041:** the `FileRecord` holds `ModuleName`, `EntityName` and `EntityId`. The unique name is a
  Guid per upload (the FileRecord's own Id) plus an extension taken from the validated content type,
  never from the user's file name. Folders by module and date:
  `{RootPath}/{Module}/{yyyy}/{MM}/{fileId}{ext}`. The record stores the relative path; the root comes
  from Options. The original file name is kept in `OriginalName` for display and downloads only.
- **R-061:** an Admin can open any file. Anyone else can open a file only if they can see the record it
  belongs to. Files asks the owning service through `IFileOwnerAccessChecker` (declared in
  Domain.Shared.Layer, implemented by each owning service). If the owning service cannot answer,
  access is denied. In Phase 1 the check is a direct call to the owning module.
- **R-062:** the `IFileStorage` implementation stays in Shared.Infrastructure. The interface is
  declared in Domain.Shared.Layer with the other abstractions (ADR-0017). Wording clarified by Karam,
  2026-11-26.
- **Upload** (Karam, 2026-12-27): only an Admin or a Manager uploads (policy `Files.Upload`), and only for a record that
  exists.
- **Download without signing in** (Karam, 2026-12-27): the record decides. Everyone can read a product, so everyone can
  open its files. The file of an order needs the customer of the order, or the staff.
- **Administration** (Karam, 2026-12-27): an Admin or a Manager reads the file records, whatever their status (policy
  `Files.Read`): the files of one business record, or one file by its id.
- **Product image** (Karam, 2026-12-27): an Admin or a Manager sets it (policy `Products.Manage`). The file is an Active image
  that was uploaded for the same product. The product keeps only its id, and the old image stays on disk.

## Consequences

- No foreign keys from `FileRecord` to the business record (it lives in another service).
- One record can have many files.
- `IFileStorage` is the only way to touch file content. Upload and download are streamed; never a
  `byte[]` or `MemoryStream` for a whole file. SHA-256 is computed while streaming.
- Files are served through the API with authorization checks, `nosniff` and attachment downloads,
  never from a public static folder.
- A download that is not allowed answers 401 without a token and 403 with one. A file that is not Active answers 404, for an
  Admin too.
- Catalog and Orders have an `IFileOwnerAccessChecker`. A module without one cannot answer: nobody uploads a file for it,
  and only an Admin could open one.
- Logs carry file ids, sizes and durations, never content or file names.
- A model test forbids `VARBINARY(MAX)` and unbounded `byte[]` on entities.
- Tests: the access rule (Admin, owner, another customer), across services from Phase 5.

## Revisit when

Storage moves to MinIO, S3 or blob storage (only the `IFileStorage` implementation changes).
