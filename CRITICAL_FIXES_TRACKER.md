# Critical Fixes Tracker

Source: `ARCHITECTURE_AND_CODE_AUDIT.md` (+ new findings from Phase 1 inspection of `Program.cs` / `ConfigureServices.cs` / `.csproj`, marked **NEW**).
Rules: see `CLAUDE.md`. Baseline build (2026-11-05): ✅ 0 errors, 85 warnings, no test projects.

Ordering: foundational architecture first (error handling, composition root, options, packages, data-access primitives), then security & logic fixes built on top of it.

| Order | ID | Category | Issue Summary | Architectural Impact | Target File(s) | Status | Resolution Notes |
|---|---|---|---|---|---|---|---|
| 0 | CRIT-05 | Security | Hardcoded backdoor credentials in `AuthenticationController` issue admin tokens. | Controller is now thin for login (delegates to `LoginQuery` only). Executed first per owner decision. | `Studio.Api/Controllers/AuthenticationController.cs` | **Resolved** | Removed the hardcoded credential branch + now-unused usings. Credentials were not present anywhere else (seed/scripts). ⚠️ Tokens already minted via the backdoor stay valid up to 1 year (CRIT-04) — **rotate the production JWT signing secret**. Credentials remain in git history. |
| 1 | ARCH-01 (**NEW**) | Arch / Security | Inline `UseExceptionHandler` returns `exception.Message` to clients in all environments (information disclosure); no logging; duplicated by `CatchExceptionFilterAttribute`. | Establishes single global `IExceptionHandler` + RFC 7807 `ProblemDetails`; all later fixes rely on it for safe failure output. | `Studio.Api/Program.cs`, `Studio.Api/Filter/CatchExceptionFilterAttribute.cs`, new `Studio.Api/ExceptionHandling/*` | **Resolved** | Added `ExceptionHandling/` (`ValidationExceptionHandler` → 400 `ValidationProblemDetails`; `GlobalExceptionHandler` → 500 `ProblemDetails`, structured `ILogger` log, details only in Development, client-abort → 499 without error log) + `AddApiErrorHandling()` (`AddProblemDetails` with `traceId`). `Program.cs`: `app.UseExceptionHandler()` right after Serilog request logging, inline lambda removed. Deleted `CatchExceptionFilterAttribute` (static `Log.Logger`, partial coverage) and its usage on `BaseController`/`PublicBaseController`. Contract: 500 body changes from `{ error }` to ProblemDetails. |
| 2 | MAJ-09 | Arch | Inconsistent error handling (`Result.Failed`, `saveResult.Failed<T>()`, thrown exceptions). No error codes → status mapping. | Unified `Result<T>` with typed error kind → one HTTP mapping in `ResultExtensions`. Basis for 403/409/404 semantics in security fixes. | `Studio.Application/Common/Result.cs`, `Studio.Api/Extentions/ResultExtensions.cs`, `Studio.Api/Controllers/BaseController.cs` | **Resolved** | New `Application/Common/ErrorType` (None/Failure/Validation/NotFound/Conflict/Unauthorized/Forbidden). `Result` gains `ErrorType` (invariant: None⇔success; unclassified failure ⇒ Failure; serialized as string `errorType`, omitted on success) + factories `Invalid/NotFound/Conflict/Unauthorized/Forbidden` (and `Result<T>` equivalents); `Failed<T>()` now preserves `ErrorType`. All 393 existing call sites compile unchanged (→ `Failure`). Single mapping `ErrorType.ToStatusCode()` in `ResultExtensions`, applied globally by `Filter/ResultHttpStatusFilter`, gated by typed option `ApiResponses:MapFailuresToHttpStatusCodes` (default **false** = legacy 200 envelope, so the frontend does not break). Enable after frontend reads status/`errorType`. New/remediated handlers must use the typed factories. |
| 3 | ARCH-02 (**NEW**) | Arch / Tech | Composition root anti-patterns: `BuildServiceProvider()` + sync SQL during CORS registration (second root container, frozen origins); auto-migration on every startup with swallowed errors; middleware order (CORS before routing, no HTTPS/HSTS, no security headers). | Removes captive/duplicate container, moves CORS to runtime `ICorsPolicyProvider`, corrects pipeline order, adds security headers, gates migrations. | `Studio.Api/Program.cs`, `Studio.Api/ConfigureServices.cs`, `Studio.Api/Extentions/ApplicationBuilderExtensions.cs` | **Resolved** | **CORS:** `Api/Cors/TenantCorsPolicyProvider` (`ICorsPolicyProvider`, singleton) checks the request origin against `ITenantDirectory.GetActiveOriginHostsAsync` (cached) + `Cors:AdditionalOrigins`; echoes only the matched origin, `AllowCredentials`, preflight max-age 10 min. No I/O and no `BuildServiceProvider` during registration; tenant changes apply without restart. Fixed latent bug: `WebsiteUrl` origins were queried but never added (old code reused the `DomainName` list). The DEBUG-only `localhost:57706` → `appsettings.Development.json` `Cors:AdditionalOrigins`. **Migrations:** `Persistence/Extensions/DatabaseMigrationExtensions.ApplyDatabaseMigrationsAsync()` gated by `Database:MigrateOnStartup` (false in `appsettings.json`, true in Development); logs critical + rethrows (fail fast). **Pipeline:** Serilog → ExceptionHandler → HSTS (non-dev) → HTTPS redirect (`Security:EnforceHttpsRedirection`, default false) → SecurityHeaders → Localization → Swagger (dev) → Routing → CORS → RateLimiter (moved *before* tenant DB lookup) → Tenant → AuthN → AuthZ → UserValidation → endpoints. **Headers:** `Api/Middlewares/SecurityHeadersMiddleware` (nosniff, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, CSP `default-src 'none'; frame-ancestors 'none'` except `/swagger`), set via `OnStarting` so they survive exception handling; Kestrel `Server` header removed. Verified at runtime (curl). ⚠️ **Deploy action:** servers run as *Production* → auto-migration is now OFF there; set `Database__MigrateOnStartup=true` on the server or add a migration step to CI. |
| 4 | ARCH-03 (**NEW**) | Arch / Security | Config read via string indexers (`jwtSettings["Secret"]`), connection string `?? ""`, no startup validation; dev JWT secret committed in `appsettings.Development.json`. | Options pattern (`JwtOptions`, `ConnectionStrings`) with `ValidateOnStart`; secrets via user-secrets/env. Prerequisite for CRIT-04. | `Studio.Api/ConfigureServices.cs`, `Studio.Api/Helpers/JwtTokenHelper.cs`, `Studio.Infrastructure.Persistence/ConfigureServices.cs`, `appsettings*.json` | **Resolved** | Typed options, all `ValidateOnStart`: `JwtOptions` (DataAnnotations: Secret ≥ 32 chars, Issuer/Audience required, ExpiryMinutes 1…525600, default 1440), `DatabaseOptions` (connection string from `ConnectionStrings:StudioConnectionString`, required; `MigrateOnStartup`), `TenancyCacheOptions`, `TenantCorsOptions` (absolute-URI check), `SecurityOptions`, `ApiResponseOptions`. `JwtBearerOptions` configured through `AddOptions<JwtBearerOptions>().Configure<IOptions<JwtOptions>>` (no string lookups); `RegisterApiServices()` no longer takes `IConfiguration`. DbContext/`SqlConnectionFactory` read the validated options. Verified: short secret / missing connection string abort startup with an explicit `OptionsValidationException`. Dev secret left in `appsettings.Development.json` (owner's deliberate dev commit); production must supply `JwtSettings__*` via env/server config. |
| 5 | ARCH-04 (**NEW**) | Arch / Tech | Package drift: EF Core 8.0.0 (Application) vs 9.0.4 (Persistence/Api) on net8.0; `Microsoft.AspNetCore.Http` 2.3.0 in Infrastructure; `System.Drawing.Common` 10.x in Application. | Single EF Core version across layers (runtime binding safety); `FrameworkReference` for ASP.NET in Infrastructure. | All `*.csproj` | **Resolved** | No EF 9-only API in use (`ComplexProperty` is EF 8) → per owner decision all on **8.0 LTS**. Introduced **Central Package Management** (`Directory.Packages.props`, versions removed from csproj). EF Core (+SqlServer/Design/Tools) 8.0.33, Localization 8.0.33, System.Drawing.Common 8.0.33, JwtBearer 8.0.33, System.IdentityModel.Tokens.Jwt 7.7.3 (required by JwtBearer 8.0.33), Serilog.AspNetCore 8.0.3. Infrastructure: `<FrameworkReference Include="Microsoft.AspNetCore.App" />` replaces `Microsoft.AspNetCore.Http(.Abstractions)` 2.3.0 + `Microsoft.Extensions.Http`. Persistence: + `Microsoft.Extensions.Options.ConfigurationExtensions` 8.0.0. Pinned patched transitive `System.Security.Cryptography.Pkcs` 8.0.2 / `.Xml` 8.0.5 (High: GHSA-846f-f764-76mx, GHSA-37gx-xxp4-5rgx via EPPlus) → `dotnet list package --vulnerable` clean. `dotnet ef migrations has-pending-model-changes` → no model changes. ⚠️ **Deploy action:** `deploy.yml` FTP step *excludes* `Microsoft.*.dll`, `System.*.dll`, `Serilog.*.dll`, `runtimes/**` → the server keeps old binaries (EF 9.0.4, JwtBearer 8.0.15, IdentityModel 7.1.2). Lower-than-referenced assemblies (IdentityModel 7.1.2 < 7.7.3, JwtBearer) will fail to load. **The next deploy must upload these DLLs once** (temporarily remove the exclusions). |
| 6 | CRIT-08 | Tech | `SqlConnectionFactory` connections not disposed; sync-over-async (`GetAwaiter().GetResult()`) in `TenantValidationMiddleware` → pool exhaustion / thread starvation. | Async-only `IDbConnectionFactory` returning `DbConnection` with `await using`; middleware fully async. | `Studio.Infrastructure.Persistence/**/SqlConnectionFactory.cs`, `Studio.Infrastructure/Tenancy/TenantValidationMiddleware.cs` | **Resolved** | `ISqlConnectionFactory` now returns `DbConnection` (`IAsyncDisposable`); `SqlConnectionFactory` is a stateless singleton fed by `IOptions<DatabaseOptions>` and disposes the connection if `OpenAsync` fails. New Application port `ITenantDirectory` + Persistence `Readers/TenantDirectory` (Dapper, `await using`, `CommandDefinition` with `CancellationToken`, `IMemoryCache`; negative results cached 30 s to blunt DB probing). `TenantValidationMiddleware`: `InvokeAsync(HttpContext, ITenantDirectory, IProblemDetailsService)` — no `IServiceProvider`/`CreateScope`, no blocking, `ILogger<T>` (MS logging, API key redacted in logs), generic 403 ProblemDetails (also covers the leaky-message part of CRIT-03). `TenantResolver` made static. Zero `GetAwaiter().GetResult()` left in the solution. |
| 7 | CRIT-07 + MAJ-07 + MAJ-02 | Arch / Tech | Multiple `SaveChangesAsync` per command without a transaction; domain events dispatched before commit → partial writes, events for rolled-back data. | Transaction boundary owned by UoW (`ExecuteInTransactionAsync` / transactional pipeline behaviour); events dispatched post-commit. Prerequisite for CRIT-06. | `CreateProjectCommandHandler.cs`, `CreateScheduleCommandHandler.cs`, `StudioUnitOfWork.cs`, `IStudioUnitOfWork.cs`, `DomainEventDispatcher` | **Resolved** | `IUnitOfWork.ExecuteInTransactionAsync<TResult>` (commit on successful `Result`, rollback on failure/exception, joins an ambient transaction) + `AcquireExclusiveLockAsync`. `CreateProject`: project insert + schedule/deposit linkage in one transaction (`PersistAsync`), `SingleAsync` → `NotFound` result; event raised/dispatched only after commit. `CreateSchedule`/`UpdateSchedule`: explicit transaction around check → save, commit before event dispatch. `StudioUnitOfWork.SaveChangesAsync`: `Console.WriteLine` → `ILogger` (MIN-03); no longer returns raw EF/SQL exception text to clients (generic message; concurrency → `Conflict`). Fixed latent bug: `CreateSchedule` set `ProjectTime.ScheduleId = schedule.Id` before the id existed (= 0) → now navigation `Schedule = schedule`. Note: `UpdateSchedule` changes `reminderNotif.SendAt` after its save — persisted only if an event handler saves later (pre-existing; unchanged). Not done: transactional outbox for events (MAJ-02 full), a generic transactional pipeline behaviour (handlers with mixed read/notify flows need case-by-case review). |
| 9 | CRIT-04 | Security | JWT expiry hardcoded `DateTime.Now.AddYears(1)`, ignores config. | `JwtOptions.ExpiryMinutes` + `TimeProvider`/UTC; token issuance behind an Application port. | `Studio.Api/Helpers/JwtTokenHelper.cs` | **Resolved** | `JwtTokenHelper` is a stateless singleton on `IOptions<JwtOptions>` + `TimeProvider`: `nbf`/`exp` in UTC from `ExpiryMinutes` (validated 1…525600, default 1440), signing credentials built once, `jti` claim added. Validation side: `RequireExpirationTime = true`, `ClockSkew` 1 min (was default 5). ⚠️ Effective lifetime is now whatever the server config says — dev has `60000` (≈41 days); **set a deliberate production value** (no refresh-token flow exists yet; frontend now detects expired tokens and redirects to login). Not done: refresh tokens / revocation (needs product decision), moving issuance behind an Application port (kept in Api, which owns authentication). |
| 10 | CRIT-10 | Security | Password hashing not verified (login/change-password handlers). | `IPasswordHasher` port in Application, implementation in Infrastructure; rehash-on-login migration path. | `Features/Authentication/Queries/Login/*`, `Features/Authentication/Commands/ChangePassword/*` | **Resolved** | **Confirmed plaintext**: login matched `x.Password == request.Password` in SQL; `GetUser` returned plaintext passwords to clients; tenant seed created `admin`/`1`, `m`/`1`. Added Application port `IPasswordHasher` (+ `PasswordVerificationOutcome`) and Infrastructure `Services/Security/Pbkdf2PasswordHasher` (ASP.NET Core Identity v3: PBKDF2-HMAC-SHA512, 100k iter., per-user salt; singleton). Legacy plaintext rows are recognised (cannot collide: old column max 59 < 68-char hash), verified in constant time and **re-hashed on next successful login** (no big-bang data migration, no lockout). Unknown users get equal-cost dummy verification (no timing user-enumeration). Login: lookup by user name, `AsNoTracking`, projection to DTO, typed results (`Unauthorized`/`Forbidden`/`Invalid` for bad role instead of an `Enum.Parse` 500). ChangePassword / CreateUser / UpdateUser hash; UpdateUser with empty password keeps the current one; CreateUser without password gets an unguessable random one; `GetUser` never returns the password; tenant seed hashes initial passwords. Migration `20261105162310_WidenUserPasswordForHashing` (`base.Person.Password` nvarchar(59)→(256), only change). Unit tests: hasher incl. legacy path. Residual: plaintext remains for accounts that never log in again — optional one-off upgrade job later; `UserSeed` HasData row (deleted+inactive) left unchanged. |
| 11 | CRIT-01 + MAJ-04 | Security | Global query filters capture tenant id at model-build time; per-tenant model cache key. Risk of cross-tenant reads. | Filters reference DbContext instance member resolved per request; remove `TenantModelCacheKeyFactory`; single model. | `StudioDbContext.cs`, `ModelBuilderExtensions.cs`, `TenantModelCacheKeyFactory.cs`, `Persistence/ConfigureServices.cs` | **Resolved** | Filters moved to `StudioDbContext.QueryFilters.cs` (`ApplyGlobalQueryFilters`, same entity list/conditions) and reference the `CurrentTenantId` **instance member** → EF parameterizes it per query (`@__ef_filter__CurrentTenantId_0`). Deleted `TenantModelCacheKeyFactory` + `ReplaceService` → one shared model (no per-tenant model build/memory). `CurrentTenantId` setter now private; `UseTenant()` works at any time and is not overwritten by the request tenant. Removed old `AddGlobalFilters(int)` and its dead commented overload. Tests: per-context tenant parameter, shared model instance, tenant switch after first query (the old design's leak scenario). `has-pending-model-changes`: none. |
| 12 | CRIT-02 + MAJ-03 | Security | Interceptors modify entities without tenant check; `SetTenantIdInterceptor` silently overwrites `TenantId`. | Interceptors as defense-in-depth: reject cross-tenant writes, set `TenantId` only when unset. | `Persistence/Interceptors/*.cs` | **Resolved** | New `TenantIntegrityInterceptor` (stateless, registered first) replaces `SetTenantIdInterceptor`; uses the **same** tenant scope as the query filters (`StudioDbContext.CurrentTenantId`). Added: stamp when `TenantId == 0`, reject other explicit tenant. Modified/Deleted: original `TenantId` must equal scope. `TenantId` reassignment always rejected. System scope (no tenant: background jobs) trusts explicit ids but requires one. Throws `Application/Common/Exceptions/CrossTenantWriteException` (→ 500 ProblemDetails + error log; it is a bug/attack signal, not a business result). `CreateTenant` now calls `uow.UseTenant(newTenantId)` before seeding. `InvoiceNumberInterceptor` uses the context scope instead of `HttpContext` (no NRE outside requests). 8 unit tests. |
| 13 | CRIT-03 + MAJ-10 | Security | Tenant resolution from spoofable `Origin`/`Host`; null resolution path; leaky error message; no audit log. | Strict resolution chain; tenant bound to JWT claim / API key; generic 401/403 via ProblemDetails; structured audit logging. | `Studio.Infrastructure/Tenancy/TenantResolver.cs`, `TenantValidationMiddleware.cs` | **Resolved** | Resolution order kept (API key → Origin); failures return a generic 403 ProblemDetails (no "missing vs unknown vs inactive" distinction) and are logged with method, path, remote IP and resolve type (API key redacted); unknown identifiers negatively cached (30 s) to blunt probing (with CRIT-08). **Authorization no longer trusts the resolved tenant alone:** tokens now carry a `TenantId` claim (issued from the login request's tenant) and `UserValidationMiddleware` rejects (401) any token used on a request resolved to another tenant; legacy tokens without the claim are still checked by the tenant-filtered session query (staff). Verified at runtime: foreign-tenant token → 401. Rate limiter now runs before tenant DB lookup. API keys are unguessable for new tenants (SEC-NEW-01; rotate existing). Remaining (by design): `Origin` still selects the tenant for *anonymous* public endpoints (equivalent to visiting that tenant's site); no subdomain strategy added. |
| 14 | CRIT-06 | Tech / Logic | Check-then-insert race in schedule creation → double booking. | DB-enforced invariant (filtered unique index / app lock) + overlap check extracted to domain service (MIN-04); conflict → `Result` 409. | `CreateScheduleCommandHandler.cs`, `UpdateScheduleCommandHandler.cs`, Schedule EF configuration + migration | **Resolved** | Overlap is a *time-range* rule (and family overlap spans halls) → a unique index cannot express it. Bookings are now serialized with a SQL Server application lock (`sp_getapplock`, exclusive, transaction-owned, 15 s timeout) on `schedule-booking:{tenant}:{date}` (`Features/Schedules/ScheduleBookingLock`), acquired inside the transaction **before** the availability checks in `CreateSchedule`, `UpdateSchedule` and the public `CreateApointment` (online booking). Conflicts now return `Result.Conflict` (409 when the mapping flag is on). No schema change. Opt-in integration test (`STUDIO_INTEGRATION_DB`) proves a second transaction blocks until the first ends — **passed against the dev SQL Server**. Not done: MIN-04 (extract duplicated overlap logic into a domain service). |
| 15 | CRIT-09 | Tech | `CurrentUserService` creates a new DI scope + DbContext to fetch the user's name. | Name from JWT claim (or `IMemoryCache`); Infrastructure service no longer depends on UoW. | `Studio.Infrastructure/Services/CurrentUserService.cs`, `JwtTokenHelper.cs` | **Resolved** | Root cause of the service-locator was a DI cycle (DbContext → `ICurrentUserService` → UoW → DbContext). Now: JWT carries a `FullName` claim (`Shared/Constants/StudioClaimTypes`); `CurrentUserService` reads claims only (`TryParse` instead of `long.Parse`/`Enum.Parse` → no 500 on odd claims). For tokens issued before this change, fallback via new Dapper port `IUserDisplayNameReader` (`Persistence/Readers/UserDisplayNameReader`, tenant-scoped SQL, no DbContext → no cycle). **Also fixed `UserValidationMiddleware`:** removed the hard-coded bypass for `UserId=1/UserRoleId=1` (= the backdoor's token shape → backdoor tokens kept working for their 1-year lifetime even after CRIT-05); per-request check is now one Application query `ValidateUserSessionQuery` (user-role active, user active, role belongs to user, tenant + soft-delete filters) via MediatR instead of two service-located EF queries; 401 as ProblemDetails; removed the duplicate "need login" branch (handled by `UseAuthorization`). Verified at runtime: backdoor-shaped token → 401, customer token → 200. |
| 16 | MAJ-01 | Arch | `IStudioUnitOfWork` exposes 50+ `DbSet<T>`; EF leaks into Application. | Incremental: focused repository ports per aggregate, starting with those touched above (Schedule, Project). Not a big-bang rewrite. | `IStudioUnitOfWork.cs`, `StudioUnitOfWork.DbSets.cs`, new `I*Repository` | Pending | Deliberately not started in the autonomous session: a 3-day, all-handler refactor with high regression risk and no integration-test safety net. Groundwork done: tenant isolation now lives in the DbContext (filters + `TenantIntegrityInterceptor`), so repositories will not need to re-implement it; transaction/lock primitives are on `IUnitOfWork`. Suggested first slice: `IScheduleRepository` (`IsSlotTakenAsync`, `HasFamilyOverlapAsync`) — also resolves MIN-04. |

## Deferred (non-critical, tracked for later)
MAJ-05 (projection N+1), MAJ-06 (builder zero IDs), MAJ-08 (`DateTime.Now`→UTC — deferred by owner decision, existing rows are local time), MIN-01…MIN-08.
**NEW (seen during ARCH-01/MAJ-09):** `TenantController.ExportData` injects `IStudioUnitOfWork` and runs queries + `SaveChangesAsync` in the controller, and returns ad hoc `BadRequest(...)` — move to an `ExportTenantDataCommand` handler.

## Owner decisions (2026-11-05)
- CRIT-05 executed before Item #1.
- Migrations: typed flag `Database:MigrateOnStartup` (false in Production, true in Development); fail fast with logging on failure (→ ARCH-02).
- EF Core: downgrade to latest 8.0.x LTS unless an EF 9-only feature is in use (→ ARCH-04).
- MAJ-08 stays deferred.

## New critical findings (2026-11-05, autonomous session)
| ID | Category | Issue | Status | Resolution Notes |
|---|---|---|---|---|
| SEC-NEW-01 | Security | Tenant API keys were generated as `$"{0}_{DomainName}_{0}"` → `0_example.com_0`: **derivable from the public domain**, granting `x-api-key` tenant access to the public API. | **Resolved (code)** / ⚠️ ops | `CreateTenantCommandHandler` now issues 256-bit random keys (`RandomNumberGenerator`, hex). **Existing tenants still have derivable keys → rotate them** (`UPDATE base.Tenant SET ApiKey = <random>` and redeploy clients that use the key). |
| SEC-NEW-02 | Security | `GetUserQuery` returned users' passwords (plaintext) to the client. | **Resolved** | Folded into CRIT-10. |
| BUG-NEW-01 | Tech | `SendCustomerOTPCommandValidator` threw `NullReferenceException` (→ 500) on missing mobile number. | **Resolved** | `Cascade(CascadeMode.Stop)`; now 400 ValidationProblemDetails (verified). |
| OPS-NEW-01 | Deploy | `.github/workflows/deploy.yml` excludes `Microsoft.*.dll`, `System.*.dll`, `Serilog.*.dll`, `runtimes/**` from FTP upload → package updates are never deployed. | ⚠️ **Action required** | Upload those files once with the next deploy (see ARCH-04). Consider removing the exclusions permanently. |
| OPS-NEW-02 | Deploy | No migration step in CI; production relied on startup auto-migration (now off by default). | ⚠️ **Action required** | Set `Database__MigrateOnStartup=true` on the server, or add `dotnet ef migrations bundle` to CI. The pending migration `WidenUserPasswordForHashing` **must** be applied before the new code accepts logins that rehash (otherwise the rehash save fails — login itself still works, upgrade is retried). |
| SEC-NEW-03 | Security | `UserValidationMiddleware` skipped the active-user check for `UserId=1 / UserRoleId=1` — exactly the backdoor token shape — so tokens minted via the backdoor stayed valid after CRIT-05. | **Resolved** | See CRIT-09. Rotating the production JWT secret is still recommended (defense in depth). |
| OPS-NEW-03 | Security / Ops | The `SystemAdmin` role (tenant management: `TenantController.Create`, …) exists only as a string; no role row/user can hold it. The removed backdoor was the **only** way to obtain it → tenant management is now unreachable. | ✅ **Resolved 2026-12-07** | Platform accounts in server configuration (`Platform:Admins`) sign in with the `SystemAdmin` role; they have no database row and no studio data access. Needs the accounts configured on each server. |
| BUG-NEW-02 | Tech / Logic | Since `fa79fa7`, `ResolveAsync` (and the project-type template query/command) were stubbed to `return null` → **all 7 appointment SMS (reminder, after booking, deposit reminder/expiry, confirmed, rescheduled, payment link) were silently never sent**, even with global templates. | **Resolved** | New override entity `ProjectTypeNotificationTemplate` (tenant + soft-delete filtered, unique per tenant/project type/key; migration `ProjectTypeNotificationTemplate`, additive). `uow.ResolveNotificationTemplateAsync`: global template, with the lowest-priority project-type override applied (text, recipients, on/off), returned as a detached copy; 10 call sites migrated. `GET NotificationTemplate/GetProjectTypeTemplates` returns all 7 effective messages + supported placeholders; new batch `PUT NotificationTemplate/SaveProjectTypeTemplates` (validated, atomic) replaces the dead `UpsertProjectTypeTemplate`. Frontend modal from `c86490c` (BasicData.aspx) wired to it — see Frontend section. |
| SEC-01 (TaskList) | Security | No fallback authorization policy: Dashboard/BasicData/ShortUrl/ProjectRules/PaymentGateway were anonymous; bare `[Authorize]` admitted customer OTP tokens to staff endpoints (Project create/update/delete, DataPermission, Tag, User, Setting). | **Resolved** | `Api/Authorization/StudioPolicies`: Default + Fallback = Staff; explicit `[AllowAnonymous]` / `Customer` / `StaffOrCustomer` per endpoint; reflection allow-list tests. ⚠️ **Behaviour change:** anonymous callers now get 401 and customer tokens 403 on staff endpoints (frontend staff pages already send the JWT; `CustomerPanel.aspx` uses only the 4 customer endpoints). New public/customer endpoints must be added to `ControllerAuthorizationInventoryTests`. |
| SEC-A02 (TaskList) | Security | Customer OTP brute force: 4-digit `System.Random` code, no attempt counter, double redemption possible, no rate limiting on `Authentication/*`, OTP-throttle IP taken from the request body. | **Resolved** | 6-digit CSPRNG code; max 5 verification attempts per code enforced by an atomic conditional UPDATE before comparing (`IOtpChallengeStore`); single-use consume; per-IP `AuthPolicy` limiter (`RateLimiting:Auth`, default 20/min) with ProblemDetails 429. ⚠️ **Deploy:** migration `OtpVerifyAttempts` (additive) must be applied before this code runs, or `VerifyOTP` fails. Behind a reverse proxy, configure `ForwardedHeaders` first or every client shares one limit. |
| SEC-D02 (TaskList) | Security / Data | `ProjectCheckListItem` had no tenant and worker checklist queries ignored `ProjectId`: every project passing a step shared and ticked the first project's checklist; a client-chosen step id could reach another tenant's rows. | **Resolved** | Entity is a `BaseTenantEntity` with a query filter (interceptor-protected); lookups by project + step (`ProjectStepCheckList`); `WorkerCheckListDone` requires the project's real current step (`Conflict` otherwise). ⚠️ **Deploy:** migration `ProjectCheckListItemTenant` backfills `TenantId/CreatedById/CreationTime` from `base.Project` and THROWs if a row cannot be backfilled — run it in a maintenance window and keep a backup. No data repair needed; optional history reset documented in TaskList. |
| SEC-DB01 (TaskList) | Security | `Notification` and `CustomerFileReaction` had no tenant/soft-delete query filter: `RetrySendNotification` could re-send another tenant's SMS (on that tenant's credit) by id. | **Resolved** | Filters added; `BirthdaySmsSenderWorker` duplicate check (system scope) and `OtpChallengeStore` use `IgnoreQueryFilters()` + explicit `TenantId`; guard test requires a filter on every `BaseTenantEntity`. No migration. ⚠️ New background jobs that read these tables must use `UseTenant(id)` or an explicit tenant predicate. |
| SEC-S01 (TaskList) | Security / Finance | Public booking API (`api/public/schedule/appointments`) posted a "deposit paid" ledger transaction for any client-supplied `depositPrice` and attached it to any family matched by mobile. | **Resolved** | Owner decision: never trust the amount — no ledger row, no "deposit received" SMS; claimed amount shown on the booking as unverified; bookings flagged "online, unverified". JSON contract unchanged. ⚠️ **Process change:** staff must record website-collected deposits via Payments; online bookings show unpaid until then (no auto-cancel — expiry schedules only come from staff pay links). |
| APP-300 (TaskList) | Finance / Bug | Customer-panel online payments (no short link) crashed with a NullReferenceException after the gateway confirmed them: money taken, no ledger row, retries answered "already paid". | **Resolved (code)** / ⚠️ data | Null-safe `OnlinePaymentPurpose.Resolve`; integration test reproduces the old crash and passes on the fix. ⚠️ **Action required:** run `Persistence/Scripts/Repairs/APP-300_RepairStuckOnlinePayments.sql` in production — review the `@Apply = 0` report against the gateway panel, then `@Apply = 1` (SSMS or `sqlcmd -f 65001`). Customers who paid since the customer panel went live may be showing a debt they already paid. |
| APP-301 (TaskList) | Finance / Concurrency | Payment callback was check-then-act with 3 un-transacted saves: concurrent callbacks could credit a payment twice (Zarinpal answers 101 to the second verify), and a failed last save lost the credit. | **Resolved** | Lock + transaction per payment, idempotent credit (also self-heals verified-but-uncredited payments), SMS after commit, FK + unique filtered index `UX_Transaction_OnlinePaymentId`. Concurrency test: 10 parallel callbacks ⇒ 1 credit, 1 gateway call. ⚠️ **Deploy:** run `Scripts/Repairs/APP-301_DuplicateOnlinePaymentCredits.sql` first — the migration `TransactionOnlinePaymentUnique` refuses to run while a payment is credited twice; resolve those with accounting. Any hand-run SQL that inserts into `base.[Transaction]` needs `SET QUOTED_IDENTIFIER ON` (SSMS default; `sqlcmd -I`). |
| SEC-A03 (TaskList) | Security / AuthZ | A Secretary could make herself Admin, reset/deactivate/delete Admin accounts, grant herself any page or discount; nothing protected the last Admin; any staff token could assign data permissions. | **Resolved** | Owner decision "junior staff only": `StaffManagementGuard` in the 5 handlers + `DataPermission` API → CoreStaffs. ⚠️ **Behaviour change:** Secretaries can no longer edit Admin/Secretary accounts or grant those roles, and can only grant pages/discounts they hold — `Personnel.aspx`/`Permission.aspx` show the server message (`ShowError`). |
| SEC-A04 (TaskList) | Security / Tenancy | `Permission` was not a tenant entity and had no filter: a tenant-A staff user could grant pages to a tenant-B user-role (shown in B's menu) and read B's grants. | **Resolved** | `Permission : BaseTenantEntity` + tenant filter (no schema change); `CreatePermission` validates user-role tenant (guard) and page ids, applies a diff. ⚠️ Run `Scripts/Repairs/SEC-A04_CrossTenantPagePermissions.sql` in production to list/remove grants injected before the fix. |
| SEC-A07 (TaskList) | Security / Auth | Every new tenant was seeded with `admin`/`1` and `m`/`1`. | **Resolved (code)** / ⚠️ ops | Random one-time admin password returned once by `Tenant/Create` (shown by `NewTenant.aspx`); no default secretary. ⚠️ **Contract change:** `Tenant/Create` `data` is now `{ tenantId, adminUserName, adminPassword }` (deploy the frontend change together). ⚠️ **Ops:** run `Scripts/Repairs/SEC-A07_DefaultPasswordAccounts.sql` in production and have every listed account — and the `admin`/`m` users of all tenants created before this fix — change their password. |
| SEC-D03 (TaskList) | Security / Tenancy | `OnlinePayment` had no `TenantId`: the anonymous gateway callback found and mutated payments of any tenant by Guid. | **Resolved** | Tenant entity + filter; foreign-tenant callback ⇒ NotFound. ⚠️ **Deploy:** migration `OnlinePaymentTenant` backfills `TenantId` from `base.Family` and THROWs if a payment has no family. |
| SEC-D04 (TaskList) | Security / Auth | Tenants whose domain contained `localhost` or `stage.studiomanagement.ir` got their OTP returned in the API response (no SMS). | **Resolved** | `IsDemo` removed; Development-only `Authentication:Otp:ReturnCodeInResponse` (startup fails elsewhere). ⚠️ **Behaviour change:** stage now sends real SMS; testers need a real mobile. |
| SEC-F01 (TaskList) | Finance / AuthZ | Invoice discount limits were bypassable: no check without a project, none for absolute amounts, no 100%/total cap (negative final price possible). | **Resolved** | `InvoiceDiscountPolicy` in Create/Update. ⚠️ **Behaviour change:** secretaries' over-limit discounts (incl. on project-less invoices and absolute amounts) are now rejected with the allowance message; set allowances per user-role in the permissions page. |
| SEC-F02 (TaskList) | Finance / AuthZ | Any Secretary could delete any ledger row, including invoice debit rows and gateway-verified online payments. | **Resolved** | Admin-only (handler `Forbidden` envelope), invoice rows and online payments refused (`Conflict`); soft delete keeps who/when. ⚠️ **Behaviour change:** Secretaries lose payment deletion on `FactorPaids.aspx`. |
| SEC-I03 (TaskList) | Security / Infra | Kavenegar SMS was a GET with API key, phone and OTP in the URL (logged by HttpClient) and HTML-encoded text (messages with `&`/`#` broken). | **Resolved** | Form POST, named client without request logging, masked phones, generic failure text. ⚠️ **Ops:** purge old HttpClient logs that may contain request URIs and rotate tenant Kavenegar API keys. |
| DOM-01 (TaskList) | Tenancy | Tenant-owned types without filters/interceptor coverage (`AuthKey`, `OTPRateLimit`, `Setting`, `ShortUrl`) and children without `TenantId` (`InvoiceChange`, `ProjectDesc`, `ProjectProjectType`, `StudioWorkShift(Staff)`); `NotificationTemplate` filter ignored soft deletes. | **Resolved** | `ITenantOwned` marker + filters for all; guard test covers every tenant-owned type. ⚠️ **Deploy:** migration `ChildEntitiesTenant` backfills five `TenantId` columns from their parents and THROWs on orphans. |
| INFRA-06 | SMS workers could send twice; auto-cancel raced deposit payment; failed saves lost notifications | ✅ Fixed 2026-11-13 | Per-tick instance lock for both workers; per-(schedule row, person) dedupe; save failures are retried, not lost; per-person rendered text; deposit expiry and payment credit share `ScheduleDepositLock`. No unique index (it would block deploy over historical duplicates). |
| INFRA-03 | Zarinpal adapter didn't match the v4 API (casing, `errors: []`, ignored code, ref_id 0) | ✅ Fixed 2026-11-13 | snake_case requests; `ZarinpalEnvelope` parses object or empty-array members; begin succeeds only with code 100; verify handles 100/101 and ref_id; contract tests with recorded responses. Not tested against the live gateway. |
| INFRA-01 | One bad row aborted MinutelySmsSenderWorker's batch every minute for all tenants | ✅ Fixed 2026-11-13 | Per-row scope and try/catch; FailCount/LastError with cancellation after 5 attempts; deleted template → cancelled; Invoice `Include(Family)`; null-safe PhotoTopic. **Deploy:** migration `20261113072630_NotificationScheduleFailCount`. |
| PERSIST-06 | `usp_FamilyChild_LunarCalendar` used DAY()/MONTH() on Shamsi strings and dropped single-parent families | ✅ Fixed 2026-11-13 | Migration `FixLunarCalendarShamsiParts` (CREATE OR ALTER): positional Shamsi parts, LEFT JOIN parents, corrected window logic. Reproduced Msg 241 before the fix. **Deploy:** migration. More events appear for single-parent families. |
| PERSIST-05 | Business keys had no unique constraints | ✅ Fixed 2026-11-13 | Unique indexes on Tenant.ApiKey, ShortUrl.Token, Setting(TenantId, Key) and live User(TenantId, UserName); unique violations become `Conflict`. **Deploy:** run `Scripts/PERSIST-05_find_duplicate_business_keys.sql` first — migration `20261113072038_UniqueBusinessKeys` stops with error 5005x if duplicates exist. |
| PERSIST-02 / APP-305 | Duplicate invoice numbers (soft-deleted ignored, race, system scope) | ✅ Fixed 2026-11-13 | `InvoiceNumbering` runs under a per-tenant lock in the create transaction and includes soft-deleted invoices; the interceptor is removed. **Deploy:** migration `20261113071806_UniqueInvoiceNumberPerTenant` renumbers existing duplicates (soft-deleted/later rows move above the max) and adds unique `(TenantId, InvoiceNumber)`. |
| APP-403 | DeleteItem checked usage for 5 categories only, so soft-deleting a used item hid the dependent rows | ✅ Fixed 2026-11-13 | Model-driven `IEntityUsageChecker` (every FK to Item) → Conflict; overrides removed and own templates deactivated with the item. Behaviour change: in-use items can no longer be deleted. |
| APP-400 | Deposit-link notification ignored send/save results and scheduled auto-cancel for unreached customers | ✅ Fixed 2026-11-13 | One transaction plus a per-schedule lock; all sends failed → failure and rollback; reminders and expiries only for reached recipients; reminder reuses the sent link; final save checked. Behaviour change: failures now return `success:false`. |
| APP-306 | Parallel payment sessions could pay the same debt twice | ✅ Fixed 2026-11-13 | Per-family app lock around check + begin; an open session blocks a new one for 3 min; the customer flow re-reads the debt under the lock; verify logs a possible double payment (still credits). Behaviour change: second click/tab gets "payment in progress". |
| APP-304 | Changing an invoice's family left its ledger rows on the old family | ✅ Fixed 2026-11-13 | `Invoice.ChangeFamily` moves the price and discount rows; refused (Conflict) when real payments are linked; NotFound instead of SingleAsync. Behaviour change: such family changes are refused. |
| APP-303 | UpdateInvoice/UpdateCost validators targeted the Create type (update unvalidated, create validated twice); client-controlled SumPrice | ✅ Fixed 2026-11-13 | Validators target the exact type via `Include(create)` plus Id; manual registration removed; SumPrice is always computed from the items, and an empty item list is Invalid. Breaking change (minor): invalid Invoice/Update payloads now fail validation. |
| APP-302 | Toman tenants: Zarinpal verify amount ≠ begin amount; IsToman never saved | ✅ Fixed 2026-11-13 | `OnlinePayment.IsToman` set in the constructor; `GatewayAmountRial()` used for begin and verify. **Deploy:** data migration `BackfillOnlinePaymentIsToman` (IsToman from PriceUnit). Zarinpal Toman payments stuck unverified before this fix may need manual reconciliation. |
| APP-206 | UpdateFamilyWithDetails could overwrite or delete any Person by id; crashed on null parents/children | ✅ Fixed 2026-11-13 | The family is loaded first (NotFound); parent ids must be the family's own (Invalid); one SaveChanges; null-safe children and validator. Behaviour change: clearing a parent unlinks it instead of deleting the Person. |
| SEC-S02 | Public API rate limit could be bypassed by rotating `x-api-key` | ✅ Fixed 2026-12-19 | Address budget before tenant resolution, studio budget after it (`PublicTenantRateLimitAttribute`); options `RateLimiting:PublicApi`; tests over real HTTP |
| APP-205 | Duplicate-mobile protection broken on family update, racy on create, online booking crashed on duplicates | ✅ Fixed 2026-11-13 | Canonical mobiles (Persian digits, +98, 0098); a per-mobile app lock and the "used by another family" check on create, update and online booking; deterministic lookup. No unique index, because persons outlive deleted families. Behaviour change: `IsValidMobile` is strict, so SMS skips non-canonical stored numbers. |
| APP-203 | Zero/negative durations and unparseable times skipped the overlap check | ✅ Fixed 2026-11-13 | `ScheduleTimeRules` with strict time parsing and fits-in-day; validators for Create, the new Update, and CreateApointment (past date, durations); the handlers reject an unparseable time; CreateApointment applies the tenant work hours. Behaviour change: malformed bookings are refused. |
| APP-200 | Restoring a cancelled schedule bypassed the booking lock and sent a cancel SMS | ✅ Fixed 2026-11-13 | Restore runs under `ScheduleBookingLock` with the slot and family overlap checks (`Conflict`), clears the cancel fields, and re-creates the reminder without an SMS. The cancel event fires only on a real cancel. Behaviour change: a restore into a rebooked slot is refused. |
| APP-106 | Project status state machine inconsistent (FailedProject / ChangeProjectStatus) | ✅ Fixed 2026-11-13 | Domain methods `Project.MarkFailed/ReopenFromFailed/ChangeStatus`; un-fail goes to the first active non-failed status; ChangeStatus refuses FailedFinished and inactive statuses; SingleAsync 500s are now NotFound/Invalid. Behaviour change: ChangeStatus to the failed column returns a validation message. |
| APP-104 | Schedule→project linking had no lock and no ownership/state checks | ✅ Fixed 2026-11-13 | Per-tenant, per-day app lock shared by CreateProject and CreateProjectsForDaySchedules; re-check under the lock (already linked → Conflict, cancelled or other family → Invalid). Not breaking: new failure responses only. |

## Testing
`tests/Studio.UnitTests` (xUnit, new): password hasher (incl. legacy plaintext), origin normalization, CORS policy decisions, `Result`/`ErrorType` invariants + JSON shape, HTTP status mapping filter. `dotnet test Studio.sln` → 65 passed (adds project-type SMS validator tests, tenant query-filter, tenant write-integrity and opt-in booking-lock integration tests; set `STUDIO_INTEGRATION_DB` to run the latter against SQL Server).

## Frontend compatibility (`../frontend`, uncommitted)
Goal: keep today's behaviour with `ApiResponses:MapFailuresToHttpStatusCodes=false`, and work unchanged once it is set to `true`.
- `MasPage.Master` (`ajaxAuthCall`, used by ~270 call sites): a 4xx carrying the Result envelope is resolved and passed to the success callback (existing `if (!res.success)` logic works); 401 and non-envelope 403 still log out; `logout()` idempotent; page guard rejects expired JWTs (`isJwtExpired`); `ajaxCallErrorLog` shows server `message`/`errors`/`title` instead of a generic toast. New helpers `isResultEnvelope`, `getApiErrorMessage`.
- `Login.aspx`: envelope 4xx shows the server message; stale tokens no longer auto-login. `CustomerLogin.aspx`: `alert(responseText)` → toast with server message. `CustomerPanel.aspx`: fetch calls accept envelope 4xx, 401 ends the session, expired tokens detected. `ManageTenants.aspx`/`NewTenant.aspx`: envelope-aware. Upload helpers (`DesignerProcessAlbum/Photo`, `AddEditProject_Old`) and `r.aspx`/`ProjectRules.aspx`: prefer `responseJSON.message`.
- `Personnel.aspx`: password field left empty on edit (= keep current), placeholder explains it.
- `App_Code/MyHttpClient.cs`: non-2xx envelope bodies are deserialized so server messages survive (C# 6 compatible).
- Verified: inline scripts of all edited pages pass `node --check` (edited blocks). Not exercised in a browser.
- **Before enabling the flag**: remaining raw callers that ignore bodies on error (~30 fixed-message `.fail()` handlers, e.g. `tracking-modals.js`) will show their generic message instead of the server's — functional, but less informative. React scaffold (`react-app/`) is not production and was not changed.
- `BasicData.aspx` (project-type SMS modal from `c86490c`): demo `SmsTemplatesAdapter` (localStorage) and offline modal-close hack replaced by an API adapter (`GetProjectTypeTemplates` / `SaveProjectTypeTemplates`). The adapter maps modal types ↔ backend keys and `{{CustomerTitle}}`-style tokens ↔ backend placeholders (`{{عنوان خانواده}}`, `{{تاریخ نوبت}}`, …), so stored texts are what the senders replace. `showProjectTypeMessages()` (was commented out → ReferenceError) now feeds the real project types to the modal. `{{Description}}` keyword removed (no backend sender supports it).

---

## Audit Reconciliation — `ARCHITECTURE_AND_CODE_AUDIT.md` (10 Critical / 10 Major / 8 Minor)

Status per original audit item. "Done" = fully addressed in code and verified by build + tests (and runtime/integration checks where noted above).

| Audit ID | Title | Status | Where / How |
|---|---|---|---|
| CRIT-01 | Global query filters use stale tenant id | **Done** | Instance-member filters, single model (`StudioDbContext.QueryFilters.cs`); tests |
| CRIT-02 | Interceptors lack tenant validation | **Done** | `TenantIntegrityInterceptor`; tests |
| CRIT-03 | Tenant resolution null / leaky errors | **Done** | Generic 403 ProblemDetails, audit logging, negative cache, tenant-bound tokens |
| CRIT-04 | JWT expiry hardcoded 1 year | **Done** | `JwtOptions.ExpiryMinutes`, UTC, `TimeProvider` (refresh tokens: not in scope) |
| CRIT-05 | Hardcoded backdoor credentials | **Done** | Removed; backdoor-shaped tokens now rejected (SEC-NEW-03) |
| CRIT-06 | Schedule creation race (double booking) | **Done** | `sp_getapplock` booking lock in create / reschedule / online booking; integration test |
| CRIT-07 | Multiple SaveChanges without transaction | **Done** | `ExecuteInTransactionAsync`; explicit transactions in booking handlers |
| CRIT-08 | Connection lifecycle / sync-over-async | **Done** | `DbConnection` + `await using`, async middleware, no blocking calls left |
| CRIT-09 | CurrentUserService creates DbContext scope | **Done** | Claims only + Dapper fallback; one-query session validation |
| CRIT-10 | No password hashing | **Done** | PBKDF2 (`IPasswordHasher`), rehash-on-login, column widened; tests |
| MAJ-01 | UoW exposes DbSets (no repositories) | **Pending** (partial) | First slice: booking rules centralized (`ScheduleAvailability`); full repository-per-aggregate migration deferred |
| MAJ-02 | Domain events before commit | **Pending** (partial; Schedule correction 2026-11-27) | Corrected ownership: all seven appointment/deposit template keys belong to Schedule and resolve overrides exclusively by Schedule.PhotoTopicId, never Project.ProjectProjectTypes. Removed the erroneous Project command hooks/ProjectTime coordinator. Schedule create/update/cancel/deposit transitions stage queue work atomically; deposit payment links are queued, not sent inside the link transaction. New expiry jobs require actual successful link delivery for their recipient/operation. Kept generic OperationId and its applied migration `20261126211517_ProjectAppointmentNotificationOperation` unchanged (user reports applied in development); no schema rollback or HTTP contract change. Mis-scoped ProjectTime queue rows are held/logged, not guessed or rewritten; no live DB inspected or changed. Beneficiary/payment-receipt events and general outbox remain out of scope; existing at-most-once log-before-send crash window can lose SMS. Validation: Release solution build passed (0 errors); 60 focused tests and 416 non-integration tests passed with fake SMS/transaction doubles; `git diff --check` clean. Required normal Debug build was attempted but blocked by Visual Studio/IIS Express DLL locks (MSB3021/MSB3027); no processes stopped. SQL integration/live queue inspection not run. **2026-12-03 Project staff SMS:** removed `CreateOrUpdateProjectEvent`(+handler) — it queued `ProjectTime` reminder rows the worker holds forever, with `EntityId=0` on update (time id never set), and re-queued the assignment SMS on every edit (`IsChanged/IsBeneficiariesChanged=true` TODOs), after commit and outside the transaction. New `Features/Projects/Notifications/ProjectNotifications` stages queue rows inside the Create/CreateForDay/Update transactions (reconciled from the saved state: one reminder per staffed upcoming time, cancel on remove/move, no re-send of a delivered date; assignment SMS only when the active roster changes). Staged rows carry `OperationId`; `MinutelySmsSenderWorker` delivers `ProjectTime` rows only with an `OperationId` (legacy rows stay held) via shared `ProjectTimeBeneficiaries`, also used by the queue preview. `FailedProjectEventHandler` hardened (explicit projection — `Include` inside `Select` never loaded `Users`; no throw on missing template; valid-mobile/active-user filter; per-user failure isolation). 7 new unit tests; 443 non-integration tests pass. **2026-12-04 Appointment SMS rules:** after-booking only for upcoming bookings without a required deposit (was: only when a deposit WAS required); reminder never for a past appointment; confirmed = first deposit arrives (in person/online/cheque, also when optional; `SameValues` now includes deposit-paid); time-changed on date/time change. `DepositPaymentReminder`/`DepositPaymentExpired` are text-only (always on, recipients from the payment popup) and are the popup defaults (`GetFamilyNotification` gained optional `scheduleId` → photo-topic text; `GetProjectTypeTemplates` DTO gained `IsTextOnly`). `SchedulePayUrl` removed from BasicData/per-topic customization and its unused `GET NotificationTemplate/GetPaymentLinkTemp` endpoint deleted (**contract change**); the template row stays as the internal queue marker of link SMS rows because (OperationId, template) must differ from the reminder row. Deposit reminder/cancel texts now get appointment date/time/topic filled. Tenant seed gained the two deposit templates. 445 non-integration tests pass. **2026-12-04 (breaking, DB):** appointment messages no longer use the global NotificationTemplate table. NotificationSchedule gained TemplateKey (TemplateId nullable for Schedule rows; migration ScheduleMessagesByTopicKey converts existing rows, SchedulePayUrl -> DepositPaymentLink); text/recipients/on-off come only from the photo topic (ProjectTypeNotificationTemplate) or the code defaults in ScheduleMessageCatalog. |
| MAJ-03 | SetTenantIdInterceptor overwrites TenantId | **Done** | Replaced by `TenantIntegrityInterceptor` |
| MAJ-04 | Per-tenant model cache | **Done** | `TenantModelCacheKeyFactory` removed |
| MAJ-05 | GetAllProjectsWithDetail N+1 / projection | **Done** | Verified the projection and `lastactivity` sort are single server-side queries (correlated subquery, not per-row round-trips); added covering index `IX_ProjectLog_ProjectId_CreationTime` (migration `ProjectLogLastActivityIndex`). The `GroupBy(...).First()` name projections translate on EF Core 8 and were left as-is |
| MAJ-06 | ProjectTimeBuilder zero ids | **Done** | Real tenant id passed (guarded); `projectId: 0` on create documented as EF relationship fix-up through navigations (children likewise) |
| MAJ-07 | CreateProject missing transaction | **Done** | `ExecuteInTransactionAsync` |
| MAJ-08 | `DateTime.Now` in interceptors | **Pending** (deferred by owner) | Needs a data-migration decision (existing rows are local time) |
| MAJ-09 | Inconsistent error handling | **Done** | `ErrorType` + single HTTP mapping + global `IExceptionHandler`; frontend ready for the status flag |
| MAJ-10 | Tenant resolution trusts spoofable headers | **Done** | `TenantId` claim bound to the resolved tenant; random API keys for new tenants |
| MIN-01 | Commented-out / dead code | **Done** | Audited spots removed (`AddGlobalFilters` overload, Program.cs, `Skip` in project list) + obsolete `ProjectTypeId` remnants on `NotificationTemplate` |
| MIN-02 | Hardcoded "---" placeholders | **Pending** (deferred) | The frontend uses the value in logic (`item.designer != "---"`, `item.date.split('/')`, `localeCompare`) on 4 pages; switching to `null` needs a coordinated, browser-tested frontend change |
| MIN-03 | `Console.WriteLine` logging | **Done** | `ILogger` in `StudioUnitOfWork`; no raw EF/SQL messages to clients |
| MIN-04 | Duplicate reservation-check logic | **Done** | `Features/Schedules/ScheduleAvailability` used by create / reschedule / online booking; reschedule now also enforces the family-overlap rule it was missing; tests |
| MIN-05 | Repeated `PersianDate` construction | **Pending** (won't fix for now) | Constructed once per request in each handler — no measurable cost; a static cache would add shared mutable state for no gain |
| MIN-06 | Missing CancellationToken propagation | **Done** | Audited spots fixed; all EF async calls now pass the token; remaining synchronous EF calls in async handlers made async (`CreateTenant`, `UpdateFamilyWithDetails`, `StepHelper`, `CreateSubItems`, notification-schedule list) |
| MIN-07 | Magic AdminId / role checks | **Done** | No authorization decision uses `SeedConstants.AdminId` any more (backdoor + middleware bypass removed); remaining uses are seed data / audit fallback. Permission denial now `Result.Forbidden` |
| MIN-08 | Inconsistent navigation naming | **Pending** (deferred) | Renaming navigations touches many queries and can change shadow FK names (migration risk) for cosmetic gain |

Additional fixes made during reconciliation (not separate audit items): `CreateSubItems` modified `item.SubItems` while enumerating it (would throw "Collection was modified"); `StepHelper` issued one blocking permission query per step (now one query).

---

## Final Summary Report

### Fixed (22 of 28)
- **Critical (10/10):** CRIT-01, CRIT-02, CRIT-03, CRIT-04, CRIT-05, CRIT-06, CRIT-07, CRIT-08, CRIT-09, CRIT-10
- **Major (7/10):** MAJ-03, MAJ-04, MAJ-05, MAJ-06, MAJ-07, MAJ-09, MAJ-10
- **Minor (5/8):** MIN-01, MIN-03, MIN-04, MIN-06, MIN-07
- Plus findings outside the audit: ARCH-01…04 (error handling, startup/CORS/security headers, typed options, .NET 8 LTS package alignment), SEC-NEW-01…03 (derivable tenant API keys, plaintext passwords returned by `GetUser`, backdoor-token bypass), BUG-NEW-01/02 (OTP validator 500, appointment SMS never sent), plus the two reconciliation bugs above.

### Pending (6 of 28)
- **MAJ-01** — repositories per aggregate (partial: booking rules centralized). Incremental refactor; next slice `IScheduleRepository`.
- **MAJ-02** — transactional outbox (partial: events dispatched after commit).
- **MAJ-08** — UTC timestamps (deferred by owner decision; needs data migration plan).
- **MIN-02** — `"---"` → `null` (needs coordinated frontend change on 4 pages).
- **MIN-05** — `PersianDate` caching (declined: no measurable benefit).
- **MIN-08** — navigation property renames (deferred: migration risk, cosmetic).

### Still required from the owner before deploying
OPS-NEW-01 (upload excluded DLLs once), OPS-NEW-02 (enable migrations on the server — 3 new from this work: `WidenUserPasswordForHashing`, `ProjectTypeNotificationTemplate`, `ProjectLogLastActivityIndex`, plus any older ones not yet applied there), configure `Platform:Admins` (OPS-NEW-03), rotate the production JWT secret and existing tenant API keys.

Verification at end of session: `dotnet build` 0 warnings / 0 errors · `dotnet test` 72/72 · `has-pending-model-changes`: none · `dotnet list package --vulnerable`: clean.


## Release notes feature (2026-12-07, changed 2026-12-08)
Endpoints `ReleaseNote/{Published,Manage,Create,Item,SetStatus}`; platform-wide `base.ReleaseNote` / `base.ReleaseNoteItem` tables.
Publishing and tenant management (`Tenant/{Create,GetTenants,GetById,Update}`) require a configured platform account (OPS-NEW-03).
**Breaking (2026-12-08):** commit-based generation removed (`Watermark`, `Ingest`, `Merge` endpoints, CI key, migration
`ManualReleaseNotes` drops `ReleaseNoteBatch` and `SourceCommits`); items are written by hand.

## Project time duration (2026-12-08)
**Breaking:** `projectTimes[].rentalCost` and `projectTimes[].photos[].duration` removed; `projectTimes[].duration` (minutes, optional)
added. Migration `MoveDurationToProjectTime` moves photo durations to `ProjectTime`, fills empty ones from the project appointment and
drops the location rental cost columns. Deploy backend and frontend together.

## Project list performance (2026-12-08, ManageProject.aspx)
`Project/GetAllProjectsWithDetail`: page ids are selected first, then one flat query per child collection (same response shape);
new optional `skip` (additive). Migration `ProjectListPerformanceIndexes` adds `Project(TenantId, StatusId, CreationTime)`,
`Transaction(TenantId, FamilyId)` and `ProjectLog(TenantId, ProjectId, CreationTime)`. Deploy the backend before or with the frontend.
Fixed the same day: `startDate`/`endDate` filter by project time date (were ignored; invalid input now returns a validation failure); new
optional `missingAssignment=photo|video|album` (the page filtered this client-side and matched nothing); projects of a deleted creator are
listed again. Test: `Integration/ProjectListIntegrationTests`.


## Settings.aspx: booking method, minimum photo count, project time layout (2026-12-08)
Additive. `Setting/StudioSettings` gained `appointment.showMinimumPhotoCount`, `appointment.defaultBookingMethodId`,
`projectRegistration.{teamRoleOrder, visibleTimeSections}` and `bookingMethods` (left out of a save = unchanged);
`Setting/FormDefaults` returns the same values for all staff. `Schedule/Create|Update` accept `bookingMethodId` and
`minimumPhotoCount` (1-50; on update a missing property keeps the stored value, `null` clears it); `Dashboard/DaySchedules`
returns both. Migration `BookingMethodAndMinimumPhotoCount`: two `Schedule` columns, item category 190 «طریقه نوبت‌گیری»
(editable in BasicData) with three starting items per tenant. Deploy the backend first.
Added the same day for `Dashboard.aspx` (additive, no migration): `Project/GetAppointmentProjectOptions`,
`Project/AttachScheduleToProject`, `Project/CreateGroupedProjectsForDaySchedules` — see `TaskList.md` DASH-PRJ-01.
`Dashboard/DaySchedules?includeCanceled=true` added the same day (additive `canceledSchedules`; `days` stays active-only).

## Preparation boards performance (2026-12-09, photo / video / album)
`ProjectWorker/GetAllProjectsWithDetailFor{Designer,AlbumDesigner,Editor}` (additive): optional `takePerStep`, `stepId`, `sortBy`
(newest|oldest|code) and `stepTotal` on every row; without them every project is returned as before. Ids are picked from a narrow
query first, details load with flat queries; no migration. Also fixed: search by project code returned nothing, and projects whose
creator was deleted were not listed. LocalDB, 4000 projects: 349 ms / 1.9 MB before, 36 ms / 47 KB with `takePerStep=50`. Showing all 2000
rows of one step with the plans cached by the paged load: 304 ms.

## Customer profile, phase 1 (2026-12-13)
Additive API: `GET CustomerProfile/Get?familyId=` and `GET CustomerProfile/Section?familyId&section&pageIndex&pageSize&q&type&from&to`
(read-only; Admin always, Secretary with page 40, others 403), and a new field `canViewCustomerProfile` on the rows of
`Family/GetFamilies`, `Project/GetAllProjectsWithDetail`, `Invoice/GetInvoices` and `Track/ManageGrid`.
Migrations `CustomerProfilePage` (page 40; grants it to existing secretaries) and its release note. Assigning a new Secretary role
also grants the page. No branch restriction (there is no branch entity). Integration test: `CustomerProfileIntegrationTests`.

## Execution team V2, phase 1 (2026-12-13)

TEAM-ROLES-V2 — see `TaskList.md` (TR-V2-*). Additive schema (`ExecutionTeamV1`) and release note. `ChangeProjectStatus` now runs in a
transaction under a per-project lock. Verified: build 0 errors, unit tests, end-to-end integration test on a throw-away LocalDB.
Not verified: browser, real data.

## Staff password rules (2026-12-14, SEC-A08)
**Contract change.** `Authentication/ChangePassword` accepts `currentPassword`; it becomes mandatory when `Authentication:Passwords:RequireCurrentPassword=true` (default `false`), and `User/Update` then refuses a password for the caller's own account. Rollout: deploy backend and frontend in any order, then turn the switch on. `User/Create`, `User/Update`, `Tenant/SetUserPassword` and `ChangePassword` now refuse new passwords under 8 characters, common ones and the user name (`success:false` with a message); existing passwords still sign in.

## Staff login guessing protection (2026-12-14, AUTH 0-3)
**Contract change (additive).** `Authentication/Login` accepts `captchaId` and `captchaCode`; a refused login can carry `data.captchaRequired=true`. New audit outcome `Throttled`. Counter per (tenant, user name), existing or not (`base.LoginThrottle`, migration `LoginThrottle`): captcha after 5 failures, 15-minute pause after 10, forgotten after 24 h. Settings `Authentication:LoginThrottle` with `Enforce=false` by default: **turn it on only after the new `Login.aspx` is deployed, after `base.LoginThrottle` exists (without the table every login fails); restart the API after changing either switch.** Platform admin accounts are counted too (no studio audit row).

## Staff sessions (2026-12-14, AUTH 1)
Behind `Authentication:Sessions:Enabled` (default **false**). On: 15-minute access token with claim `sid`, rotating refresh token
(only hashes stored), idle limit 8 h, end after 12 h or 7 days with "remember me", staff tokens without `sid` refused. Migration
`UserSessions` (`base.UserSession`, `base.LoginTicket`) and release note `ReleaseNotes_20261214_StaffSessions`. Customer and platform
tokens are unchanged. A `sid` token is checked against its session whether the flag is on or off.

**Contract changes (all additive).** `Authentication/Login` accepts `rememberMe`; its `data` carries `refreshToken`,
`refreshExpiresInSeconds`, `loginTicket` (null while off). New: `Authentication/SelectRole`; `Session/{Options,Refresh,Logout}`
(anonymous) and `Session/{SwitchRole,List,Revoke,RevokeAll}`. `ChangePassword` is unchanged; it now ends the user's **other**
sessions. A password set by `User/Update`, `Tenant` user-password or SMS recovery, and deactivation, end the sessions too.
While the flag is off none of this touches the session tables (`StageRevokeAllAsync` does nothing), so password changes do not
depend on the migration; sessions left from an earlier "on" period are not revoked by a change made while off.
Deploy order: backend with the flag off, then frontend, then turn the flag on (every staff member signs in once more). A multi-role
second `Login` with password + `selectedRole` still works.
Not done: cleanup of old session / ticket rows (phase 5); UI for the session list and role switch (phase 4).
Verified: build 0 errors, 808 tests, store integration tests on a throw-away LocalDB, HTTP run with the flag on and off.

## Two-factor staff sign-in (2026-12-14, AUTH 2)
Behind `Authentication:TwoFactor:Enabled` (default **false**; startup fails if on without `Authentication:Sessions:Enabled`).
**Optional for everybody since 2026-12-27** (owner's decision): the rule below for Admins, with its sign-in reminder, applies only
where `Authentication:TwoFactor:MandatoryForAdmin` is true (default **false**). API shapes are unchanged.
TOTP (`Otp.NET`), 10 single-use backup codes, mandatory for Admin after 14 days (setup is then forced during sign-in),
optional for others, "remember this device" 30 days (off by default, ends with a password change, reset or "sign out
everywhere"). 5 codes per login ticket and a per-user pause after 10, independent of `LoginThrottle:Enforce`.
- Migration `TwoFactorAuth`: `UserTwoFactor`, `UserRecoveryCode`, `TrustedDevice`, `DataProtectionKeys`, two columns on
  `LoginTicket`. **Never purge `base.DataProtectionKeys`** (AUTH 5 cleanup): the TOTP secrets become unreadable.
  The keys sit in the same database as the secrets, unencrypted at rest, so a database copy exposes the secrets.
- New packages: `Otp.NET`, `QRCoder`, `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`.
- API contract (additive): `Login` accepts `twoFactor`, `deviceToken` and may answer `twoFactorRequired`,
  `twoFactorSetupRequired`, `loginTicket`, `twoFactorGraceDaysLeft`; `Session/Options` adds `twoFactor`.
  New: `Authentication/VerifyTwoFactor|SetupTwoFactorByTicket|ConfirmTwoFactorByTicket` (anonymous, ticket),
  `TwoFactor/Status|Setup|Confirm|Disable|RegenerateRecoveryCodes|Reset`, `Tenant/ResetUserTwoFactor` (platform).
  A page that does not send `twoFactor: true` is told to reload when a code is needed; it never gets a token-less success.
- New login audit outcomes: `SecondFactorRequired` (neutral), `WrongSecondFactor` (failure).
- Rollout: backend → frontend → flag. Sessions already open when the flag is turned on stay until they end.
- Not covered: platform admin and customer sign-in; audit rows for enable / disable / reset (AUTH 5).

## Password recovery and lifecycle (2026-12-15, AUTH 3)
Behind `Authentication:Passwords:LifecycleEnabled` (default **false**; not added to `appsettings.json`). Migrations
`PasswordLifecycle` (`base.Person.MustChangePassword`, database default 0; clear-text passwords are marked) and release note
`ReleaseNotes_20261215_PasswordRecovery`. The mark is **recorded** with the flag off (password given by `User/Create`,
`User/Update` of another user, `Tenant/SetUserPassword`, new tenant's Admin, temporary recovery password) and cleared when the
person chooses a password; the flag only enforces it.
- Recovery, flag on: `Authentication/ResetPasswordByOTP` takes `newPassword`, saves it, ends all sessions, clears the login pause
  and sends nothing. A refused password does not burn the code. Flag off: unchanged (temporary password by SMS).
- Sign-in, flag on: a marked password gets no token or ticket until `Login` is sent again with `newPassword`; the second factor
  is asked for after the change.
- **Contract changes (all additive).** `Login` accepts `passwordChange`, `newPassword` and may answer `passwordChangeRequired`;
  `ResetPasswordByOTP` accepts `newPassword`; `Session/Options` adds `passwordRecovery`; new platform endpoint
  `Tenant/GetLegacyPasswords`; new login audit outcome `PasswordChangeRequired` (neutral).
- Rollout: backend → frontend → flag. With the flag on, a cached old `Login.aspx` is told to reload, only for a marked user's
  sign-in and for recovery. Sessions already open when the flag is turned on stay until they end.
- **Remaining:** the clear-text path of `Pbkdf2PasswordHasher` is still there; removing it would lock out anyone who has not
  signed in since hashing. Remove it once `Tenant/GetLegacyPasswords` is empty on every server.
- **Remaining:** the temporary-password branch of `ResetPasswordByOTP` (and `TemporaryPassword`) goes once the flag is on
  everywhere.
- **Known limitation:** the forced change comes before the second factor. Someone who knows the marked password of an enrolled
  user can replace it (ending that user's sessions and trusted devices) without a code. They still get no token; the user gets
  back in through SMS recovery. Closing it means moving the change behind `VerifyTwoFactor`.
- Publish the two release notes only after the flag is on. `Tenant/GetLegacyPasswords` has not run against SQL Server.
- Verified: build 0 errors, 846 unit tests, 35 of 42 integration tests on a throw-away LocalDB (the other 7 need business data the
  empty database lacks), headless Edge with the flag on and off. Not verified: real SMS, real data.

## Account UI (2026-12-15, AUTH 4)
Behind `Authentication:AccountUi:Enabled` (default **false**; not added to `appsettings.json`). No schema change; release note
migration `ReleaseNotes_20261215_AccountSecurity`.
- **Contract changes (all additive).** `Session/Options` adds `accountUi` and `idleMinutes`. New staff-only endpoints
  `GET Session/Roles` (the caller's active roles; needs sessions) and `GET Session/RecentSignIns` (the caller's own last 10
  password sign-ins and refused attempts). Both answer `success:false` while the flag is off.
- `Login`, `SelectRole` and `ChangePassword` are unchanged, so either deploy order works. Rollout: backend, frontend, flag.
  Publish the release note only after the flag is on.
  **Superseded 2026-12-15:** the change-password popup was removed from the master page, so the security tab is now the only way
  staff change their own password. Ship that frontend only where `AccountUi:Enabled` is already on, and publish
  `ReleaseNotes_20261215_SecurityMenu` only then.
- Verified: build 0 errors, 851 unit tests, headless Edge against a local API on a throw-away LocalDB, flag on and off.

## Security events and cleanup (2026-12-15, AUTH 5)
Two switches, both default **false** and not added to `appsettings.json`: `Authentication:SecurityAudit:Enabled` and
`Authentication:Cleanup:Enabled`. Migrations `SecurityAuditEvents` (`base.LoginAuditLog.EventType`, `ActorUserId`, both
nullable) and release note `ReleaseNotes_20261215_SecurityEvents`. **The migration is needed with both flags off**: sign-in
logging and the login report use the new columns.
- Events are rows of `LoginAuditLog` with `Outcome = SecurityEvent` and `EventType` set: password changed (self), reset by SMS,
  set by Admin / platform; 2FA enabled / disabled / reset (Admin, platform) / backup codes regenerated; one session or all
  signed out (self, Admin); refresh token reuse; account paused (password or second-factor limit). One event per action: the
  sessions a password change ends are not listed again. Written after the action is saved, in an own scope; a failure is
  logged and never fails the action.
- Not recorded: ordinary sign-out, role switch, deactivation of an account, new user's first password, platform sign-in.
- The summary, charts and `Session/RecentSignIns` count `EventType IS NULL` only.
- **Contract changes (all additive).** `LoginAudit/Logs` takes `category` (`SignIns` default, `Security`, `All`) and
  `eventType`, returns `eventType` and `actorName`; `LoginAudit/Summary` returns `securityEventsAvailable`. `Login` and
  `ChangePassword` are unchanged, so either deploy order works.
- Cleanup (`AuthCleanupWorker`, 2 minutes after start, then every `IntervalHours` = 24): per tenant under an application lock,
  `DELETE TOP (BatchSize)`. Sessions 30 days after they ended, login tickets and trusted devices 30 days after expiry, throttle
  counters 30 days after the last attempt (never while paused), login audit rows (staff and customer) after 365 days. Periods:
  `Authentication:Cleanup:{SessionDays,LoginTicketDays,TrustedDeviceDays,LoginThrottleDays,AuditDays}`. Never touches
  `DataProtectionKeys`, `UserTwoFactor` or backup codes.
- Verified: build 0 errors; 859 of 866 tests with a throw-away LocalDB (the other 7 need business data the empty database
  lacks), incl. the cleanup SQL (two workers, held lock, batch size 1) and the event queries; HTTP and headless Edge against a
  local API with the flags on and off. Not verified: real data volume, a second server, stage / production.
- **Open:** the deployed `appsettings.json` already sets `Passwords:RequireCurrentPassword`, `LoginThrottle:Enforce`,
  `Sessions:Enabled` and `TwoFactor:Enabled` to `true` (`deploy.yml` uploads that file), so those switch on with the backend
  itself unless the server overrides them.
- **Known limitation:** with SecurityAudit on, the attempt that pauses an existing account does one extra database write that an
  unknown name does not: a small timing difference, once per pause, after captchas.
- **Open:** SMS on sign-in from a new device — proposal waiting for the owner's decision.

## Support impersonation (2026-12-17, `../IMPERSONATION_PLAN.md`)
- **Added:** `POST Tenant/StartImpersonation`, `POST Session/ExchangeImpersonation` (anonymous, single-use code),
  `POST Session/EndImpersonation`; migration `ImpersonationSupport`; flag `Authentication:Impersonation:Enabled` (default off);
  platform 2FA via `Platform:Admins[]:TotpSecret`. Every new controller action must be listed in
  `Api/Authorization/ImpersonationAccess.cs` (a unit test enforces it).
- **Contract (additive):** `Tenant/GetUsers` returns `userRoles`; `Authentication/Login` takes `platformCode` and may answer
  `platformCodeRequired`; `Session/Options` returns `impersonation`. A platform account with a `TotpSecret` cannot sign in from
  a `Login.aspx` without the code field: deploy the frontend before setting it.
- **Verified:** 935 unit tests, HTTP and headless browser against a temporary LocalDB. Not verified: real domains, a real
  authenticator app, stage.

## Customer error reports, phase 1 (2026-12-17, `../ERROR_REPORTING_PLAN.md`)
- **Added:** `SupportTicket/*` (`Config`, `Create` multipart; platform: `Manage`, `ManageGet`, `ManageAttachment`, `SetStatus`,
  `NotificationSetting`, `SaveNotificationSetting`, `TestNotification`); migrations `SupportTickets` and
  `ReleaseNotes_20261217_ErrorReports`; `SupportNoticeWorker` (Telegram or Eitaa, chosen on the admin page).
- **Config:** `SupportTickets:Enabled` (default off), `SupportTickets:Telegram:Token`, `SupportTickets:Eitaa:Token`
  (optional `:BaseUrl`, `SupportTickets:EnvironmentLabel`). Never commit real tokens.
- **Contract (additive):** every response carries `X-Trace-Id` (= `HttpContext.TraceIdentifier`), exposed by CORS. It is not the
  same value as the `traceId` inside ProblemDetails (that one is the W3C activity id).
- **Verified:** 960 unit tests; HTTP and headless Chrome against a temporary local database, with fake tokens and an
  unreachable address. **Not verified:** a real Telegram or Eitaa send, the Eitaayar address against its own documentation,
  reachability from the production server, Seq correlation, stage.

## Booking website code on the public demo (2026-12-22)
- **Contract (additive):** `POST api/site/otp/send` answers `data: { demoCode }`, null unless `Demo:Enabled`. In the demo the code is
  returned for the page to show and no SMS is sent, so any mobile can be "verified" there; captcha, limiter and daily cap stay.
- **Verified:** 1223 unit tests; website e2e against the mock. Not verified: the demo server.

## Customer error reports, phase 2 (2026-12-17, `../ERROR_REPORTING_PLAN.md`)
- **Added:** conversation on a report (`base.SupportTicketMessage`, migration `SupportTicketConversation`; release note
  `ReleaseNotes_20261217_ErrorReportReplies`). Staff: `SupportTicket/Mine`, `Get`, `Attachment`, `UnreadCount`, `Reply`, `MarkRead`;
  studio Admin: `StaffReports`, `StaffGet`; platform: `ManageReply` (public or internal note). Internal notes and platform account
  names never reach studio users. Support sessions can read, not reply or mark read.
- **Contract (additive):** `ManageGet` returns `messages`; `Manage` rows carry `awaitingSupport`. The status note is now shown to the
  studio, including notes written in phase 1. Optional `SupportTickets:RepliesPerUserPer10Minutes` (default 20).
- **Verified:** 961 unit tests; `SupportConversationIntegrationTests` on LocalDB; HTTP and headless Chrome against a temporary
  database. Not verified: stage, real domains, a real phone.

## Requests of the studio's own website (2026-12-24)
- **Added (contract, new endpoint):** `POST api/site/leads`, called by the server of the studio's website with the studio's `x-api-key`.
  It answers `{ success, message, data: { id } }`; `id` is the follow-up case. Body: `id` (Guid), `fullName` and `mobile` required;
  `referenceCode`, `kind`, `source`, `service`, `eventDate`, `city`, `message`, `createdAt` optional. 400 = bad data, 403 = key, 409 = no active
  staff member, 429 = limit.
- A request becomes a family (or uses the one with that mobile, unchanged) and a `Track` due today. Migration `SiteLeads` (one new table);
  release note `ReleaseNotes_20261224_WebsiteLeads`. «پیگیری‌های من» falls back to the mother's mobile.
- **Before use (SEC-NEW-01):** the studio needs a random key; the old `0_{domain}_0` keys are refused here (403, with a warning in the log).
- **Frontend:** `Follow.aspx` escapes what it shows (branch of the same name). Merge both together.
- **Verified:** 1263 unit tests; `SiteLeadIntegrationTests` on SQL Server 2022; all migrations on an empty database; the website's own sender
  against the running API. Not verified: stage, real data.
- **Seen, not changed:** `CreateApointmentHandler` saves a new customer's `Person` without `FirstName`/`LastName`, which are NOT NULL, so the
  old public booking looks unable to take a new mobile.

## Address of the booking website: `Tenant.BookingUrl` (2026-12-24)
- **Changed meaning:** `Tenant.WebsiteUrl` is the studio's own website now (any address, need not be unique). The booking website has its own
  field, `Tenant.BookingUrl`. What read `WebsiteUrl` for bookings reads `BookingUrl`: the studio of an `api/site` request, CORS, the return
  address of the deposit gateway, the activation checklist, the rule that no two studios share an address.
- **Contract:** `Tenant/Create` and `Tenant/Update` take `bookingUrl` (in `Update` null = unchanged, `-` or empty = none); `GetById` and the
  list return it. New `GET api/site/booking-address` with the studio's `x-api-key`: `{ success, data: { url } }`, `url` null when the module
  is off, the studio closed its booking website or no address is set. 403 = key, 429 = limit.
- **Migration `TenantBookingUrl`:** new nullable column; copies `WebsiteUrl` for studios with a `booking-website` row in `TenantFeature` (on or
  off). `WebsiteUrl` is not cleared, the platform admin corrects it by hand. A studio that gets the module later needs `BookingUrl` filled.
- **Frontend:** `NewTenant.aspx` and `ManageTenants.aspx`, branch of the same name. An old page sends no `bookingUrl` and changes nothing.
- **Verified:** unit tests; the migration, lookup, gateway return and endpoint on SQL Server 2022. Not verified: stage, real data.

## Birth date of a studio's owner (2026-12-26)
- `Tenant.BirthDate` (`date`, nullable, migration `TenantBirthDate`). API additions only: `birthDate` (Jalali `yyyy/MM/dd` or `null`) on
  `Tenant/Create`, `Tenant/Update`, `Tenant/GetById` and `Tenant/GetTenants`, all `PlatformAdmin`. On `Update`, `null` keeps it and an
  empty text removes it. Parsing and validation live in `TenantBirthDate`.
- No release note: only platform admins see it, not studio staff.

## Writes to basic data need the Basic Data page (2026-12-28)
- **Breaking for some users:** create, update and delete of `BasicData`, `Tag`, `TagGroup`, `ProjectStatus` and the text saves of
  `NotificationTemplate` answer 403 unless the user is an admin or their role has the page `BasicData` (`[RequirePage(Pages.BasicData)]`).
  Before, any signed-in admin or secretary could call them. Reads are unchanged, so forms still fill their lists.
- **Contract:** `BasicData/Create` takes an optional `appendLast`: the server puts the item at the end of its list. Default = as before.
- A non-admin who creates a project type gets view permission for it for their own role; otherwise their lists would hide it.
- `CreateItemHandler` runs in `ExecuteInTransactionAsync` and no longer returns exception text.
- **Frontend:** quick-add window, branch of the same name. Deploy this side first or together.
- **Verified:** unit tests; `BasicDataAccessIntegrationTests` on SQL Server 2022. Not verified: stage, real data.

## Greeting SMS: wedding anniversary, "days before", three fixes (2026-12-28)
- New yearly template `WeddingAnniversary` (`Family.MarriageDate`), off by default, added to every studio by migration `WeddingAnniversarySms`.
- `SendDaysToEvent` now moves the sending day of the child (`Mahgard_*`) and wedding messages: 0 to 10, checked in `NotificationTemplate/Update`;
  it was seeded as 10 but never read. **Behaviour change:** set to 5 for every studio (product decision). The parents' birthdays stay on the day.
- `Application/Features/Families/Occasions`: `OccasionRules` (Jalali dates), `OccasionSmsPlanner`, `OccasionSmsDelivery`; the worker only schedules.
  A message is due from "lead" days before until the day itself, so nothing is skipped when the number changes or a day is missed.
  `Notification.OccasionKey` allows one SMS per person and occasion.
- Fixed: child, father and mother names were sent as raw placeholders; parents' birthdays were compared by Gregorian day; any child greeting in
  the last 20 days blocked the siblings. `usp_FamilyChild_LunarCalendar` no longer feeds SMS, only `Family/GetEvents`.
- **Contract:** `NotificationTemplate/Get` adds `maxSendDaysToEvent` (null = no limit).
- **Verified:** unit tests; `OccasionSmsIntegrationTests` and the migration on SQL Server 2022. Not verified: stage, a real SMS.

## Default customer tags for job and education (2026-12-28)
- Four customer tag groups («شغل خانم», «شغل آقا», «تحصیلات خانم», «تحصیلات آقا»): new studios from `TenantCreatedSeedData.GetTagGroups`,
  existing studios from the data migration `DefaultCustomerTags`, only where the studio has no `TagGroup` row at all. Deleted rows count,
  so a studio that removed its tags gets nothing. `Down` is empty on purpose.
- **Contract, additions only:** `groupTitle` on the tags of `CustomerProfile/Get`, `CustomerBalance/Search` and the family info of the
  tracking modal, because two groups hold the same titles («مهندس»). The profile's family section writes «group: tag» itself.
- **Verified:** unit tests; the migration on SQL Server 2022 with a studio without groups, one with a group and one with a deleted group;
  `CreateTenant` and `CustomerProfile` integration tests. Not verified: stage, real data.

## FAQ in the panel and questions to support (2026-12-29)
- Tables `FaqCategory`, `FaqItem` (platform-wide, no tenant filter, like `HelpPage`). Migration `Faq` writes the first 10 categories and 77
  questions from `Persistence/Seed/FaqSeed`, which is frozen with it: live texts are edited on `Panels/Admin/FaqAdmin.aspx`, per environment.
- `FaqController`: staff `GET List`, `GET Search?q=`, `POST Ask`; platform admin `Manage`, `SaveItem`, `DeleteItem`, `ReorderItems`,
  `SaveCategory`, `DeleteCategory`, `ReorderCategories`. A link is a page of the panel root only (`FaqRules.IsPageUrl`).
- A question to support is a `SupportTicket` with `Kind = Question` (code `Q-<id>`): same switch (`SupportTickets:Enabled`), quota, notice
  channel, conversation and unread badge as an error report. It waits (`AwaitingSupport`) from the start. `SaveItem` with `ticketId` links the new
  entry to it and, with `replyToAsker`, sends the answer once (`replyRequestId`).
- `PersianSearch` (pure, in memory) ranks by meaningful words: stop words, everyday synonyms, endings, one-letter slips. Also used by `Help/Search`,
  which matched the literal phrase only and found nothing for a normal question.
- **Contract, additions only:** `SupportTicket/Manage` takes `kind` and `awaitingSupport`; its rows, `ManageGet`, `Mine` and `Get` return `kind`,
  `awaitingSupport` (and `faqItemId`, `readFaqItemId` for the platform admin). `Manage` without `kind` returns both kinds, so an old admin page
  shows questions among the reports. **Deploy this side first.**
- **Verified:** unit tests; migration, seed and the ask → answer → entry path on SQL Server 2022 (`SupportConversationIntegrationTests`).
  Not verified: stage, the notice in the support channel.

## Times of a project on the preparation boards (2026-12-29)
- `ProjectPhoto`, `ProjectVideo`, `ProjectAlbum` carry `DoneAtUtc`/`DoneById` (`IProjectWork`, migration `ProjectWorkDone`, nullable columns only): the
  work of one time is marked done without moving the project's card. Saving the project form keeps the mark (`StudioUnitOfWork.PreservedOnChange`).
- **Contract, additions only:** `ProjectWorker/GetDesignerTimes|GetAlbumTimes|GetEditorTimes?ProjectId=`, `PATCH SetDesignerWorkDone|SetAlbumWorkDone|SetEditorWorkDone`
  `{projectId, workIds, done}`. The board lists take `onlyOverdue` and `sortBy=nearDeadline` and return `timeCount`, `doneTimeCount`, `deliveryDate`, `overdue`,
  `selectedPhotoCount`. The office sees every time; a designer or editor their own and the unassigned ones, and only the number of the rest. **Deploy this side first.**
- Staff pay: a marked work is done on the day of its mark. **Changed rule:** when a designer or editor who shares a project moves its card to the done
  step, only their own work counts as done; the others wait for their own mark, a move by Admin/Secretary, or the end of the project.
- Fixed: the boards never received a delivery date, so cards showed «مشخص نیست» and the overdue filter could not work.
- **Verified:** unit tests; both migrations and the board, pay and profile integration tests on SQL Server 2022. Not verified: stage, real data.

## Customer panel, stage one: appointments, projects, finance (2026-12-29)
- New `GET CustomerPanel/Overview` and `POST CustomerPanel/Logout` (policy Customer). The family comes from the token only (`CustomerFamily.Of`, one rule for
  the panel, the projects and the payment). The DTOs hold what a customer may read: **no tags, no staff notes**; an integration test checks the serialized answers.
- Customer sign-ins are rows of `CustomerSession` (migration `CustomerSession`), lifetime `Authentication:CustomerSessions:Minutes` (30). Logout revokes the row, so a
  copied token dies too. **Contract:** `VerifyOTP` also returns `expiresInSeconds`; a customer token without a session gets 401, so customers signed in during the
  deploy sign in once more.
- Fixed: `CustomerCreateOnlinePayment` failed for a person with two families and now charges the current debt of the ledger, the figure the panel shows.
- New SMS keyword `{{لینک پنل مشتری}}` (`CustomerPanelLink`, address `<studio site>/panel`) in the four broadcast appointment messages. Current texts of studios are unchanged.
- **Verified:** unit tests; migrations and the panel on SQL Server 2022; sign-in, payment through a stand-in gateway and logout in a browser against the real API
  (captcha and the SMS itself were stubbed). Not verified: stage, a real gateway, a real SMS.
- The planned delivery date is always shown, also after it has passed or the project is over (the owner's decision, 2026-12-29).
- Next stage: photo upload, protected gallery and selection, staff view of the feedback, and `Family.RequireSettlementForMediaApproval`.

## Customer panel, stage two: project photos (2026-12-29)
- **Storage:** `TenantStorage` = one FTP host per studio, entered by the platform admin (`Tenant/GetStorage`, `Tenant/SaveStorage`). It is saved only after a write, read and
  delete worked there. The password is encrypted with Data Protection and never sent back. One FTP account cannot serve two studios. Files live in
  `<folder>/studio-<tenant id>/<project>/<random>.jpg`; the folder gets deny rules for Apache and IIS.
- **Feature** `photo-upload` (off by default). Switching it off closes only new uploads.
- **Photos:** `ProjectPhotoFile`. JPEG up to 2560px only, so an original is refused by the server too; limits: total space and size per photo of the studio. An upload first
  reserves its space under a lock, so parallel uploads cannot pass the quota. Uploading the same code again replaces the photo and clears the customer's answer.
- **Access:** a photo has no address on the host for anyone: images leave only through `ProjectPhoto/Image` (staff) and `CustomerPanel/Photo` (own family), with a token.
- **Settlement:** with `Family.RequireSettlementForMediaApproval` and a debt, the customer gets no photo, no count and no code: `Overview` says only `photosLocked`.
- **Contract:** new `GET ProjectPhoto/List`, `GET ProjectPhoto/Image`, `POST ProjectPhoto/Upload`, `POST ProjectPhoto/Delete`, `GET CustomerPanel/Photos`, `GET CustomerPanel/Photo`,
  `POST CustomerPanel/PhotoDecisions`. **Removed:** `Project/GetCustomerProjects` and `Project/SaveCustomerReactions` (they sent photo addresses to a customer in debt). `photoCount` of the
  overview now counts the new photos. A project with photos is deleted only after its photos.
- **Verified:** unit tests; integration tests on SQL Server 2022; staff and customer in a browser against the real API and a local FTPS server, including another studio's token.
  Not verified: stage, a real host of a hosting company.
- Open: the old `UploadController`/`FtpUploader` and the upload buttons of the designer boards still do not work and are not connected to this.

## Album details on the album board cards (2026-12-29)
- **Contract (additive):** rows of `ProjectWorker/GetAllProjectsWithDetailForAlbumDesigner` carry `albums` (`id, timeId, date, type, size, pageCount, extraPageCount, designer, description`), by day like
  the panel of the card; null on the photo and video boards. A designer gets only their own albums and the unassigned ones, the same rule as the panel (`ProjectWorks.VisibleTo`).
- **Verified:** unit tests; `WorkerBoardIntegrationTests` on SQL Server 2022. Not verified: stage.

## Preparation work that goes back to an earlier step (2026-12-29)
- A move to an earlier step on a preparation board (`ProjectWorker/ChangeDesignerStep|ChangeAlbumStep|ChangeEditorStep`, also `targetStepId = 0`, the free
  projects) that comes with `return: { reason, isCorrection }` is a row of `ProjectReturn`, and for a correction a `ProjectCorrection` (migration `ProjectReturns`, two new
  tables). Rules: `Application/Features/ProjectReturns/ProjectReturnRecorder`.
- The reason is required. Admin and Secretary must also answer `isCorrection`; for a designer or editor it is not read, so they never make a correction.
- **Boards only, by the owner's decision.** A move back without `return` (project list, project form, an old page) works as before and is not recorded. Contracts are additive.
- Over: the card is back at the step it left (or further), or the project is finished. A correction also ends at the last step of its board or with `PATCH ProjectReturn/Corrected`
  `{projectId, work}` (`work` 1 photo, 2 video, 3 album). The rows stay, so the count never goes down.
- **Additions:** `GET ProjectReturn/OpenCorrections|History?projectId=|Mark?projectId=&work=`; `returns` on the rows of the board lists. A designer or editor gets only their own
  boards. An open correction comes first in its step, before the page is cut, and its project is listed whatever the project's status is. Activity log type 7
  «برگشت به مرحله قبل».
- `targetStepId = 0` now checks who works on the project, like every other move (it had no check).
- Alert condition `project_correction`, on by default in the Alert Center (`ALERT_CENTER_V2.md`).
- Staff pay is unchanged: a return does not take back a work that is marked as done.
- **Verified:** unit tests; migration, moves, lists, rights and the alert on SQL Server 2022 (`ProjectReturnIntegrationTests`, `AlertCenterIntegrationTests`). Not verified: stage, real data.

## Times on the cards of the preparation boards (2026-12-29)
- **Contract:** rows of `ProjectWorker/GetAllProjectsWithDetailForDesigner|ForAlbumDesigner|ForEditor` carry `times` and `otherTimes`, the same shape as `GetDesignerTimes|GetAlbumTimes|GetEditorTimes`, and
  `types` is filled now. **Removed:** `albums` of the album board (added the same day, only on stage); the same data is in `times`.
- One reader for the list and for one project: `WorkerTimesReader`. Who sees which work is unchanged (`ProjectWorks.VisibleTo`).
- A time that has the kind of work switched on but nothing entered yet (a time with film and no film named) is returned with an empty `works`; `timeCount` and `doneTimeCount` do not count it.
- **Verified:** unit tests; `WorkerBoardIntegrationTests` on SQL Server 2022. Not verified: stage.

## Customer SMS when a project enters a preparation step (2026-12-30)
- Until now the step templates (`DesignerStepChange`, `EditorStepChange`, `AlbumStepChange`) could be switched on in the basic data and nothing ever read them. Code: `Application/Features/ProjectWorker/StepSms`.
- **Rules (owner's decisions):** a move forward queues the SMS of the step it enters, sent about 10 minutes later (`StepSmsRules.DelayMinutes`); leaving the step before that cancels it; at most one waits per
  project and step (also the filtered unique index on `NotificationSchedule`). A move back queues nothing. A step sends once per project unless `NotificationTemplate.RepeatOnReentry`. The first active step of a
  board never sends and has no settings.
- The row is staged in the save of the move (`StepSmsStager`); settings, text and recipients are read when it is due (`StepSmsDelivery`, shared by both copies of `MinutelySmsSenderWorker` and the queue preview).
- **Migration `StepSms`:** `NotificationTemplate.RepeatOnReentry`, `NotificationSchedule.StepId`, the index, and every step template is switched **off** (texts stay), so nobody is surprised by an SMS that never went before.
- **Contract:** new `GET NotificationTemplate/GetStepSms?stepId=` and `PUT NotificationTemplate/SaveStepSms` (page access `BasicData`); rows of `BasicData/GetItems` carry `isFirstStep`. **Breaking:**
  `NotificationTemplate/Update` refuses the step templates, because steps may share one; `SaveStepSms` gives the step a template of its own first. Deploy the backend before the frontend.
- **Verified:** unit tests; `StepSmsIntegrationTests` on SQL Server 2022; the migration with templates that were on; the real API and worker (debug build, no real SMS) from the settings window to the sent row.
  Not verified: stage, a real SMS.
- Open: the manual button «ارسال پیامک به این مرحله» above the board columns is a debt SMS and sends the step id as `projectStatusId`; it was not part of this.

## Which projects the preparation boards list (2026-12-30)
- `ProjectWorker/GetAllProjectsWithDetailForDesigner|ForEditor|ForAlbumDesigner` list a project only when at least one of its times has photos (film, an album) switched on: owner's decision. Before, the office saw every project in the
  board's status. A project with an open correction of that work stays listed, else the correction could not be closed.
- Projects made from appointments have no photo, film or album switched on (`ScheduleProjectLinker.NewTime`), so they reach the boards once the office switches it on in the project.
- **Verified:** unit tests; `WorkerBoardIntegrationTests` on SQL Server 2022. Not verified: stage.

## One tick per step on the preparation boards (2026-12-30)
- Owner's decision: «مشاهده» of a step is the only access. Who sees a step moves cards out of it, forward and back; the target must be visible too. One rule for the boards, the checklist and the access window:
  `Application/Features/ProjectWorker/StepAccess`. There is no "see but not move" any more: who had only «مشاهده» can move from now on.
- A step without a stored tick (added after the access was set) is open to who has at least one step of that board, and `User/GetDesignerSteps|GetAlbumSteps|GetEditorSteps` return it with `canView: true`. Who has none has no board.
- A card without a step can be moved on by everyone who may work on it (before: only an assigned worker or an Admin), still one step at a time.
- A target or current step outside the user's steps is answered with a message instead of HTTP 500.
- `DataPermission.CanGoNext/CanGoPre` are neither read nor written; columns and old values stay. **Contract:** `canGoNext`/`canGoPre` are gone from the access window's rows and from `DataPermission/Assign*`;
  the board steps still return them, always `true`, for pages opened before the deploy.
- The tab «وضعیت پروژه» of the access window is gone, because nothing ever read its ticks. For a later release: remove `User/GetProjectStatuses`, `DataPermission/AssignProjectStatus` and the two fields above.
- Migration: the release note only.
- **Verified:** unit tests; `StepAccessIntegrationTests` on SQL Server 2022. Not verified: stage.

## Alert Center for every studio (2026-12-30)
- Owner's decisions: open to every studio, off until its manager switches it on; every number is the studio's own; no SMS by default; no switch in the tenant management and no `web.config` edit.
- 17 ready-made rules, new conditions for delivery dates (photo, film, album), missing delivery date, execution team, the ready step and cheques; designers and editors see the alerts of their own work.
  Rules, defaults and limits: `ALERT_CENTER_V2.md`, "Ready-made rules".
- Migration `AlertReadyRules`: column `Alert.OwnerUserIds`; the person of the work joins the recipients of untouched `project_correction` rules.
- **Contract (additive):** `Alert/Summary` returns `enabled`; `Alert/*` answers Designer and Editor too, own alerts only; `Permission/GetMenus` gives them `AlertCenter.aspx` while the module is on;
  `Alert/Lookups` conditions carry the new keys. Deploy the backend before the frontend.
- **Verified:** unit tests; `AlertReadyRulesIntegrationTests`, `AlertCenterIntegrationTests` on SQL Server 2022; the real API and worker in a browser with four roles. Not verified: stage, real data, a real SMS.

## Money unit of a studio in the customer management (2026-12-31)
- Owner's decisions: the unit (`SettingKeys.IsToman`) is chosen by the platform admin only, in the form of the studio. Changing it changes no number at all; converting the amounts is a separate action that first lists what was recorded in the old unit; browsers must not keep the old unit.
- `Features/Tenants/MoneyUnit/MoneyUnitChanges` holds the rules, `Persistence/Repositories/MoneyUnitStore` the list of amounts and the SQL, table `MoneyUnitChange` (migration `AddMoneyUnitChange`) the history.
  - **Unit only** (`Tenant/Update`): rows that carry their own unit (staff pay rates, salaries and manual amounts, fees and equipment costs of projects) get the new mark, so they no longer convert by themselves. Payments and links already sent keep their own unit: the customer pays what was asked.
  - **Conversion** (`Tenant/ConvertMoney`): everything in one transaction under the studio's settings lock. Once per change of the unit. Refused, naming the sections, when something was recorded or edited since the change (checksum per section), or when an amount has no exact value in toman. When the unit was not changed yet, unit and amounts change together.
  - Both end every staff session of the studio (`MoneyUnitChanged`) and open debt SMS previews.
- Left as they were: free text, printed contracts, before/after details of the audit logs, gateway fee, SMS cost. A new decimal column has to be added to `MoneyUnitStore.Tables` or `NotConverted`; a unit test fails otherwise. New amounts in JSON, text or whole-number columns are not caught by it.
- **Contract (additive):** `Tenant/GetById` returns `isToman`; `Tenant/Update` takes `isToman` (`null` = leave it), `Tenant/Create` takes `isToman` (default `true`); new `GET Tenant/GetMoneyConversion?tenantId&isToman` (counts only, no amounts), `POST Tenant/ConvertMoney {tenantId,isToman}`, `GET Setting/MoneyUnit` → `{isToman, version}`. No release note (studio staff see no new thing).
- **Verified:** unit tests; `MoneyUnitIntegrationTests` on SQL Server 2022 (one row in every table with amounts: unit only, conversion, second run refused, exact way back, edited row and inexact amount refused, neighbour untouched). Not verified: stage, duration on a large studio, sending a payment through a real gateway after a conversion.

## Roles of the project team per studio (2026-12-31)
- Owner's decisions: designers and editors can be put on the team of a project time too, so the SMS of the ceremony reaches them; which roles the team shows is chosen per studio by the platform admin; by default every role the studio has.
- `Role.IsTeamColumn` is the default (now true for every active built-in role; an added role keeps its own flag). The choice of one studio is a `TenantFeature` row `team.<role name>`; no row = the default. Everything reads it through `RoleActivation.TeamAsync` / `IsInTeam`.
- Hiding a role only stops adding: people already on a team stay, keep getting the SMS and can be removed. Staff of a hall shift are still added by themselves, whatever their column.
- **Staff pay:** a designer, editor or admin on the team is paid only an amount typed there; an empty one is neither paid by the rates nor an issue, because the design or the film is paid by itself. Before, a designer row (possible through hall shifts) was counted as a second photo work.
- The alert "execution team not set" is unchanged: one person of any role is enough, so a designer alone closes it too.
- Fixed on the way: the query of one project (`GetProjectQuery`) returned the person's name as the title of their team role.
- Migration `TeamRolesPerStudio` (data only: `IsTeamColumn` of four roles) and the release note.
- **Contract (additive):** `PlatformRole/OfTenant` returns `inTeam`; new `POST PlatformRole/SetTeamForTenant {tenantId, roleId, shown}`; `Role/GetAllRoles` returns `isTeamColumn` as this studio has it. Deploy the backend before the frontend.
- **Verified:** unit tests; `StaffRoles`, `StaffPay`, `Reports`, `ProjectTeamSave` and `ExecutionTeam` integration tests on SQL Server 2022; the real API in a browser (adding, hiding, saving again, recipients of the queued ceremony SMS). Not verified: stage, a real SMS.

## Flows: what the studio lets happen by itself (2026-12-31)
- Owner's decisions: the studio builds any flow itself («وقتی / اگر / آن‌وقت»), nothing is fixed; changes are automatic, without a confirmation; the status goes back when the card goes back; the minimum deposit is the studio's own; two flows that put a project in different statuses are refused on save, naming the other one; the SMS of the preparation steps moves into the flows.
- Moments: a step of a board, all work of the project at the last step, a project status, the deposit of an appointment, a cancelled appointment. Actions: make the project, change the status, fail the project (with a reason of the studio), alert, SMS to the customer, SMS to staff.
- `FlowEventInterceptor` records the events in the save of the change, so every way to it counts (boards, online payment, cheque, website, automatic cancellation). `FlowWorker` runs them within a second or two; a failed event is tried 5 times and removed after 30 days.
- A flow only looks at what happens after it was switched on. Off means off: waiting SMS are cancelled when due and nothing is taken back any more.
- Deposit given back or deleted: the project stays, waiting SMS are cancelled, the managers get an alert. A project with another active appointment is not failed.
- Migrations: `AddFlows` (tables, `NotificationSchedule.FlowActionId`, page 50; every step SMS that was on becomes a flow that is on with the same text, people and repeat rule; one that was off but had a text of its own becomes a flow that is off; sent rows point to the new action so nobody is texted twice), the release note, `FaqFlows` (four questions, skipped when they exist).
- **Contract:** new `Flow/Workspace|History|Save|SetEnabled|Delete`. **Breaking:** `NotificationTemplate/GetStepSms` and `SaveStepSms` are gone, `BasicData/GetItems` no longer returns `isFirstStep`; only the old window of the step SMS used them. Deploy the backend before the frontend, close together.
- **Verified:** `FlowRulesTests`; `FlowIntegrationTests` on SQL Server 2022; the move of the step SMS on a database at the previous migration; the page against the real API and worker in headless Chromium, 1440px and 390px, light and dark: the samples, a refused contradiction, the end of all work and the card going back, a deposit, a cancelled and restored appointment, the history, the alert. Not verified: stage, a real SMS.

## A closed day of one hall closed every hall on the dashboard (2027-01-01)
- Reported by the owner as "editing the calendar of one hall edits all halls". The stored calendars were right: `SaveMonthSchedule` writes one hall only. `Dashboard/DayCounts` took `IsOff` from the work days of **any** hall, so a day closed in one hall was shown as closed, and refused new appointments, for every hall of the studio.
- `GetDayCountsQuery` now filters the closed days by the hall it was asked about. No contract change. The frontend part (the calendar window) is in its own tracker.
- **Verified:** `HallCalendarIntegrationTests` on SQL Server 2022 (fails without the fix); unit tests. Not verified: stage.

## Project type filter of the preparation boards and customer name links (2027-01-01)

- **Filter:** the three `ProjectWorker/GetAllProjectsWithDetailFor*` take `projectTypeId` (a project matches when one of its types is that type). The list of types is `BasicData/ProjectTypes`, which already returns only what the user may see.
- **Links:** the manager and the secretary open the customer's file from the customer's name. New `GET CustomerProfile/Access` (Admin and Secretary only) says whether the pages may draw the link. The rule itself is the old one (`CustomerProfileAccess`): Admin always, Secretary with page 40, nobody else. The preparation boards return `familyId` and `canViewCustomerProfile` only to who may open the file; designers and editors get null and false.
- **Contract (additive):** `familyId` in the payments and their details, website requests, open corrections, flow history, survey workspace and management reports (rows, debtors, returns, late work, profit detail). No migration besides the release note.
- **Verified:** all unit tests; `WorkerBoard`, `ProjectReturn`, `Reports`, `Flow`, `SiteRequestAdmin`, `PaymentList`, `CustomerProfile` and `StepAccess` integration tests on SQL Server 2022; new assertions for the filter and for every role, also a designer with a `Permission` row for page 40. Not verified: stage.

## The day of the staff, with sign-in and edits (2027-01-01)

- **New** `GET StaffDay/Get?date=&roleId=` (Admin only; the handler refuses everybody else too): per person the first sign-in of the day (or since when they stayed signed in), what they recorded, what they changed or deleted, photographers' programme of the day, and who did not sign in. Support sessions may read it (`ImpersonationAccess`).
- **New tables** `StaffEdit`, `StaffEditField` (migration `20270101080000_StaffEdits`, both new, nothing existing is touched): values before and after, written by `StaffEditInterceptor` in the save of the change. History starts at the deployment. Amounts are in `MoneyUnitStore.Tables`.
- **Not in it:** tags, permissions and settings; project statuses and steps are shown as moves, not as edits. Records grow with every edit and are not cleaned up yet.
- **Verified:** unit tests of the builder; an integration test on SQL Server 2022 with the real project and invoice handlers (before/after, no record for a create or an unchanged save, nothing from a flow). Not verified: speed on a big studio's data, stage.
