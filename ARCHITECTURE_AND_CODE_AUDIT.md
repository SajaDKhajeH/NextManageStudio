# Architecture & Code Audit Report

## Executive Summary

This report presents the findings of a comprehensive architectural audit and code review of the `backend` project (ASP.NET Core 8, EF Core 9, Clean Architecture with CQRS). The audit covers 100+ C# files across Domain, Application, Infrastructure, and API layers.

**Overall Assessment:** The codebase demonstrates a reasonable attempt at Clean Architecture with CQRS/MediatR, multi-tenancy, and domain-driven design patterns. However, **critical architectural flaws** exist in tenant isolation, concurrency handling, security, and EF Core usage that pose significant production risks.

**Key Statistics:**
- **10 Critical** issues (data integrity, security, concurrency)
- **10 Major** issues (architectural deviations, EF Core misuse, transaction boundaries)
- **8 Minor** issues (code smells, maintainability, consistency)

**Immediate Action Required:** Address CRIT-01 through CRIT-10 before any production deployment.

---

## Priority 1: Critical Issues

### [CRIT-01] Global Query Filters Use Stale Tenant ID at Model Creation Time
- **Priority:** Critical
- **Location:** `StudioDbContext.cs:41`, `ModelBuilderExtensions.cs:26-74`, `TenantModelCacheKeyFactory.cs:13`
- **Technical Description:** `AddGlobalFilters(CurrentTenantId)` is called in `OnModelCreating` where `CurrentTenantId` is captured at model-building time (cached per tenant via `TenantModelCacheKeyFactory`). However, interceptors like `SetTenantIdInterceptor` and `SoftDeleteInterceptor` run at `SaveChangesAsync` time with the *current* request's tenant. This creates a mismatch: query filters use the cached model's tenant ID, but interceptors use the request's tenant ID. In multi-tenant scenarios with model caching, queries may leak data across tenants.
- **Impact:** **Data leakage between tenants** - users can potentially see other tenants' data. Soft deletes may affect wrong tenant's records. Global filters become ineffective when tenant context differs from cached model.
- **Proposed Solution:** Remove tenant ID from global filters; instead use EF Core's `HasQueryFilter` with a runtime-evaluated expression that references a scoped service or `DbContext` property. Implement `ITenantProvider` interface resolved per-request and use it in filter expressions: `.HasQueryFilter(e => e.TenantId == _tenantProvider.CurrentTenantId && !e.Deleted)`.

### [CRIT-02] Interceptors Lack Tenant Validation Before Modifying Entities
- **Priority:** Critical
- **Location:** `SoftDeleteInterceptor.cs:15-24`, `SetTenantIdInterceptor.cs:15-21`, `ModifyInfoInterceptor.cs`, `CreationInfoInterceptor.cs:16-25`
- **Technical Description:** All interceptors iterate `ChangeTracker.Entries()` and modify entities without verifying the entity's `TenantId` matches the current request's tenant. A malicious or buggy request could load an entity from Tenant A, modify it in a request scoped to Tenant B, and the interceptors would happily apply `Deleted = true` or `ModifiedById = UserB` to Tenant A's data.
- **Impact:** **Cross-tenant data corruption** - soft deletes, audit fields, and tenant IDs can be applied to wrong tenant's entities. No defense-in-depth at the persistence layer.
- **Proposed Solution:** In each interceptor, add tenant validation: `if (entry.Entity is BaseTenantEntity entity && entity.TenantId != currentTenantId) throw new InvalidOperationException("Cross-tenant modification detected");` before any state changes.

### [CRIT-03] Tenant Resolution Can Return Null Without Proper Error Handling
- **Priority:** Critical
- **Location:** `TenantResolver.cs:61`, `TenantValidationMiddleware.cs:40-47`
- **Technical Description:** `TenantResolver.ResolveTenant()` returns `null` when no API key, Origin, or Host header is present. The middleware checks for null but the error message "Invalid or missing tenant" leaks implementation details. More critically, the commented fallback (lines 50-58) suggests the design is incomplete - there's no guaranteed tenant resolution strategy.
- **Impact:** **Authentication bypass** - requests without proper headers get 403 but the system doesn't log sufficient audit information. Attackers can probe tenant enumeration via error timing.
- **Proposed Solution:** Implement a strict tenant resolution chain with explicit priorities: 1) API Key header, 2) Origin header, 3) Host header, 4) Subdomain. Fail fast with generic 401/403. Add structured audit logging for all resolution failures.

