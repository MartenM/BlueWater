# CLAUDE.md

## Commands

```
dotnet build Bluewater.sln
dotnet run --project src/Bluewater.Api           # http://localhost:5066, https://localhost:7292
dotnet test src/Bluewater.Tests/Bluewater.Tests.csproj --filter "FullyQualifiedName~ServiceName"  # targeted (preferred per-change)
dotnet ef migrations add <Name> --project src/Bluewater.Infra --startup-project src/Bluewater.Api
```

The API needs a running Postgres matching the `Database` section of `appsettings.Development.json`. On startup it applies migrations automatically, and in Development seeds an admin user (`admin` / `admin`), a season and groups if `Users` is empty.

## Key file locations

| What | Where |
|---|---|
| Service interface / implementation | `src/Bluewater.Core/Services/Abstractions/I<Name>Service.cs`, `src/Bluewater.Core/Services/<Name>Service.cs` |
| DI registration | `src/Bluewater.Api/Extensions/WebApplicationBuilderExtensions.cs` (`AddBluewater()`, not `Program.cs`) |
| Controller | `src/Bluewater.Api/Controllers/Api/<Name>Controller.cs` |
| DTO | `src/Bluewater.Core/Dto/<Feature>/` |
| Validator | `src/Bluewater.Core/Validators/<Request>Validator.cs` (auto-scanned) |
| Domain model | `src/Bluewater.Domain/Models/<Feature>/` |
| Test class | `src/Bluewater.Tests/Services/<Name>ServiceTests.cs` |

## Architecture

`Bluewater.Api --> Bluewater.Core --> Bluewater.Infra --> Bluewater.Domain` (Domain is POCOs only).

Non-obvious behavior:

- **Auditing / soft delete** — `BluewaterContext.SaveChanges` auto-stamps `IAuditable` entities (Created/Updated/Deleted At/By), turns deletes into soft deletes, applies a global `DeletedAt == null` query filter, and revives soft-deleted `IAuditableRelation` composite-key rows instead of inserting duplicates.
- **Permissions** — never assigned to users directly. A `UserGroup` is instantiated per `BlueSeason` as a `UserGroupInstance`; members and permissions attach to the instance, so both are season-scoped. `BlueAppSettings.CurrentSeasonId` is the current season.
- **Authorization** — `[Authorize]` for "just logged in", `[BlueAuthorize(BluePermission.X)]` for permission-gated endpoints (checks the `permission` claim).
- **File storage** — `IFileStorageService` stores `StoredFile` metadata; bytes go to a local or S3 `IFileContentStore` (`FileStorage:Provider`). Every store call names a `FileCategory`, which determines the folder (and optionally S3 bucket/prefix per category). `S3FileContentStoreTests` only run when `BLUEWATER_TEST_S3_URL` is set (e.g. SeaweedFS from `tools/dev-tools/docker-compose.yml`).

## Controller conventions

- Thin: no business logic, no `try`/`catch` — exception filters in `Filters/` map `BlueNotFoundException`, `BlueValidationException`, FluentValidation's `ValidationException`, etc. to HTTP responses.
- Return the plain success type (`Task<SomeResponse>` or bare `Task` for 200 OK), not `IActionResult`/`ActionResult<T>`, so OpenAPI schemas stay accurate. Only binary downloads return `IActionResult`.
- A new exception type needs its own filter in `Filters/`, registered in `Program.cs` (`options.Filters.Add<...>()`). Existing filters also map `UnauthorizedAccessException` (use it for ownership checks) and `FileNotFoundException`.
- OpenAPI: enums are emitted as strings (`EnumSchemaTransformer`); inspect the contract at `/scalar` before running `generate:api`.

## Adding an endpoint (checklist)

1. DTOs in `Core/Dto/<Feature>/` (use `PagedResult<T>` from `Dto/Common` for lists); validator if non-trivial.
2. Service interface + impl; throw `BlueNotFoundException` / `BlueValidationException` / `UnauthorizedAccessException` for client errors.
3. Register the service in `AddBluewater()` **and** in `SqliteServiceTestBase`.
4. Controller: copy the shape of `NewsController` (`[ApiController]`, `[Route("api/[controller]")]`, `{id:guid}` route constraints, `/// <summary>` per action).
5. Domain model change → `dotnet ef migrations add`.
6. Service tests, run with `--filter`. Then the root `CLAUDE.md` `generate:api` sequence.

## Request validation

For non-trivial request validation, write an `AbstractValidator<TRequest>` in `Core/Validators/` (reference: `UpsertNewsPostRequestValidator`). Validators can inject dependencies (e.g. `BluewaterContext` for existence checks). The service injects `IValidator<TRequest>` and calls `await _validator.ValidateAndThrowAsync(request)` first in **every** method taking that request (e.g. both Create and Update). No registration needed — validators are auto-scanned in both `AddBluewater()` and `SqliteServiceTestBase`.

## Testing conventions

xUnit + Shouldly. **Whenever you add or change a service, add/update its test class in the same change.**

- DB-backed services: extend `TestSupport/SqliteServiceTestBase` (in-memory SQLite via `EnsureCreated`). Register the service in the base's `ServiceCollection` mirroring `AddBluewater()`, and resolve via `GetService<IYourService>()` — never `new`. Reuse base helpers (`CreateUserAsync`, `CreateCurrentSeasonAsync`, `CurrentUserId`); only add shared helpers if multiple test classes need them.
- Cover happy path, `BlueNotFoundException`, each validation rule, and assert side effects (e.g. token rotation, soft-delete/revival) directly against `Db`.
- Pure-logic services: construct directly with `Options.Create(...)` / tiny hand-rolled fakes. No mocking library.
- Don't curl-test thin controllers; don't run the full suite per change — use `--filter`.
