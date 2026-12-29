# Golden rules and the tests that protect them

Which test fails when a golden rule of [AGENTS.md](../AGENTS.md) is broken. Written in Milestone 16.

- **Covered:** breaking the rule makes a test fail. The last column names what the test still cannot see.
- **Partly:** a part of the rule can only be judged by a person, in the review of the pull request.
- **NO TEST:** nothing fails when the rule is broken.

Why a rule has no test, or only a partial one, is written [below the table](#why-a-rule-has-no-full-test).

| # | Rule, in short | State | Tests | What no test sees |
|---|----------------|-------|-------|-------------------|
| 1 | Controllers contain no logic | Covered | `ControllerLogicTests` | - |
| 2 | Logic only in Application Services, Domain Managers and the domain model | Partly | `DomainLogicTests`, `ControllerLogicTests`, `JobTests`, `AggregateBoundaryTests` | Whether logic sits in the right class of the Application or the Domain, and a business rule that a repository writes as a query |
| 3 | Database access through repositories, reads through `IAsyncQueryableExecuter` | Covered | `DbContextInjectionTests`, `DatabaseAccessTests`, `LayerDependencyTests` | A query that is run by a method with a second argument, such as `ToDictionary` |
| 4 | Everything shared lives in Domain.Shared.Layer | Partly | `SharedTypeTests`, `MessageKeyTests`, `ProjectReferenceTests` | Two types with different names and the same meaning |
| 5 | Every DTO in its place, the Domain never sees one | Covered | `DtoTests`, `ApplicationContractsTests`, `AggregateBoundaryTests`, `ContractTests` | A DTO whose name does not end with `Dto`, such as `UploadFileForm` |
| 6 | Mapster only inside Application Services | Covered | `MapperTests`, `PackageReferenceTests`, `MappingTests` | A mapping that is written by hand |
| 7 | NuGet versions once, in Directory.Packages.props | Covered | `PackageVersionTests` | - |
| 8 | No hard-coded values | Partly | `HardCodedValueTests`, `MessageKeyTests`, `DockerFilesTests`, `TranslationSeedFileTests`, `EnumValueTests` | Any other number or text in the code |
| 9 | Log generously and structurally, never secrets | Partly | `LogMessageTests`, `LoggingTests`, `LogSecrecyTests`, `SwaggerLoginTests` | Whether enough is logged |
| 10 | Memory-conscious, measure first | Partly | `MemoryTests`, `ContractTests.EveryListIsAPage`, `PagingTests`, `KeysetBatchReaderTests`, `LocalFileStorageTests`, `DockerFilesTests` | Any other waste of memory, and whether somebody measured first |
| 11 | No phase before its risks are decided | Covered | `DecisionTests` | Whether Karam really made the decision that a file names |
| 12 | Background work as thin, idempotent Hangfire jobs in the Host | Covered | `JobTests` (both), `PackageReferenceTests`, `ExpiredReservationTests`, `AbandonedPaymentTests`, `StockReservationTests`, `NotificationAndFileServiceTests` | Whether a new job is idempotent: each one needs its own test |
| 13 | Every identifier is a Guid | Covered | `IdentifierTests`, `ModelTests.EveryKeyIsAGuidTheDatabaseNeverGenerates`, `AggregateBoundaryTests`, `GuidKeyTests` (on demand) | An identifier whose name does not end with `Id` |
| 14 | No file content in the database | Covered | `ModelTests`, `DatabaseSchemaTests`, `FilesWithClamAvTests`, `LocalFileStorageTests` | - |
| 15 | Index the key columns, every list names its index | Partly | `IndexTests`, `IndexUsageTests`, `IndexPlanTests`, `ModelTests`, `OrderQueryTests`, `PaymentQueryTests` | Whether the named index is the right one: the plans of four queries are checked, not of all. With real data, SQL Server can still choose another one |
| 16 | Every request has a source from `client_id` | Covered | `HostTests.AnOrderKnowsItsSource`, `HostTests.ATokenOfAnotherClientIsRefused`, `LoggingTests`, `OptionsAndPolicyTests`, `RealmTests` | - |
| 17 | Swagger everywhere, with an Authorize button | Covered | `SwaggerTests`, `SwaggerLoginTests` | The button itself: it was tried by hand in a browser (Milestone 9) |
| 18 | A branch and a README per phase, squashed pull requests | **NO TEST** | - | Everything, see below |
| 19 | Six nullable audit columns on every table, soft delete only | Covered | `EntityAuditColumnsTests`, `ModelTests`, `DatabaseSchemaTests`, `AuditTests`, `AuditSaveChangesInterceptorTests`, `BulkOperationTests`, `DatabaseAccessTests` | - |
| 20 | No try/catch without handling, one error handler | Covered | `ExceptionHandlingTests`, `ErrorHandlingTests`, `ErrorMessageReaderTests`, `HostTests` | - |

## Why a rule has no full test

| # | Reason |
|---|--------|
| 18 | **No test at all.** The rule is about the history of the repository, not about its content. A test sees one checkout: it does not know from which branch a phase was built, and CI checks out one commit without the other branches. That a pull request was squashed is a choice on GitHub at the moment of the merge. That a README is right is proven only by following it on a clean clone (Milestone 17). What protects the rule instead: the pull request checklist in [AGENTS.md](../AGENTS.md), ADR-0019 and the review of Karam |
| 2 | A test sees which class calls what, not whether an `if` is a business rule |
| 4 | A test compares names. That two types with different names mean the same is a judgement |
| 8 | A test finds the known forms: addresses, origins, header names, connection strings, texts of errors. Whether another number deserves a name is a judgement |
| 9 | A test proves the form of a log message, and that known secrets do not appear. "Generously" has no number |
| 10 | A test finds known forms of waste: blocking calls, whole files in memory, lists without a page. "Measure first" is about how somebody worked |
| 15 | A test sees that a list names an index that exists. Which index SQL Server takes depends on the data. The proof with real data is Phase 8 |

## Tests that Milestone 16 asks for by name

| What | Test |
|------|------|
| Every reference rule | `ProjectReferenceTests`: the complete list of references of every project |
| No infrastructure package in the inner projects | `PackageReferenceTests`, `LayerDependencyTests`. The five innermost projects have no package at all |
| `[Authorize]` or `[AllowAnonymous]` | `ControllerTests` |
| The authorization matrix | `AuthorizationMatrixTests`: every endpoint with every role, without a role and without a token |
| Six audit columns, no unbounded `byte[]` | `ModelTests` on the model, `DatabaseSchemaTests` on the real tables |
| Translations | `TranslationSeedFileTests` |
| `dotnet ef migrations has-pending-model-changes` | `ModelTests.TheMigrationsMatchTheModel` asks EF Core the same question in every test run |
| One million Guids | `GuidKeyTests`, on demand |

## One million Guids (ADR-0010)

`GuidKeyTests` inserts one million rows into a table whose clustered primary key is the Guid, once with
`Guid.CreateVersion7()` and once with a random `Guid.NewGuid()`. Each run has its own database, and inserts 1,000 rows in
each transaction. A row has the key, the six audit columns and a text of 100 letters; the table has no other index. The test
has no limit for the numbers. Karam accepted the fragmentation on 2026-12-27, and ADR-0010 stays as it is.

Measured on 2026-12-27 on Karam's machine (SQL Server in Docker, `SQL_SERVER_IMAGE` of `.env.example`):

| Run | Key | Insert time | Fragmentation | Pages | Pages full |
|-----|-----|-------------|---------------|-------|------------|
| 1 | Version 7 (first) | 51.9 s | 99.26 % | 58,421 | 66.6 % |
| 1 | Random (second) | 53.0 s | 99.26 % | 58,347 | 66.7 % |
| 2 | Random (first) | 50.3 s | 99.30 % | 58,420 | 66.6 % |
| 2 | Version 7 (second) | 55.4 s | 99.31 % | 58,426 | 66.6 % |
| 4 | Version 7 (first) | 60.0 s | 99.29 % | 58,539 | 66.5 % |
| 4 | Random (second) | 56.4 s | 99.33 % | 58,424 | 66.6 % |

Run 3 gave the same fragmentation (99.31 % and 99.29 %). Its times are left out, because the machine was busy. Run 4 is the one of
part B, alone on the machine, right after the three full runs of the suite.

The test does not run with the others (decided by Karam, 2026-12-27): it takes more than two minutes and loads the disk. This shows its numbers:

```powershell
dotnet run --project test/OrderFlow.EntityFrameworkCore.Tests --configuration Release -- -explicit only -class "*GuidKeyTests" -showLiveOutput
```

## Review against the golden rules (Milestone 16)

The code of `src/`, the Docker files and the documents were read once more on 2026-12-27, for what no test sees. No finding was a
wrong result for a user. Gaps that were known before are in [project-state.md](project-state.md). The line numbers are those of
the commit `337f4a1`.

**V1 to V15, C2 and C3 are fixed** (decided by Karam, 2026-12-27: before Milestone 17). C1 is closed by an
exception in the convention (decided by Karam, 2026-12-27): `private static readonly` fields are PascalCase, in AGENTS.md and in
`.editorconfig`. The points under "Open to interpretation" were not changed. New tests keep some of the findings
away: `IndexPlanTests` (V3, V5), `IndexUsageTests` (V1, V2), `ValueObjectTests` (V11), `LoggingTests` (V13) and `NamingTests` (C2).

### Violations

| # | Rule | File | What |
|---|------|------|------|
| V1 | 15 | `src/OrderFlow.Domain/Catalog/CatalogRepositories.cs:25`, `:30` and `src/OrderFlow.EntityFrameworkCore/Catalog/StockItemRepository.cs:28`, `:32` | `ListByProductsAsync` and `ListByOrderAsync` name no index |
| V2 | 15 | `src/OrderFlow.Application/Orders/OrderLineReader.cs:36` | The query of the products and prices of an order names no index |
| V3 | 15 | `src/OrderFlow.Application/Orders/OrderAppService.cs:102` | The list with an open status names `OpenByStatusCreated`, which does not hold the default sorting (newest first, then the id): SQL Server sorts these orders. ADR-0006 asks that the sorting matches an index |
| V4 | 15 | `src/OrderFlow.Application/Orders/OrderAppService.cs:76` | "For both sortings" is wrong: `ByCustomerCreated` does not hold the sorting by order number |
| V5 | 15 | `src/OrderFlow.EntityFrameworkCore/Catalog/StockItemConfiguration.cs:57` | `ReservedByCreationTime` does not hold `OrderId` and `StockItemId`, which the query of the expiry job reads: a lookup for each row |
| V6 | 3 | `src/OrderFlow.Application/Files/FileAppService.cs:138` | The job changes file records that it read through the query. ADR-0007: what will be changed is loaded with a repository method. The result is right, because `TryLeavePendingAsync` writes with its own statement |
| V7 | 8 | `src/OrderFlow.Application/Files/FileAppService.cs:141` | The job takes its batch size from `MaxPageSize`, the setting of the lists. The other two jobs have their own option |
| V8 | 8 | `src/Identity.Infrastructure/Keycloak/KeycloakAdminTokenProvider.cs:64` | `grant_type`, `client_credentials`, `client_id` and `client_secret` are literals |
| V9 | 8 | `src/OrderFlow.Domain/Files/FileRecord.cs:154`, `src/OrderFlow.Domain.Shared/Files/FileConstants.cs:28`, `src/OrderFlow.Application/Files/FileStorageOptions.cs:28`, `src/Shared.AspNetCore/BackgroundJobs/HangfireOptions.cs:70` | Numbers without a name: 2, 10, seven days in minutes, one day |
| V10 | 4 | `src/OrderFlow.EntityFrameworkCore/Localization/TranslationConstants.cs:7` and `src/OrderFlow.Domain.Shared/Files/FileConstants.cs:22` | The length of a module name is written twice |
| V11 | 4 | `src/OrderFlow.EntityFrameworkCore/Extensions/EntityTypeBuilderExtensions.cs:13` and `src/Domain.Shared.Layer/ValueObjects/Money.cs` | The precision 18 of the column and the largest amount are two values that must change together |
| V12 | 9 | `src/OrderFlow.Application/Files/FileAppService.cs:145` | The job logs how many files it marked as Failed, not which ones |
| V13 | 9 | `src/OrderFlow.Application/Identity/UserAppService.cs:69`, `:86` | The Audit category says "assigned" or "removed" also when the user already had, or did not have, the role |
| V14 | 9 | `src/OrderFlow.HttpApi.Host/BackgroundJobs/RecurringJobSchedule.cs:29`, `src/Identity.Infrastructure/Keycloak/KeycloakAdminTokenProvider.cs:59` | No log line for the schedules that are written, and none for a new token of the admin account |
| V15 | 18 | `docs/indexes.md:4`, `docs/event-storming.md:84`, `README.md:14` | Old text: rows of later migrations, a question that ADR-0025 answered, and a stack without Keycloak and ClamAV |

### Code conventions of AGENTS.md

| # | File | What |
|---|------|------|
| C1 | `Order.cs:18`, `OrderNumberFormat.cs:12`, `:13`, `UserAppService.cs:28`, `KeycloakAdminTokenProvider.cs:22`, `TranslationSeedFile.cs:20`, `RecurringJobSchedule.cs:26`, `AuthorizationPolicies.cs:8`, `BackgroundJobExtensions.cs:26`, `ErrorResponsesTransformer.cs:16`, and the test projects | `private static readonly` fields in PascalCase. The convention says `_camelCase` for private fields and names no exception. The build does not report it |
| C2 | `src/Shared.AspNetCore/Authentication/ServiceCollectionExtensions.cs:57`, `:72` | Two methods return a `Task` and have no suffix `Async` |
| C3 | `Entity.cs:5`, `IFullAudited.cs:5`, `LogCategories.cs:6`, `PaymentStatus.cs:9`, `FilesLog.cs:6`, `ErrorHandlingExtensions.cs:42`, `Directory.Packages.props:59` | Comments that no longer say what the code does |

### Open to interpretation

| Rule | File | What |
|------|------|------|
| 2 | `src/OrderFlow.Application/Orders/OrderLineReader.cs:48` | A helper class decides that an inactive product cannot be ordered. It is neither a service, a manager nor the domain model |
| 3 | `src/OrderFlow.HttpApi.Host/HealthChecks/SqlServerHealthCheck.cs:21` | The health check opens its own connection. The test allows it, but no ADR says so |
| 5 | `src/OrderFlow.HttpApi/Models/UploadFileForm.cs:12` | It inherits from a DTO and lives in `HttpApi`, because only that project may know `IFormFile` |
| 6 | `src/OrderFlow.Application/Files/FileAppService.cs:94` | `FileContentDto` is filled by hand, because the stream does not come from the entity |
| 9 | `src/OrderFlow.Application/Orders/OrderAppService.cs:97` | The order number is logged as a manager typed it, without a check of its format |
| 10 | `src/OrderFlow.Application/Paging/PagingOptions.cs`, `src/OrderFlow.Application/Exports/ExportOptions.cs` | The settings accept a maximum up to `int.MaxValue`. Their values are 1000 |
| 10 | `src/OrderFlow.Application/Catalog/StockAppService.cs:98` | The list of skipped orders grows without a limit during one run |
| 15 | `CategoryManager.cs`, `ProductManager.cs`, `CustomerManager.cs`, `StockManager.cs`, `PaymentManager.cs` | The uniqueness checks name no index. They count, they list nothing |

No finding: rules 1, 7, 11, 12, 13, 14, 16, 17, 19 and 20.