### [CRIT-04] JWT Token Expiration Hardcoded to 1 Year
- **Priority:** Critical
- **Location:** `JwtTokenHelper.cs:39`
- **Technical Description:** `expires: DateTime.Now.AddYears(1)` ignores the configured `ExpiryMinutes` from `JwtSettings`. Tokens never expire practically, defeating the purpose of JWT expiration and refresh token rotation.
- **Impact:** **Permanent token validity** - stolen tokens remain valid indefinitely. No session revocation possible. Violates OWASP authentication best practices.
- **Proposed Solution:** Use `DateTime.UtcNow.AddMinutes(expiryMinutes)`. Implement refresh token mechanism with short-lived access tokens (15-30 min) and rotating refresh tokens.

### [CRIT-05] Hardcoded Backdoor Credentials in AuthenticationController
- **Priority:** Critical
- **Location:** `AuthenticationController.cs:29-45`
- **Technical Description:** Lines 29-45 contain hardcoded credentials for "jp/jp14591459" and "khaje/41570" that bypass normal authentication flow and generate admin tokens directly. This is a production backdoor.
- **Impact:** **Full system compromise** - anyone with these credentials gets admin access. Cannot be revoked without code deployment. Violates every security principle.
- **Proposed Solution:** **Remove immediately.** Replace with proper seed data or admin initialization script. If needed for debugging, gate behind `#if DEBUG` and environment variable.

### [CRIT-06] Race Condition in Schedule Creation (Check-Then-Act)
- **Priority:** Critical
- **Location:** `CreateScheduleCommandHandler.cs:27-52`
- **Technical Description:** Lines 27-52 check for existing schedules (`isReserved`, `hasScheduleInThisTime`) then create new schedule at line 135-149. No database-level locking or transaction isolation. Two concurrent requests for same time slot both pass checks, both insert.
- **Impact:** **Double-booking** - same hall/time can be booked for two families. Data integrity violation requiring manual cleanup.
- **Proposed Solution:** Use database-level unique constraint on `(HallId, Date, Time, EndTime)` with filtered index for non-canceled. Wrap in `Serializable` transaction or use `sp_getapplock`. Better: single atomic `INSERT ... WHERE NOT EXISTS` via raw SQL or EF Core upsert.

### [CRIT-07] Multiple SaveChangesAsync Without Transaction Boundary
- **Priority:** Critical
- **Location:** `CreateProjectCommandHandler.cs:127,172`, `CreateScheduleCommandHandler.cs:218`
- **Technical Description:** `CreateProjectCommandHandler` calls `SaveChangesAsync` at line 127 (creates project), then again at line 172 (updates schedule links). If second save fails, project exists without schedule linkage. No `BeginTransactionAsync` used. Same pattern in `CreateScheduleCommandHandler`.
- **Impact:** **Partial writes** - orphaned projects, schedules without projects, domain events dispatched for incomplete aggregates. Eventual consistency bugs.
- **Proposed Solution:** Use `BeginTransactionAsync()` at handler start, commit once at end. Or use EF Core's implicit transaction (single `SaveChangesAsync`). Move all mutations before single save.

### [CRIT-08] SqlConnectionFactory Creates Connections Without Proper Lifecycle Management
- **Priority:** Critical
- **Location:** `SqlConnectionFactory.cs:16-21`, `TenantValidationMiddleware.cs:74`
- **Technical Description:** `CreateOpenConnectionAsync` returns `IDbConnection` that caller must dispose. In `TenantValidationMiddleware.FetchTenantFromDatabase` (line 74), `.GetAwaiter().GetResult()` blocks async, and connection is never explicitly disposed. Connection pooling relies on GC finalization.
- **Impact:** **Connection pool exhaustion** under load. Blocking async calls degrade thread pool. Potential connection leaks.
- **Proposed Solution:** Implement `IDbConnectionFactory` returning `DbConnection` with proper `using` pattern. Use `await using var conn = await factory.CreateOpenConnectionAsync(ct);`. Never block on async in middleware.

### [CRIT-09] CurrentUserService Creates Scoped DbContext for Trivial Query
- **Priority:** Critical
- **Location:** `CurrentUserService.cs:50-66`
- **Technical Description:** `GetFullNameAsync` creates a new DI scope, resolves `IStudioUnitOfWork`, queries `Persons` table for current user's name. Called on every request that needs user display name. Creates DbContext, connection, and transaction overhead for a simple lookup.
- **Impact:** **Severe performance degradation** - extra DbContext per request, connection pool pressure, N+1 scope creation. Memory leaks if scope not disposed.
- **Proposed Solution:** Cache user claims in JWT token (add `FullName` claim at login). Or use `IMemoryCache` with TTL. Remove DbContext dependency from `ICurrentUserService`.

### [CRIT-10] No Visible Password Hashing in Authentication Flow
- **Priority:** Critical
- **Location:** `AuthenticationController.cs:56` (delegates to `LoginQuery` handler - not found in codebase)
- **Technical Description:** `LoginQuery` handler not found in provided files. `ChangePasswordCommandHandler` not visible. No evidence of BCrypt/Argon2/PBKDF2 usage. Hardcoded credentials suggest passwords stored in plaintext or weak hashing.
- **Impact:** **Credential theft** - database breach exposes all passwords. No compliance with GDPR, PCI-DSS.
- **Proposed Solution:** Verify `LoginQueryHandler` uses `IPasswordHasher<User>` or BCrypt. Audit all password storage. Implement argon2id with per-user salts.

---

## Priority 2: Major Issues

### [MAJ-01] IStudioUnitOfWork Exposes DbSet Directly (Anemic Repository)
- **Priority:** Major
- **Location:** `IStudioUnitOfWork.cs:19-69`, `StudioUnitOfWork.DbSets.cs:13-59`
- **Technical Description:** Interface exposes 50+ `DbSet<T>` properties. Handlers write LINQ directly against `uow.Schedules`, `uow.Projects`, etc. Business logic scattered across handlers. No encapsulation of query logic, no specification pattern enforcement.
- **Impact:** **Tight coupling to EF Core**, impossible to swap ORM, difficult to test, query logic duplicated across handlers, no central place for tenant filtering enforcement.
- **Proposed Solution:** Introduce focused repository interfaces per aggregate (`IProjectRepository`, `IScheduleRepository`) with explicit methods (`GetByIdAsync`, `FindOverlappingAsync`). Keep `IUnitOfWork` for transaction management only.

### [MAJ-02] Domain Events Dispatched After SaveChanges But Before Transaction Commit
- **Priority:** Major
- **Location:** `CreateProjectCommandHandler.cs:171-181`, `CreateScheduleCommandHandler.cs:243-245`
- **Technical Description:** Domain events dispatched via `domainEventDispatcher.DispatchEventsAsync` after `SaveChangesAsync` but without explicit transaction commit. If subsequent code fails or transaction rolls back, events already published to message bus/handlers.
- **Impact:** **Eventual consistency violations** - downstream handlers process events for entities that don't exist. Email notifications sent for rolled-back operations.
- **Proposed Solution:** Use EF Core's `ChangeTracker` to collect events, dispatch in `SaveChangesAsync` override *after* successful commit, or use transactional outbox pattern (store events in `Outbox` table, separate publisher).

### [MAJ-03] SetTenantIdInterceptor Overwrites TenantId Without Validation
- **Priority:** Major
- **Location:** `SetTenantIdInterceptor.cs:17-20`
- **Technical Description:** Sets `entity.TenantId = tenantService.CurrentTenant.TenantId` for any `BaseTenantEntity` in `Added` state. If a handler mistakenly loads an entity from Tenant A, detaches it, and re-attaches as Added for Tenant B, the interceptor silently changes ownership.
- **Impact:** **Silent tenant reassignment** - data moves between tenants without audit trail. Hard to detect in logs.
- **Proposed Solution:** Validate: `if (entity.TenantId != 0 && entity.TenantId != currentTenantId) throw new InvalidOperationException(...);` Only set if `TenantId == 0`.

### [MAJ-04] TenantModelCacheKeyFactory Creates Per-Tenant Model Cache but Filters Still Need Runtime Evaluation
- **Priority:** Major
- **Location:** `TenantModelCacheKeyFactory.cs:13`, `ModelBuilderExtensions.cs:26-74`
- **Technical Description:** Model cache key includes `CurrentTenantId`, creating separate compiled models per tenant. But global filters still use `tenantId == CurrentTenantId` where `CurrentTenantId` is captured at model creation. This defeats EF Core's query plan caching benefits while not solving runtime evaluation.
- **Impact:** **Memory bloat** - one model per tenant in cache. No actual security benefit since filters are static per model.
- **Proposed Solution:** Remove tenant from model cache key. Use single shared model with runtime-evaluated filters referencing scoped `ITenantProvider`.

### [MAJ-05] GetAllProjectsWithDetailQueryHandler Complex Projection with Potential N+1
- **Priority:** Major
- **Location:** `GetAllProjectsWithDetailQueryHandler.cs:195-271`
- **Technical Description:** `BuildDbProjection` uses `Join`, `SelectMany`, `GroupBy` with nested projections. The `DesignerNames`, `EditorNames`, `AlbumDesignerNames` use `GroupBy` on `DesignerId` but select `First().Name` - relies on SQL `FIRST_VALUE` semantics which may not translate cleanly. `ApplySort` for "lastactivity" executes separate query per row (`uow.ProjectLogs.Where(...).Max(...)`).
- **Impact:** **N+1 query for sorting**, potential SQL translation errors, poor performance on large datasets.
- **Proposed Solution:** Use `Select` with `String_Agg` (SQL Server 2017+) or client-side aggregation after single query. Pre-compute "last activity" in materialized view or indexed view.

### [MAJ-06] ProjectTimeBuilder Uses Zero IDs Relying on Interceptors
- **Priority:** Major
- **Location:** `ProjectTimeBuilder.cs:30-32, 114-116`
- **Technical Description:** `ProjectTimeBuilder.Build` sets `Id = t.Id ?? 0`, `TenantId = tenantId` (passed as 0 in `CreateProjectCommandHandler:115`), `ProjectId = projectId` (passed as 0). Relies on `CreationInfoInterceptor` and `SetTenantIdInterceptor` to fix values. Confusing and fragile.
- **Impact:** **Hidden dependencies** - builder cannot be tested in isolation. Interceptor order matters. If interceptors removed, invalid entities created.
- **Proposed Solution:** Pass actual `tenantId` and `projectId` to builder. Let builder create valid entities. Interceptors become safety net only.

### [MAJ-07] CreateProjectCommandHandler Missing Explicit Transaction
- **Priority:** Major
- **Location:** `CreateProjectCommandHandler.cs:124-178`
- **Technical Description:** Creates project (line 124), saves (line 127), then loads schedule (line 135), updates schedule (line 149), saves again (line 172). No `BeginTransactionAsync`. If second save fails, project persists without schedule link.
- **Impact:** **Inconsistent aggregate state** - project without schedule reference, domain events for incomplete state.
- **Proposed Solution:** Wrap entire handler in `using var tx = await uow.BeginTransactionAsync(ct);` commit at end.

### [MAJ-08] SoftDeleteInterceptor Uses Local DateTime.Now
- **Priority:** Major
- **Location:** `SoftDeleteInterceptor.cs:23`, `CreationInfoInterceptor.cs:20`, `ModifyInfoInterceptor.cs`
- **Technical Description:** Uses `DateTime.Now` (server local time) instead of `DateTime.UtcNow`. In multi-server deployments or across DST boundaries, timestamps inconsistent. Soft deletes and audit times not comparable.
- **Impact:** **Audit trail corruption** - deleted times, creation times not sortable globally. Compliance issues.
- **Proposed Solution:** Use `DateTime.UtcNow` everywhere. Store as UTC in DB. Convert to user timezone only at presentation layer.

### [MAJ-09] Inconsistent Error Handling Patterns
- **Priority:** Major
- **Location:** Throughout handlers (e.g., `CreateScheduleCommandHandler.cs:38-40` vs `CreateProjectCommandHandler.cs:128-131`)
- **Technical Description:** Some handlers return `Result<long>.Failed(msg)`, others return `saveResult.Failed<long>()`, some throw exceptions caught by `CatchExceptionFilterAttribute`. No unified strategy for validation errors vs business rule violations vs infrastructure failures.
- **Impact:** **Inconsistent API responses**, clients cannot reliably parse errors. Exception filter only handles `ValidationException`.
- **Proposed Solution:** Define `ErrorCodes` enum. All handlers return `Result<T>` with `ErrorCode`. Map to HTTP status codes in single middleware. Use `FluentValidation` for request validation.

### [MAJ-10] Tenant Resolution Depends on Headers Vulnerable to Spoofing
- **Priority:** Major
- **Location:** `TenantResolver.cs:13-48`
- **Technical Description:** Resolves tenant from `x-api-key`, `Origin`, or `Host` headers. `Origin` and `Host` are client-controlled and can be spoofed. No validation that API key matches domain. No HMAC or signature verification.
- **Impact:** **Tenant spoofing** - attacker can send requests appearing as another tenant by setting `Origin` header. Combined with CRIT-01/CRIT-02, full cross-tenant access.
- **Proposed Solution:** Require API key for all machine-to-machine. For browser clients, use signed cookies/JWT with tenant claim validated against database. Never trust `Origin`/`Host` for authorization.

---

## Priority 3: Minor Issues & Code Smells

### [MIN-01] Commented-Out Code and Dead Code
- **Priority:** Minor
- **Location:** `ModelBuilderExtensions.cs:75-78`, `StudioDbContext.cs:73-76`, `GetAllProjectsWithDetailQueryHandler.cs:30-31`
- **Technical Description:** Commented `AddGlobalFilters` overload, commented `Skip` pagination, commented `useSwaggerUI` in Program.cs.
- **Impact:** Code rot, confusion, merge conflicts.
- **Proposed Solution:** Delete dead code. Use feature flags if needed.

### [MIN-02] Hardcoded "---" Placeholder Strings
- **Priority:** Minor
- **Location:** `GetAllProjectsWithDetailQueryHandler.cs:53,59,63,64`, `Dashboard.aspx` (JS)
- **Technical Description:** UI receives "---" for missing data instead of `null`. Frontend must handle magic string.
- **Impact:** Frontend-backend coupling, localization issues.
- **Proposed Solution:** Return `null`. Let frontend decide display.

### [MIN-03] Console.WriteLine for Error Logging
- **Priority:** Minor
- **Location:** `StudioUnitOfWork.cs:21,27`
- **Technical Description:** Uses `Console.WriteLine(e)` instead of injected `ILogger`. Not captured by Serilog/file logging.
- **Impact:** Errors invisible in production logs.
- **Proposed Solution:** Inject `ILogger<StudioUnitOfWork>` and use structured logging.

### [MIN-04] Duplicate Reservation Check Logic
- **Priority:** Minor
- **Location:** `CreateScheduleCommandHandler.cs:27-52`, `UpdateScheduleCommandHandler.cs:27-43`
- **Technical Description:** Nearly identical overlap detection code in Create and Update handlers.
- **Impact:** Maintenance burden, inconsistent fixes.
- **Proposed Solution:** Extract to `ScheduleDomainService.IsTimeSlotAvailable(hallId, date, start, end, excludeScheduleId?)`.

### [MIN-05] PersianDate Conversion Repeated
- **Priority:** Minor
- **Location:** Multiple handlers create `new PersianDate(request.Date)`
- **Technical Description:** `PersianDate` struct instantiated repeatedly for same date string. No caching.
- **Impact:** Minor CPU overhead.
- **Proposed Solution:** Add `PersianDate.Parse` static factory with internal cache, or parse once in request pipeline.

### [MIN-06] Missing CancellationToken Propagation
- **Priority:** Minor
- **Location:** `CurrentUserService.cs:63` (`.SingleAsync(ct)` missing in some calls), `TenantValidationMiddleware.cs:74` (`.GetAwaiter().GetResult()`)
- **Technical Description:** Some async calls don't pass cancellation token. Middleware blocks on async.
- **Impact:** Requests don't cancel promptly, thread pool starvation.
- **Proposed Solution:** Audit all async calls for `CancellationToken` propagation. Never block on async.

### [MIN-07] Magic Numbers for Admin Role
- **Priority:** Minor
- **Location:** `CreateProjectCommandHandler.cs:68`, `SeedConstants.cs`, `AuthenticationController.cs:33`
- **Technical Description:** `SeedConstants.AdminId` used directly. Role comparison uses enum `Roles.Admin` but UserId compared to seed constant.
- **Impact:** Brittle - seed data changes break auth. No separation of concerns.
- **Proposed Solution:** Use policy-based authorization (`[Authorize(Policy = "Admin")]`). Inject `IAuthorizationService`.

### [MIN-08] Inconsistent Navigation Property Naming
- **Priority:** Minor
- **Location:** `Project.cs:13` (`ProjectTimes`), `ProjectTime.cs:33` (`Staffs`), `Schedule.cs:38` (`Transactions`)
- **Technical Description:** Some collections plural (`ProjectTimes`, `Staffs`), some singular (`Transaction` vs `Transactions`). `ProjectStaff` vs `Staffs`.
- **Impact:** Developer confusion, inconsistent API.
- **Proposed Solution:** Standardize: plural for collections (`ProjectTimes`, `ProjectStaffs`, `Transactions`).

---

## Action Checklist

| # | Issue ID | Title | Est. Effort | Dependencies |
|---|----------|-------|-------------|--------------|
| 1 | CRIT-01 | Fix global query filter tenant evaluation | 2 days | MAJ-04 |
| 2 | CRIT-02 | Add tenant validation to all interceptors | 1 day | CRIT-01 |
| 3 | CRIT-03 | Harden tenant resolution with audit logging | 1 day | - |
| 4 | CRIT-04 | Fix JWT expiration to use configured minutes | 0.5 day | - |
| 5 | CRIT-05 | **REMOVE** hardcoded backdoor credentials | 0.5 day | - |
| 6 | CRIT-06 | Add DB unique constraint + transaction for schedule booking | 1 day | CRIT-07 |
| 7 | CRIT-07 | Single SaveChangesAsync per command with explicit transaction | 1 day | MAJ-02, MAJ-07 |
| 8 | CRIT-08 | Fix SqlConnectionFactory lifecycle, remove blocking calls | 1 day | - |
| 9 | CRIT-09 | Remove DbContext from CurrentUserService, use JWT claims | 1 day | CRIT-04 |
| 10 | CRIT-10 | Audit and enforce password hashing (BCrypt/Argon2) | 2 days | - |
| 11 | MAJ-01 | Introduce repository interfaces, hide DbSet | 3 days | - |
| 12 | MAJ-02 | Implement transactional outbox for domain events | 2 days | MAJ-07 |
| 13 | MAJ-03 | Validate TenantId in SetTenantIdInterceptor | 0.5 day | CRIT-02 |
| 14 | MAJ-04 | Remove tenant from model cache key | 0.5 day | CRIT-01 |
| 15 | MAJ-05 | Optimize GetAllProjectsWithDetail projection | 2 days | - |
| 16 | MAJ-06 | Pass real IDs to ProjectTimeBuilder | 0.5 day | - |
| 17 | MAJ-08 | Use DateTime.UtcNow in all interceptors | 0.5 day | - |
| 18 | MAJ-09 | Standardize Result/error handling with ErrorCodes | 1 day | - |
| 19 | MAJ-10 | Secure tenant resolution (require API key) | 1 day | CRIT-03 |
| 20 | MIN-01 | Clean up commented code | 0.5 day | - |
| 21 | MIN-02 | Replace "---" with null in DTOs | 0.5 day | - |
| 22 | MIN-03 | Replace Console.WriteLine with ILogger | 0.5 day | - |
| 22 | MIN-04 | Extract schedule overlap check to domain service | 0.5 day | CRIT-06 |
| 24 | MIN-05 | Cache PersianDate parsing | 0.5 day | - |
| 25 | MIN-06 | Fix CancellationToken propagation | 0.5 day | - |
| 26 | MIN-07 | Replace magic AdminId with policy-based auth | 1 day | CRIT-05 |
| 27 | MIN-08 | Standardize navigation property naming | 1 day | - |

**Total Estimated Effort:** ~28 days (single developer)

---

## Recommendations Summary

1. **Immediate (Week 1):** CRIT-05, CRIT-04, CRIT-01, CRIT-02, CRIT-03, CRIT-08
2. **Short-term (Week 2-3):** CRIT-06, CRIT-07, CRIT-09, CRIT-10, MAJ-03, MAJ-04, MAJ-08
3. **Medium-term (Month 1):** MAJ-01, MAJ-02, MAJ-05, MAJ-06, MAJ-07, MAJ-09, MAJ-10
4. **Ongoing:** MIN issues as part of regular refactoring

**Architectural Decision:** Consider migrating from "DbSet-per-entity UnitOfWork" to focused repositories with specification pattern. This will centralize tenant filtering, enable testing, and reduce handler complexity.