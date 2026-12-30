# TaskList — `Studio.sln` Architectural & Code-Quality Audit

Audit date: 2026-11-11 · Branch `stage` @ `6bb4adf` · Standard: `CLAUDE.md` (architectural constitution) + enterprise .NET 8 / Clean Architecture / DDD practice.
Prior work: items marked Resolved/Done in `CRITICAL_FIXES_TRACKER.md` were not re-reported unless the code shows a regression; open tracker items (MAJ-01, MAJ-02, MAJ-08, MIN-01/02/08, OPS-NEW-03) are referenced where concrete instances were found.

**No source code was modified.** This file is the remediation backlog.

> **Note (2026-12-04):** resolution notes below that mention `CreateScheduleEvent` / `CreateScheduleEventHandler` describe the code at that time. Appointment and project-staff SMS are now staged as `NotificationSchedule` rows inside the command transaction (`IScheduleNotifications` / `IProjectNotifications`) and configured per photo topic; see `CRITICAL_FIXES_TRACKER.md` (MAJ-02) and `CLAUDE.md`.

## Summary

**165 tasks** — CRITICAL 7 · HIGH 52 · MEDIUM 76 · LOW 30 (15 duplicate reports merged into their primary task — Appendix A).

| Area | CRITICAL | HIGH | MEDIUM | LOW |
|---|---|---|---|---|
| Security | 5 | 14 | 12 | 1 |
| Domain & Shared | 0 | 1 | 8 | 8 |
| Application — Core, Auth, Users, Roles, Tenants | 0 | 4 | 5 | 5 |
| Application — Projects & Project Statuses | 0 | 7 | 10 | 2 |
| Application — Schedules, Shifts, Holidays, Families | 0 | 7 | 4 | 1 |
| Application — Invoices, Transactions, Costs, Products, Project Workers | 2 | 4 | 9 | 4 |
| Application — Notifications, Templates, ShortUrl, Tags, Tracks, BasicInfo, Dashboard | 0 | 4 | 10 | 3 |
| Persistence | 0 | 4 | 7 | 4 |
| Infrastructure | 0 | 5 | 5 | 0 |
| Api | 0 | 2 | 3 | 2 |
| Build & Tests | 0 | 0 | 3 | 0 |

Baseline at audit time: `dotnet build` 0 errors / **80 warnings** (tracker recorded 0 — BUILD-01) · `dotnet test` 89/89 passed (integration tests silently no-op without `STUDIO_INTEGRATION_DB` — TEST-01) · `dotnet list package --vulnerable`: clean.

### Recommended order of work
1. **Stop the bleeding (CRITICAL):** SEC-01 authorization fallback policy → SEC-A02 OTP brute force → SEC-DB01 / SEC-D02 tenant-isolation gaps → APP-300 / APP-301 payment crediting → SEC-S01 anonymous booking deposits → INFRA/SEC CRITICAL items.
2. **Money, bookings, data integrity (HIGH):** finance (APP-30x, SEC-F0x, PERSIST-02), booking integrity (APP-20x), project update crashes (APP-100/101, PERSIST-03), privilege escalation (SEC-A03), SMS worker resilience (INFRA-01/05/06).
3. **Guardrail drift (MEDIUM):** validators, typed `Result` failures, AsNoTracking projections, options/config, entity configuration (indexes, cascades, precision).
4. **Hygiene (LOW):** dead code, naming, style.

For every fix: add a regression test (TEST-01), keep `dotnet build` at 0 errors, add a migration for any model change, and record breaking changes for the Web Forms frontend (`../frontend`) in `CRITICAL_FIXES_TRACKER.md`.

### Reading a task
IDs: `SEC-*` security (suffix letter = area where found: A core/auth, D domain, DB persistence, F finance, I infra/api, N notifications, P projects, S schedules), `DOM`/`SHR` Domain/Shared, `APP-0xx…4xx` Application feature areas, `PERSIST`, `INFRA`, `API`, `BUILD`/`TEST`. Numbering gaps are duplicates merged into another task. "Needs confirmation" marks a finding that depends on production data/config not visible in the repo.

---

## [CRITICAL]

### Security

- [x] **[SEC-01]**: No fallback authorization policy; five controllers are fully anonymous and six admit customer (OTP) tokens via bare `[Authorize]`
  - **Priority & Layer**: [CRITICAL] — Api (cross-cutting authorization)
  - **Files & Lines**: `Studio.Api/Controllers/BaseController.cs` (no `[Authorize]`); `Studio.Api/ConfigureServices.cs:87` (`AddAuthorization` without `FallbackPolicy`); **anonymous (no attribute at all)**: `DashboardController`, `BasicDataController`, `ProjectRulesController`, `ShortUrlController`, `PaymentGatewayController`; **bare `[Authorize]` (any token incl. Customer, `UserRoleId=0`)**: `ProjectController` (most actions — `Create`, `Update`, `Delete`, `ChangeStatus`, `Failed`, `Get`, `GetAllProjectsWithDetail`, `SendSms`, `DeleteWorkerFile`, `SetCheckListDone` — carry no role), `ProjectWorkerController`, `UserController` (`GetProjectTypes`, `GetProjectStatuses`), `TagController`, `TagGroupController`, `DataPermissionController`; `InvoiceController.GetForPrint` `[AllowAnonymous]`; `Studio.Api/Middlewares/UserValidationMiddleware.cs:43` (customer tokens skip session validation).
    - Full action inventory. **Anonymous:** `AuthenticationController` (Login, GenerateCaptcha, ValidateCaptcha, SendCustomerOTP, VerifyOTP), `BasicDataController` (all), `DashboardController` (all), `HealthCheckController.Check`, `PaymentGatewayController` (Create, CreateCustomerPayment, Result), `ProjectRulesController.Create`, `RoleController.GetAllRoles`, `ShortUrlController.Click`, `SettingController` (StudioName, Enamad), `TenantController.GetTenantInfoForReport`, `InvoiceController.GetForPrint`, and `Public/ScheduleController` (all, API-key + rate-limited). **Bare `[Authorize]` (customer tokens pass):** `ProjectController` (most actions), `DataPermissionController`, `TagController`, `TagGroupController`, `UserController.GetProjectTypes/GetProjectStatuses`, `SettingController` (IsToman, DefaultDepositAmount, CustomerFastRegisterPriority, TaxPercent, WorkingHours GET/PUT), `TenantController.GetProjectTabs`.
    - Verified: `DeleteProjectCommandHandler`'s non-admin check passes for `UserRoleId = 0` (no DataPermission rows ⇒ no `!CanView` hit), so a customer token can delete any project without invoices/transactions. The `DataPermission` Assign* endpoints let a customer set any staff role's `DiscountPercent`, which invoice discounts honour.
  - **Merged duplicates**: SEC-N01 (Dashboard/BasicData anonymous; note `ShortUrl/Click` must get `[AllowAnonymous]` when the fallback policy is added), SEC-P01 (ProjectController customer access; handlers treat "no permission row" as allowed — see SEC-P04), SEC-N03 (Tag/TagGroup), SEC-A01 (DataPermission Assign*, `GetAllRoles` anonymous).
  - **Problem Analysis**: CLAUDE.md requires "`[Authorize]` by default with explicit `[AllowAnonymous]`, policy-based authZ". Authorization is opt-in per controller, so any controller that forgets the attribute is public (Dashboard exposes parents' mobiles; BasicData allows create/delete). Bare `[Authorize]` admits customer tokens issued by the 4-digit OTP flow (see SEC-A02), so a customer can delete or edit any project of the tenant, assign data permissions/discounts (SEC-A01) and edit tags (SEC-N03). Staff roles are also not separated: Designer/Editor tokens can call `ProjectController.Delete`. Role lists are comma-joined magic strings (`AuthRolesConstants.CoreStaffs = "Admin,Secretary"`) instead of named policies; `InvoiceController` L27 uses `[Authorize(AuthRolesConstants.Admin)]` (positional = **Policy**, works only because a policy named "Admin" happens to exist).
  - **Exact Refactoring Plan**:
    1. In `ConfigureServices.cs` define named policies: `Policies.Staff` (RequireRole Admin/Secretary/Designer/…), `Policies.CoreStaff`, `Policies.Admin`, `Policies.Customer`, `Policies.SystemAdmin`; move them to `Studio.Api/Authorization/Policies.cs`.
    2. Set `options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireRole(<all staff roles>).Build();` so every endpoint is staff-only unless it says otherwise.
    3. Mark the genuinely public endpoints explicitly `[AllowAnonymous]` (+ rate limit): `Authentication.Login/SendCustomerOTP/VerifyOTP/GenerateCaptcha/ValidateCaptcha`, `ShortUrl.Click`, `PaymentGateway` callbacks, `ProjectRules` (after SEC-P* token fix), `HealthCheck`, `Public/*` (API-key policy).
    4. Mark customer endpoints `[Authorize(Policy = Policies.Customer)]` (`ProjectController.GetCustomerProjects`, customer payment, customer file reactions); never let customer tokens reach staff controllers.
    5. Replace every `[Authorize(Roles = AuthRolesConstants.X)]` with `[Authorize(Policy = …)]`; fix `InvoiceController` L27; restrict destructive actions (`Project.Delete`, `Pay.Delete`, `Invoice.Delete`) to `Policies.Admin`.
    6. Add `[Authorize(Policy = Policies.Staff)]` to `BaseController` as a belt-and-braces default.
    7. Add a unit test that reflects over all controller actions and asserts each has an explicit policy or `[AllowAnonymous]` (prevents regressions).
  - **Web Forms Frontend Impact**: `Breaking Change` — callers without a valid staff token on Dashboard/BasicData now get 401; customer tokens calling staff endpoints get 403. Frontend already sends the JWT on these pages (`ajaxAuthCall`), so staff pages are unaffected; verify `CustomerPanel.aspx` only calls customer endpoints.

  - **Status**: ✅ **Resolved 2026-11-11.** `Studio.Api/Authorization/StudioPolicies.cs`: Default *and* Fallback policy = **Staff** (authenticated, has a role, not `Customer`, `UserRoleId ≠ 0`); named policies `Customer`, `StaffOrCustomer`, `Admin`; registered via `AddAuthorization(StudioPolicies.Configure)`. Explicit `[AllowAnonymous]` on Authentication Login/GenerateCaptcha/ValidateCaptcha/SendCustomerOTP/VerifyOTP, PaymentGateway Create/Result, ShortUrl.Click, ProjectRules.Create, HealthCheck.Check, `/live`, `/health` (existing: Setting StudioName/Enamad, Tenant.GetTenantInfoForReport, Invoice.GetForPrint, `Public/*`). Customer policy on Project.GetCustomerProjects / SaveCustomerReactions, PaymentGateway.CreateCustomerPayment; StaffOrCustomer on Setting.IsToman (the only 4 endpoints `CustomerPanel.aspx` calls with a customer token). Removed the bare class `[Authorize]` from `ProjectController` (it would AND with the Customer policy). `InvoiceController.Delete` → `Policy = StudioPolicies.Admin`. Tests: `Security/AuthorizationPolicyTests` + `ControllerAuthorizationInventoryTests` (allow-lists of anonymous and customer actions) — 104/104 pass. Verified against the running API (tenant `localhost:57706`): anonymous → 401 and customer → 403 on Dashboard/BasicData/Role/Project/Tag; customer → 200 on its 4 endpoints; staff unchanged. **Not done (deliberately):** step 5 — existing `Roles = AuthRolesConstants.*` attributes kept (constants, still correct) and `Project.Delete`/`Pay.Delete` not narrowed to Admin (the delete handler has a non-admin permission path → business decision, see SEC-F02); step 6 — no `[Authorize]` on `BaseController` (it would AND with customer/anonymous actions; the fallback policy gives the same default). Finer role restrictions (SEC-A01 Assign* → CoreStaff, SEC-A03) remain open.
- [x] **[SEC-A02]**: Customer OTP can be brute-forced: 4-digit code, no attempt counter, no rate limiting on auth endpoints
  - **Priority & Layer**: CRITICAL — Application (Authentication) / Api (rate limiting)
  - **Files & Lines**: `Features/Authentication/Commands/VerifyOTP/VerifyOTPCommandHandler.cs` (lines 56-79); `Features/Authentication/Commands/SendCustomerOTP/SendCustomerOTPCommandHandler.cs` line 148 (`rnd.Next(1001, 9999)`); `Studio.Api/Controllers/AuthenticationController.cs` (`Login`, `SendCustomerOTP`, `VerifyOTP`, `ValidateCaptcha`, `GenerateCaptcha` have no `[EnableRateLimiting]`); `Studio.Api/Extentions/RateLimitingExtensions.cs` (only `PublicApiKeyPolicy` exists).
  - **Problem Analysis**: The OTP has about 9,000 possible values and stays valid for 120 s. `VerifyOTP` takes the latest OTP notification for the person and compares codes. A wrong guess is not counted and does not invalidate the code. With no rate limiter on the endpoint, an attacker who knows a customer's mobile number can try every code within the window (about 75 requests/s) and get a customer JWT, which also opens SEC-A01. Concurrent correct submissions can both pass the `Canceled` check (check-then-set with no concurrency token). Staff `Login` has no throttling or lockout either. CLAUDE.md requires "rate limiting on auth/OTP endpoints".
  - **Exact Refactoring Plan**:
    1. Add a `VerifyAttempts` counter (and a `rowversion`) to the OTP record (a dedicated `OtpChallenge` entity is best; it also stops the OTP being stored in `Notification`). Increment it on every failed verify. After 5 failures, invalidate the code (`Canceled = true`) and return `Result.Unauthorized`.
    2. Consume the code with a conditional update (`ExecuteUpdateAsync(... where Id=@id and Canceled=0)` and check that 1 row changed), so one code cannot be redeemed twice.
    3. Generate OTPs with `RandomNumberGenerator.GetInt32(100000, 1000000)` (6 digits). Store a hash of the code, not plaintext.
    4. Add an `AuthPolicy` fixed/sliding-window limiter partitioned by IP + mobile/username. Apply `[EnableRateLimiting("AuthPolicy")]` to `AuthenticationController`.
    5. Return `Result.Unauthorized`/`Result.Invalid` instead of generic `Failed` so the status mapping works.
  - **Web Forms Frontend Impact**: `Breaking Change` — `Panels/Customer/CustomerLogin.aspx` will receive HTTP 429 (plain JSON `{"error":...}`, not `Result`) once throttled. Its `error:` callback must show a message. A 6-digit OTP needs the input `maxlength` raised.
  - **Merged duplicates**: also reported as SEC-I01.
  - **Merged detail**: Also from SEC-I01: the IP used for OTP rate limits is taken from the request body (use `HttpContext.Connection.RemoteIpAddress` behind `ForwardedHeaders`), and the public-API limiter is bypassable by rotating `x-api-key` (see SEC-S02).

  - **Status**: ✅ **Resolved 2026-11-11.** (1) Attempt cap: new column `Notification.OTPVerifyAttempts` (migration `OtpVerifyAttempts`, additive, NOT NULL default 0). New port `Application/Common/Interfaces/IOtpChallengeStore` → `Persistence/Repositories/OtpChallengeStore`: `TryRegisterAttemptAsync` = one `UPDATE … SET attempts = attempts + 1 WHERE Id/TenantId AND !Canceled AND attempts < 5`, run **before** the code is compared, so parallel guesses can never exceed 5 per code. (2) `TryConsumeAsync` = conditional `UPDATE … WHERE !Canceled` checked for 1 row, so a code is redeemed once. `VerifyOTP` reads the OTP with `AsNoTracking` + an explicit `TenantId` predicate (the `Notification` filter gap is SEC-DB01). (3) `OtpPolicy.NewCode()` = `RandomNumberGenerator.GetInt32(100000, 1000000)` (6 digits; the shared `static Random` is gone). (4) `RateLimitPolicies.Auth`: sliding window per **connection IP**, shared by all `Authentication/*` actions (class-level `[EnableRateLimiting]`), configurable via `RateLimiting:Auth` (`AuthRateLimitOptions`, default 20 / 60 s, `ValidateOnStart`). `SendCustomerOTP` now records `HttpContext.Connection.RemoteIpAddress` instead of the body value (SEC-I01). 429 responses are RFC 7807 with a Persian `title` (shown by `apiErrorMessage` on CustomerLogin/Login) and the legacy `error` member kept for public-API clients. (5) OTP failures are `Result.Invalid` (400 once `MapFailuresToHttpStatusCodes` is enabled; the pages already handle envelope 4xx). Tests: `Security/OtpProtectionTests` (code range, policy wiring, options binding/validation) + opt-in `Integration/OtpChallengeStoreIntegrationTests` (40 parallel attempts ⇒ exactly 5 granted; 10 parallel consumes ⇒ 1; wrong tenant rejected), run green against the local DB. Verified live: 21st auth request within a minute → 429 ProblemDetails; other endpoints unaffected. Frontend: no change needed (OTP input has no maxlength; the 120 s timer is unchanged). **Not done / follow-ups:** hashing the stored code — pointless while `Notification.Text` holds the SMS text with the code (move OTPs to a dedicated table together with SEC-N05/SEC-DB01); per-account lockout for staff `Login` (needs a `User` column — only the per-IP limit applies today); captcha still uses `System.Random` and can be reused (SEC-A05/SEC-A06); no `ForwardedHeaders` — if the API is ever put behind a reverse proxy/CDN, all clients would share one IP budget. The end-to-end OTP flow (send → 5 wrong → locked → new code → redeem once) was **not** exercised live: that script was blocked by the session permission policy, so it is covered only by the integration tests.
- [x] **[SEC-D02]**: `ProjectCheckListItem` has no tenant and checklist queries ignore `ProjectId`, so checklists are shared and corrupted across projects and tenants
  - **Priority & Layer**: CRITICAL — Domain (entity design) + Application
  - **Files & Lines**: `Studio.Domain/Entities/Projects/ProjectCheckListItem.cs` (plain class, no `TenantId`, polymorphic `ParentId` "can be projectid / designerStepId / editorStepId"); `Studio.Application/Features/ProjectWorker/Command/WorkerCheckListDone/WorkerCheckListDoneCommandHandler.cs` L27-37; `Studio.Application/Features/ProjectWorker/Command/ChangeStep/ChangeProjectWorkerStepCommandHandler.cs` L252-274; `Studio.Application/Features/BasicInfo/Commands/CreateSubItems/CreateSubItemsCommandHandler.cs` L54
  - **Problem Analysis**: (a) `ChangeProjectWorkerStepCommandHandler` loads `ProjectCheckListItems.Where(x => x.ParentId == currentStep.Id)` with no `ProjectId`. Once any project has checklist rows for a step, every later project moving through that step reuses them and never gets its own checklist. (b) `WorkerCheckListDoneCommandHandler` loads `Where(CheckListCategory == request.Category && ParentId == request.CurrentStep)`, again with no `ProjectId`, then sets `IsDone/DoneById/DoneTime` on every row: all projects' checklists for that step are ticked or unticked by one worker. (c) `CurrentStep` comes from the client and the entity has no `TenantId`, no query filter, and is not a `BaseTenantEntity`. A user who sends another tenant's step id (and matching sub-item ids) therefore modifies that tenant's checklist rows, and `TenantIntegrityInterceptor` does not see the change. This is data corruption plus a cross-tenant write, against the multi-tenancy guardrails ("every tenant-owned entity derives from BaseTenantEntity"; "interceptors must reject cross-tenant writes").
  - **Exact Refactoring Plan**:
    1. Make `ProjectCheckListItem : BaseTenantEntity` (or `BaseEntity` if soft-delete is wanted) and add the migration: add a `TenantId` column, backfill from `Projects.TenantId` via `ProjectId`, add the FK and the `IX_ProjectCheckListItem_TenantId_ProjectId_ParentId` index. Add a query filter in `StudioDbContext.QueryFilters.cs`.
    2. Replace the polymorphic `ParentId` with an explicit `StepItemId` (FK to `Item`) and keep `ProjectId` as the owner. Document the meaning, or rename it in the same migration.
    3. Add `x.ProjectId == project.Id` to both queries (ChangeStep L252, WorkerCheckListDone L27) and to the `CreateSubItems` usage check if it is meant to be per project.
    4. In `WorkerCheckListDone`, check that `request.CurrentStep` equals the project's current step for `request.Category` (`project.DesignerStepId` / `EditorStepId` / `AlbumDesignerStepId`); otherwise `Result.Forbidden`.
    5. Data fix: write a one-off script that splits shared rows per project (re-create checklist rows for projects currently on a step whose rows belong to another project).
    6. Add tests: two projects on the same step have independent checklists; a foreign step id is rejected.
  - **Web Forms Frontend Impact**: None (Internal refactor). Same routes and payload; behaviour becomes per project.
  - **Merged duplicates**: also reported as PERSIST-01.
  - **Merged detail**: Also from PERSIST-01: no EF filter can scope this entity today; existing rows are probably already cross-linked, so plan a data-repair script before adding `ProjectId`/`TenantId` predicates.

  - **Status**: ✅ **Resolved 2026-11-11.** (1) `ProjectCheckListItem : BaseTenantEntity` (TenantId + CreatedById/CreationTime, `SetCreatableEntityConfig`), tenant query filter in `StudioDbContext.QueryFilters.cs`, so `TenantIntegrityInterceptor` now stamps/rejects its writes. Migration `ProjectCheckListItemTenant`: adds the columns, **backfills** `TenantId` from the owning project and `CreatedById/CreationTime` from the last tick (else the project), aborts with `THROW` if any row is left unset, then adds the FK and `IX_ProjectCheckListItem_ProjectId_ParentId`. Backfill verified on the local DB with two sample rows (never ticked / ticked → tenant 2, creator and time as expected). (2) `ParentId` kept but documented as the **step item id** (renaming it would be churn with no behaviour gain). (3) New `Features/ProjectWorker/ProjectStepCheckList` (`ForProjectStep(projectId, stepId)`, `CurrentStepOf`, `LoadOrCreateAsync`) used by both `ChangeProjectWorkerStep` and `WorkerCheckListDone`: lookups are by project **and** step; a project gets its own copy of the step's checklist from the step's **active** sub-items (via the `SubItems` navigation — `Item.ParentId` is the hall→location link). `CreateSubItems`' usage check stays global on purpose (a sub-item used by any project is kept). (4) `WorkerCheckListDone`: unknown project → `NotFound`; non-worker category → `Invalid`; `CurrentStep` must equal the project's current step (or the first step when the project has none — the same rule `ChangeStep` uses) → otherwise `Conflict` — this also blocks forged/foreign step ids; a checklist row missing from the request → `Invalid` (was a 500 from `Single`). (5) **Data repair: not needed.** Stored `IsDone` never gates a move without a fresh submission (`ChangeStep` shows the list unticked, `WorkerCheckListDone` overwrites every row from the request), and projects that never got rows now get their own on first use. Only the *history* (`DoneById/DoneTime`) on the rows of the first project per step may name a worker of another project; to clear it, run (owner decision, not executed): `UPDATE base.ProjectCheckListItem SET IsDone = 0, DoneById = NULL, DoneTime = NULL WHERE CheckListCategory IN (2, 3, 4)` (designer / editor / album steps; 1 = the project-level checklist, leave it). (6) Tests: `Tenancy/ProjectCheckListTenancyTests` (tenant entity + filter, SQL keyed by project/step/tenant, interceptor stamp/reject, step mapping, and a guard that every `BaseTenantEntity` has a query filter except the open SEC-DB01 pair). Live (local API): forged step → `Conflict`, unknown project → `NotFound`, no rows written. **Not done:** `TargetStep` is still not validated against the step rules (SEC-F03); the "show checklist" response still reports `IsDone = false` for every row (unchanged UI contract).
- [x] **[SEC-DB01]**: `Notification` and `CustomerFileReaction` (both `BaseEntity`) have no tenant / soft-delete query filter, so another tenant can resend SMS
  - **Priority & Layer**: CRITICAL — Persistence (root cause) / Application (exploit path)
  - **Files & Lines**: `Studio.Infrastructure.Persistence/StudioDbContext.QueryFilters.cs` `ApplyGlobalQueryFilters` (L23-68: neither entity is listed); exploit: `Studio.Application/Features/Notification/Commands/RetrySendNotification/RetrySendNotificationCommandHandler.cs` L15-27; also unfiltered reads in `Features/Authentication/Commands/VerifyOTP/VerifyOTPCommandHandler.cs` L56, `Features/Projects/Queries/GetProject/GetProjectQueryHandler.cs` L181, `Features/Projects/Commands/SaveCustomerReactions/SaveCustomerReactionsCommandHandler.cs` L44, `Features/Projects/Queries/GetCustomerProjects/GetCustomerProjectsQueryHandler.cs` L69
  - **Problem Analysis**: Every other `BaseEntity` gets `TenantId == CurrentTenantId && Deleted == false`. `Notification` and `CustomerFileReaction` do not. `RetrySendNotification` loads `uow.Notifications.Where(FailedTime != null && request.Ids.Contains(Id))` with no tenant predicate. It then calls `smsSender.SendSmsAsync(notification.TenantId, notification.Mobile, notification.Text)`. A user of tenant A can pass sequential ids belonging to tenant B, and the system sends tenant B's SMS text to tenant B's customers on tenant B's SMS credit. `TenantIntegrityInterceptor` only throws at `SaveChangesAsync`, after the SMS has already gone out. The same missing filter means soft-deleted notifications and reactions also come back (the reactions handler soft-deletes rows, and `GetCustomerProjects` still reads them). This breaks CLAUDE.md "Every tenant-owned entity derives from `BaseTenantEntity`; tenant filters must evaluate the current request's tenant".
  - **Exact Refactoring Plan**:
    1. Add `modelBuilder.Entity<Notification>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);` and the same for `CustomerFileReaction`.
    2. Audit the callers that need cross-tenant access, such as background SMS workers (`Studio.Infrastructure/BackgroundServices/Notifications/*`). Switch them to `uow.UseTenant(id)` per tenant, or to explicit `IgnoreQueryFilters()` with an explicit `TenantId` predicate.
    3. `GetNotificationsQueryHandler` already does `IgnoreQueryFilters()` plus a manual tenant predicate. Simplify it to rely on the filter.
    4. Add a unit test, in the style of the existing query-filter tests, asserting that every non-abstract `BaseTenantEntity` in the model has a query filter. This prevents the regression from coming back.
  - **Web Forms Frontend Impact**: None (Internal refactor). Cross-tenant ids now return "not found" or are skipped.
  - **Merged duplicates**: also reported as SEC-D01, SEC-N02.

  - **Status**: ✅ **Resolved 2026-11-11.** (1) `StudioDbContext.QueryFilters.cs`: `Notification` and `CustomerFileReaction` get `TenantId == CurrentTenantId && Deleted == false`, so `RetrySendNotification` can only load (and re-send) the request tenant's notifications; cross-tenant ids are silently skipped. (2) Cross-tenant/system-scope readers audited: every `Notification` writer only adds rows; the only out-of-request read, the duplicate check in `BirthdaySmsSenderWorker`, runs with tenant scope 0 and would have matched nothing → **birthday SMS re-sent on every loop**; it now uses `IgnoreQueryFilters()` + `TenantId == person.TenantId` and still counts soft-deleted rows as sent. `OtpChallengeStore` (explicit-tenant port from SEC-A02) also bypasses the filter and adds `!Deleted`, so it works from any context scope. No navigation collections point to either entity; no raw SQL reads them (only the legacy data-migration script). (3) `GetNotificationsQueryHandler` now relies on the filter (removed `IgnoreQueryFilters()` + manual predicate and the unused `ICurrentTenantService`). (4) Side effects, both fixes: `SaveCustomerReactions` no longer re-stamps already-deleted reactions; `GetCustomerProjects` no longer loads deleted ones. (5) Tests: `Tenancy/NotificationTenancyTests` (generated SQL carries tenant + soft-delete predicates for both entities, RetrySend query shape) and the guard in `ProjectCheckListTenancyTests` now requires **every** `BaseTenantEntity` to have a filter (known-gap list is empty). 120/120 unit + 4/4 integration (local SQL Server) pass; live: the SMS log returns exactly tenant 2's live rows. No migration (filters are not schema). **Not covered:** entities that carry `TenantId` without deriving `BaseTenantEntity` (`AuthKey`, `OTPRateLimit`, `Permission`, `Setting`, `ShortUrl`) are outside this guard — see DOM-01 / SEC-A04 / SEC-N06. `RetrySendNotification` live exploit was not replayed on purpose (dev data may contain real mobiles).
- [x] **[SEC-S01]**: Anonymous online booking trusts client-supplied deposit amount and attaches bookings to any existing family by mobile (no identity proof)
  - **Priority & Layer**: CRITICAL — Application (+ Api public surface)
  - **Files & Lines**: `Studio.Application/Features/Schedules/Commands/CreateApointment/CreateApointmentHandler.cs` (`Handle`, L66-70 family lookup, L162-176 `Transaction` with `BesPrice = request.DepositPrice`); `CreateApointmentCommand.cs` (`DepositPrice`); `Studio.Api/Controllers/Public/ScheduleController.cs` (`[AllowAnonymous]` via `PublicBaseController`, auth = tenant `x-api-key` only)
  - **Problem Analysis**: The public `POST api/public/schedule/appointments` endpoint (1) writes a `PayRegards.ScheduleDeposit` transaction whose amount is whatever the caller sends, with no payment-gateway verification — a forged "deposit paid" record lands in the family ledger (`GetFamilyFinancialInfoForTrackingModal` counts `ScheduleDeposit` as payment; `GetAllSchedules.IsDepositPaid` flips true); (2) looks up the family by `Father.Mobile == Mobile || Mother.Mobile == Mobile` with no OTP/ownership proof, so anyone holding the API key (typically embedded in a tenant website) can book under, and post deposits to, another customer's family and trigger SMS to them. It also stamps `CreatedById = SeedConstants.AdminId`. Violates "business rules in handlers", "tenant/identity from validated credentials" and financial integrity. Needs confirmation: whether the calling website verifies payment before calling — even so, the API must not accept an amount from the client.
  - **Exact Refactoring Plan**: 1. Remove `DepositPrice` from the public command; create the deposit `Transaction` only from a verified gateway callback (existing payment flow) or from a server-side tenant setting. 2. Require an OTP-verified customer token (existing `SendCustomerOTP` flow) and bind the booking to the family resolved from that token, not from a raw mobile. 3. Use a dedicated "online booking" system user instead of `AdminId`. 4. Add an integration test: anonymous request with arbitrary amount/mobile must not create a transaction on an existing family.
  - **Web Forms Frontend Impact**: `Breaking Change` — public appointment JSON contract changes (no `depositPrice`, OTP token required). Not used by the Web Forms admin pages; affects the tenant public website client.

  - **Status**: ✅ **Resolved 2026-11-11** (owner decisions: deposit "never trust it", identity "keep, flag it"; tenant websites keep the `x-api-key` server-side). (1) `CreateApointmentHandler` no longer creates the `PayRegards.ScheduleDeposit` transaction nor the `CreateTransactionEvent` ("deposit received" SMS). The booking's description now starts with an unverified-online-booking marker and, when `depositPrice > 0`, the claimed amount "not posted to the ledger; record it from Payments after verification" (`OnlineBookingNote`). Staff record real deposits through the normal Pay flow or our verified gateway link. (2) Bookings still attach to an existing family by mobile (contract unchanged), but are visibly flagged as unverified. (3) Validator: `depositPrice >= 0`; `desc` ≤ 3500 chars (the note + desc fits `Schedule.Description` nvarchar(4000)). (4) Verified: online bookings get no deposit-reminder/expiry schedules (those are created only by `CreatePaymentNotification` when staff send a pay link), so the missing deposit row does **not** trigger auto-cancellation. Tests: `Security/OnlineBookingTests` (note, validator) + opt-in `Integration/OnlineBookingIntegrationTests` (real handler on SQL Server, existing family, claimed deposit 987,654,321 ⇒ booking on that family, **0** ledger rows, note present; cleaned up). **Behaviour change (not a JSON change):** online bookings now show "deposit not paid" until staff confirm it; `GetAllSchedules.IsDepositPaid` stays false for them. **Not done:** dedicated "online booking" system user (still `SeedConstants.AdminId`); OTP-bound identity (rejected by owner as breaking); the catch block still returns `ex.Message` (APP-204); `family.Father/Mother` are not loaded for existing families, so the booking SMS only reaches newly created ones (pre-existing).
### Application — Invoices, Transactions, Costs, Products, Project Workers

- [x] **[APP-300]**: Customer-panel online payments crash after the gateway confirms them, so the ledger is never credited
  - **Priority & Layer**: CRITICAL — Application (Transactions)
  - **Files & Lines**: `Studio.Application/Features/Transactions/Commands/OnlinePaymentSetResult/OnlinePaymentSetResultCommandHandler.cs` `Handle` L108-129 (`onlinePayment.ShortUrl.ShortUrlType`); `Transactions/Commands/CustomerCreateOnlinePayment/CustomerCreateOnlinePaymentCommandHandler.cs` L89-96 (`shortUrlId: null`)
  - **Problem Analysis**: `CustomerCreateOnlinePaymentCommandHandler` (used by `Panels/Customer/CustomerPanel.aspx` → `PaymentGateway/CreateCustomerPayment`) creates an `OnlinePayment` with `ShortUrlId = null`. Its callback is the same `PayResult` page → `PaymentGateway/Result` → `OnlinePaymentSetResultCommandHandler`. That handler persists `VerifiedSuccess = true` (second `SaveChangesAsync`, L93), then builds the ledger `Transaction` and reads `onlinePayment.ShortUrl.ShortUrlType` (L124/L127). `ShortUrl` is null here, so it throws `NullReferenceException` and the request returns 500. The gateway has already captured the money, but no `Transaction` (BesPrice) row is written. Every later replay hits the early `if (onlinePayment.VerifiedSuccess)` return (L33) and tells the customer "already paid successfully", so the credit is lost for good. Every customer-panel payment takes this path. Violates "one command = one transaction" and leaves money data corrupt.
  - **Exact Refactoring Plan**:
    1. Derive the schedule/PayRegard with null-safety: `var isDeposit = onlinePayment.ShortUrl?.ShortUrlType == ShortUrlTypes.ScheduleDeposit;` and `ScheduleId = isDeposit ? onlinePayment.ShortUrl!.TypeEntityId : null`.
    2. Better: store `PayRegard`/`ScheduleId` on `OnlinePayment` when it is created, so the callback does not depend on `ShortUrl`.
    3. Write a repair script/query for existing rows: `OnlinePayments WHERE VerifiedSuccess = 1 AND NOT EXISTS (Transactions WHERE OnlinePaymentId = op.Id)`. Create the missing ledger rows after manual review.
    4. Add an integration test for the customer-panel flow (ShortUrlId null) through verify.
  - **Web Forms Frontend Impact**: None (Internal refactor)

  - **Status**: ✅ **Resolved 2026-11-11.** (1) New `Features/Transactions/OnlinePaymentPurpose.Resolve(shortUrl)`: no link (customer panel) or a non-deposit link ⇒ `PayRegards.CustomerPay`, no schedule; a `ScheduleDeposit` link ⇒ `ScheduleDeposit` + its schedule. `OnlinePaymentSetResultCommandHandler` uses it instead of dereferencing `onlinePayment.ShortUrl`. (2) Plan step 2 (persist PayRegard/ScheduleId on `OnlinePayment`) **not done**: the null-safe resolver removes the crash without a schema change; worth doing together with SEC-D03 (`OnlinePayment` has no `TenantId`). (3) Repair: `Studio.Infrastructure.Persistence/Scripts/Repairs/APP-300_RepairStuckOnlinePayments.sql` — `@Apply = 0` lists verified payments with no ledger row (tenant, family, amount, gateway ref, customer panel vs link) for review against the gateway panel; `@Apply = 1` inserts the missing rows exactly as the fixed handler does (tenant from the family, Persian date via `FORMAT(...,'fa-IR')`, `TrackingCode` = gateway ref, description suffixed "ثبت اصلاحی APP-300"), in one transaction, idempotent, never recreates rows staff deleted, sends no SMS. Run in SSMS or `sqlcmd -f 65001` (UTF-8). Dry-run on the local DB in a rolled-back transaction: one stuck customer-panel payment ⇒ one correct ledger row; nothing left afterwards. The local DB has no online payments, so the production count is unknown — **run the report there**. (4) Tests: `Security/OnlinePaymentPurposeTests` + opt-in `Integration/CustomerPanelPaymentIntegrationTests` (real callback handler, fake approving gateway, no SMS: a customer-panel payment with no short link is credited to its family as `CustomerPay`). Verified the integration test **fails with the original NullReferenceException** on the old handler and passes on the fix. **Still open:** APP-301 (callback not idempotent/atomic — concurrent callbacks can double-credit, a failed final save still loses the credit), APP-302 (Toman amount), SEC-D03.
- [x] **[APP-301]**: The payment verification callback is neither idempotent nor atomic, so concurrent callbacks can credit twice and a failed save can lose the credit
  - **Priority & Layer**: CRITICAL — Application (Transactions) + Persistence (index)
  - **Files & Lines**: `Transactions/Commands/OnlinePaymentSetResult/OnlinePaymentSetResultCommandHandler.cs` `Handle` L23-60 (read → check → `VerifySuccess=true` save, result ignored), L75-93 (verify + save), L108-174 (ledger insert, 3rd save); `Studio.Infrastructure/Services/Payments/PG/ZarrinpalPG/ZarinpalPaymentGateway.cs` `VerifyAsync` (`success = d.Code == 100 || d.Code == 101`); `Studio.Infrastructure.Persistence/Configuration/TransactionConfig.cs` (no index on `OnlinePaymentId`)
  - **Problem Analysis**: The handler does check-then-act with no lock: it reads `VerifiedSuccess == false`, calls the gateway (a network round-trip of seconds), and only then writes. Two concurrent `PaymentGateway/Result` calls (PayResult page reload, double request, user back/refresh) both pass the check. Zarinpal answers the second verify with code 101 ("already verified"), and the adapter maps that to `FinalSuccess = true`. Both requests then insert a `Transaction` with `BesPrice = Price`, so the family is credited twice. No unique index on `Transaction.OnlinePaymentId` stops it. The handler also issues three separate `SaveChangesAsync` calls with no transaction, and the first save's result is ignored (L60). If the last save (ledger row) fails, `VerifiedSuccess` is already committed, and replays return "success" without ever creating the ledger row. `VerifySuccess` is hard-coded to `true` (L59) and `request.Status`/`request.Authority` are ignored (dead commented check, L52-55). This breaks CLAUDE.md: "Concurrency-sensitive invariants must be enforced by the database"; "check-then-act on shared resources runs under a lock in a transaction"; "one command = one transaction".
  - **Exact Refactoring Plan**:
    1. Add a migration with a filtered unique index `IX_Transactions_OnlinePaymentId` on `Transactions(OnlinePaymentId) WHERE OnlinePaymentId IS NOT NULL AND Deleted = 0`. Add the FK to `OnlinePayments` at the same time.
    2. Wrap the handler in `uow.ExecuteInTransactionAsync` and take `AcquireExclusiveLockAsync($"online-payment:{onlinePayment.Id}")` (`sp_getapplock`) before re-reading the row and checking `VerifiedSuccess`.
    3. Make the flow idempotent. If `VerifiedSuccess` is true but no ledger `Transaction` exists for `OnlinePaymentId`, create it instead of returning early. If it exists, return the stored result.
    4. Persist the verify outcome and the ledger row in ONE `SaveChangesAsync` inside the transaction. Dispatch `CreateTransactionEvent` after commit only.
    5. Treat Zarinpal code 101 as "already verified" (no new ledger row) by adding `AlreadyVerified` to `PGVerifyResponseData`, not as a fresh success.
    6. Remove the hard-coded `VerifySuccess = true` and either honour `Status` or drop the field. Handle the result of each save.
    7. Add an integration test: two parallel `OnlinePaymentSetResultCommand` calls on the same Guid → exactly one `Transaction`.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Merged duplicates**: also reported as INFRA-04, PERSIST-04.
  - **Merged detail**: Also from INFRA-04: Zarinpal code 101 (already verified) is treated as success by the adapter, and Novin never compares the confirmed amount. Also from PERSIST-04: the model has no `rowversion`/concurrency tokens anywhere; add a unique filtered index on `Transaction.OnlinePaymentId` as the DB-level guard.
  - **Status**: ✅ **Resolved 2026-11-11.** (1) `OnlinePaymentSetResultCommandHandler` runs in `uow.ExecuteInTransactionAsync` under `AcquireExclusiveLockAsync("online-payment:{guid}")` and re-reads the payment under the lock, so concurrent callbacks are serialized. (2) Idempotent: if any ledger row (incl. soft-deleted) exists for the payment, nothing is added; if the payment is verified but has no ledger row (earlier ledger failure / APP-300), the callback credits it **without** calling the gateway again. (3) **Deviation from plan step 4 (single save):** the gateway outcome is saved first, the ledger row second, inside the same transaction. If only the ledger insert fails, EF rolls back to its savepoint, the row is detached, the verified outcome commits and the customer sees "confirmed, posting delayed"; the next callback or the APP-300 repair script credits it. A single all-or-nothing save would discard the gateway confirmation, and a gateway that refuses a second confirm (Novin) would lose the money. (4) **Deviation from plan step 5:** Zarinpal code 101 ("already verified") is still treated as success. With the lock + ledger check + unique index it can no longer double-credit, and refusing it would strand a payment our first attempt verified but failed to save. (5) DB backstop: migration `TransactionOnlinePaymentUnique` — FK `Transaction.OnlinePaymentId → OnlinePayment` (Restrict) and unique filtered index `UX_Transaction_OnlinePaymentId` (`IS NOT NULL`, deleted rows included). The migration first THROWs a clear error if duplicates or orphans exist; `Scripts/Repairs/APP-301_DuplicateOnlinePaymentCredits.sql` (read-only) lists them. (6) "Payment received" event/SMS dispatched only after commit. Also: invalid `Transaction` id ⇒ `Invalid` (was a 500 from `Guid.Parse`); not-found ⇒ `NotFound`; first save result no longer ignored; `Code` parsed with `TryParse`; settings lookup keeps its explicit `TenantId` (`Setting` has no filter, DOM-01). (7) ⚠️ **Filtered unique indexes require `QUOTED_IDENTIFIER ON` for inserts.** EF/SqlClient and SSMS set it; plain `sqlcmd` does not (use `-I`), and the APP-300 repair script now sets it itself. The only DB module touching `Transaction` (`dbo.deleteall`) was created with it ON; filtered indexes already existed on Project/ProjectTime. (8) Tests (`Integration/CustomerPanelPaymentIntegrationTests`, real handler, fake gateway with a 300 ms round-trip, no SMS): 10 concurrent callbacks ⇒ exactly 1 ledger row and **1** gateway verify; a verified-but-uncredited payment ⇒ credited once over two callbacks, no gateway call. Both tests fail on the previous handler (9/10 callbacks error on the duplicate key; the stuck payment stays at 0 rows) and pass on the fix. Index proven in a rolled-back batch: second credit for the same payment rejected (error 2601). **Not done:** plan step 6 (`VerifySuccess` is still set to true on every callback; it only means "the gateway returned to us" and drives a legacy early-return); Novin amount comparison — its confirm response has no amount field (APP-302 covers amount checks); the gateway call runs inside the DB transaction (holds the lock for one round-trip; the 15 s lock timeout makes a concurrent duplicate fail with 500 if the gateway is slower than that).

---

## [HIGH]

### Security

- [x] **[SEC-A03]**: Secretary can escalate to Admin and take over Admin accounts (role, user and page-permission management have no hierarchy check)
  - **Priority & Layer**: HIGH — Application (Roles / Users / Permissions)
  - **Files & Lines**: `Features/Roles/Commands/AssignRole/AssignRoleCommandHandler.cs`; `Features/Users/Commands/UpdateUser/UpdateUserCommandHandler.cs` (password/username/Active of any user); `Features/Users/Commands/DeleteUser/DeleteUserCommandHandler.cs`; `Features/Permissions/Commands/CreatePermission/CreatePermissionCommandHandler.cs`; `Features/DataPermission/Commands/AssignDataPermission/AssignDataPermissionCommandHandler.cs`. All are exposed to `AuthRolesConstants.CoreStaffs` = Admin **and** Secretary.
  - **Problem Analysis**: Secretary is a lower role: `GetMenusHandler` gives Admin every page and limits Secretary to granted pages. Yet a Secretary can: assign `"Admin"` to herself or anyone (`AssignRole`; the validator's `AllRolesAreValid` always returns `true`); reset an Admin's password or username, or deactivate/delete the Admin (`UpdateUser`/`DeleteUser`); grant her own user-role every page (`CreatePermission`); and raise her own `DiscountPercent` (`AssignDataPermission`). Nothing stops a user from deleting or deactivating themselves or the last Admin either. CLAUDE.md: "policy-based authZ … instead of comparing user IDs"; business rules belong in the handlers or domain.
  - **Exact Refactoring Plan**:
    1. Add an Application service `IStaffAuthorizationService` (or domain rules on `User`/`UserRole`) with `CanManage(targetUser)` and `CanGrant(role)`. Only Admin may grant Admin, modify an Admin user, or change permissions. Nobody may change their own roles, permissions or discount.
    2. Call it at the top of the five handlers and return `Result.Forbidden(...)` on violation.
    3. Block deactivating, deleting or demoting the last active Admin of the tenant (`Result.Conflict`).
    4. Optionally split the API policy: `ManageUsers` = Admin only for AssignRole, CreatePermission and Assign*DataPermission.
    5. Add unit tests for each forbidden path.
  - **Web Forms Frontend Impact**: `Breaking Change` — Secretary users on `Personnel.aspx` get a failure (403 when `MapFailuresToHttpStatusCodes=true`, otherwise `success:false`) for these operations. The message is already shown through `ShowError(res.message)`.
  - **Merged duplicates**: also reported as SEC-I02.
  - **Status**: ✅ **Resolved 2026-11-12** (owner decision: "junior staff only"). (1) New `Features/Users/StaffManagement`: pure `StaffManagementRules` + scoped `IStaffManagementGuard` (loads active roles, active-admin count, pages, discounts). Rules: Admin manages everyone; a non-Admin (Secretary) manages only users holding neither Admin nor Secretary, cannot grant those roles, may **add** only pages she holds herself (pages the target already has may stay or be removed) and may **raise** a discount only up to her own for the same row (missing own row = 0%, as invoices treat it; keeping/lowering is always allowed). Nobody changes their own roles/permissions or deactivates/deletes themselves (own profile edits stay allowed). The last active Admin cannot be demoted, deactivated or deleted (`Conflict`). (2) Wired into `AssignRole`, `UpdateUser` (manage + deactivation check), `DeleteUser` (`NotFound` typed), `CreatePermission`, `AssignDataPermission` — `Result.Forbidden`/`Conflict`/`NotFound`. The user-role lookup is tenant-filtered, so a foreign tenant's `UserRoleId` now gets `NotFound` in both permission commands (partial SEC-A04). (3) `AssignRoleCommandValidator` now validates role names (was always true; numeric strings, "Unknown", wrong case rejected → 400); the handler parses once instead of `Enum.Parse` per comparison. (4) API: `DataPermissionController` (all `Assign*`) → `CoreStaffs` (was any staff token — a Designer could raise his own step permissions/discount). (5) Tests: `Security/StaffManagementRulesTests` (every allowed/forbidden path, last-admin matrix, page and discount rules, validator) + opt-in, **read-only** `Integration/StaffManagementGuardIntegrationTests` (real Secretary/Admin/junior of a tenant discovered in the DB). Live (local API): Secretary → make herself Admin / demote the Admin / grant Admin / delete the Admin / own pages / own 100% discount ⇒ all `Forbidden`; bogus role ⇒ 400; Designer → DataPermission ⇒ 403; DB unchanged. **Not done:** `User.MaxDiscountPriceAllow` is stored but never enforced anywhere, so no rule for it; a Secretary can still reset a junior's password and sign in as them — inherent in "junior staff only" (limited to pages/discounts she holds); `AssignDataPermission`'s `Remove(null)` bug (APP-003) and `Permission` tenant gaps (SEC-A04) remain.

- [x] **[SEC-A04]**: Cross-tenant page-permission writes and reads (`Permission` is not a tenant entity and has no query filter)
  - **Priority & Layer**: HIGH — Application (Permissions) / Persistence
  - **Files & Lines**: `Features/Permissions/Commands/CreatePermission/CreatePermissionCommandHandler.cs`; `Features/Permissions/Queries/GetPermissions/GetPermissionsHandler.cs` (`x.Permissions.Any(y => y.UserRoleId == request.UserRoleId)`); `Studio.Domain/Entities/Permissions/Permission.cs` (`: CreateableEntity`, not `BaseTenantEntity`); `Studio.Infrastructure.Persistence/StudioDbContext.QueryFilters.cs` (no `Permission` filter).
  - **Problem Analysis**: `CreatePermission` never checks that `request.UserRoleId` belongs to the current tenant. Because `Permission` is not a `BaseTenantEntity`, `TenantIntegrityInterceptor` skips it. A CoreStaff of tenant A can therefore insert rows with `TenantId = A` pointing at a `UserRole` of tenant B. Tenant B's `GetMenusHandler` (`x.Permissions.Any(y => y.UserRole.Id == userRoleId)`, unfiltered `Permission`) then shows those pages to the tenant-B user. `GetPermissions?UserRoleId=<B's id>` reads tenant B's grants. `PageIds` are not validated either. `RemoveRange(IQueryable)` enumerates synchronously, which is a sync DB call in an async handler (MIN-06 regression). This breaks CLAUDE.md: "Every tenant-owned entity derives from `BaseTenantEntity`", and the rule against cross-tenant writes.
  - **Exact Refactoring Plan**:
    1. Make `Permission` derive from `BaseTenantEntity`, add `HasQueryFilter(x => x.TenantId == CurrentTenantId)`, and add a migration if the base class changes columns.
    2. In `CreatePermission`, verify with `await uow.UserRoles.AnyAsync(x => x.Id == request.UserRoleId, ct)` (tenant-filtered) and return `Result.NotFound` otherwise. Validate `PageIds` against `uow.Pages`.
    3. Replace the delete-all + re-add with a diff, loaded with `ToListAsync(ct)` and removed with `RemoveRange(list)`.
    4. Apply the same `UserRole` ownership check to `AssignDataPermission` (`DataPermission` is tenant-stamped, but its `UserRoleId` FK is not checked) and to `GetPermissions`/`UserDataPermissions` queries.
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Status**: ✅ **Resolved 2026-11-12.** (1) `Permission : BaseTenantEntity` (it already had `TenantId` + creation columns — **no migration**, `has-pending-model-changes` clean) and `HasQueryFilter(x => x.TenantId == CurrentTenantId)`; `TenantIntegrityInterceptor` now stamps/rejects its writes. The filter also applies through `Page.Permissions`, so `GetMenus` and `GetPermissions` only see the request tenant's grants (a foreign `UserRoleId` shows nothing granted). (2) `CreatePermission`: user-role ownership comes from the SEC-A03 guard (tenant-filtered lookup ⇒ `NotFound`); page ids validated against `Pages` (`Invalid`); delete-all + re-add replaced by an async diff (`ToListAsync`), so unchanged grants keep their row and creation info (MIN-06 regression fixed). (3) `AssignDataPermission` ownership: SEC-A03 guard (same `NotFound`); `DataPermission` was already tenant-filtered, so `UserDataPermissions` reads were already scoped. (4) Existing injected rows: `Scripts/Repairs/SEC-A04_CrossTenantPagePermissions.sql` lists (`@Apply = 0`) / deletes (`@Apply = 1`) permissions whose tenant differs from their user-role's tenant; 0 rows locally. (5) Tests: `Tenancy/PermissionTenancyTests` (tenant entity + filter, menu and editor query SQL carry the tenant predicate, interceptor stamp/reject); the SEC-D02 guard now also covers `Permission`. Live (local API, Admin of tenant 2): tenant-3 user-role ⇒ `NotFound`; unknown page ⇒ `Validation`; grant 1,2 ⇒ rows stamped tenant 2; narrow to 2 ⇒ the page-2 row is kept (same Id), page 1 removed; clear ⇒ 0 rows (DB back to its original state).

- [x] **[SEC-A05]**: One captcha can be reused for unlimited mobile-number enumeration in `SendCustomerOTP`
  - **Priority & Layer**: HIGH — Application (Authentication)
  - **Files & Lines**: `Features/Authentication/Commands/SendCustomerOTP/SendCustomerOTPCommandHandler.cs` lines 31-33 (captcha marked used in memory), 43-55 and 107-110 (early `return` without save), 113-128 (rate-limit row created only for registered numbers); `Features/Authentication/Commands/ValidateCaptcha/ValidateCaptchaCommandHandler.cs`.
  - **Problem Analysis**: `authKey.Authenticated = true` is only saved on paths that reach a later `SaveChangesAsync`. When the number is unregistered, blocked or must wait, the handler returns before saving, so the captcha stays valid for its 10 minutes. The response says "شماره موبایل شما در سیستم ثبت نشده!". With one solved captcha, an attacker can test any number of mobiles and learn which ones are customers. Unregistered numbers never get a rate-limit row. Captcha guesses are unlimited (a wrong code does not consume it), the captcha is not bound to tenant or IP (`AuthKey` has no filter), and `IpAddress` comes from the request body (`CustomerLogin.aspx` sends `ipAddress: ''`), so the stored value can be spoofed. Concurrent requests also bypass the check-then-update rate limit (no lock). The shouldBlock save result is ignored.
  - **Exact Refactoring Plan**:
    1. Consume the captcha atomically and first: `ExecuteUpdateAsync(a => a.Id == id && !a.Authenticated && a.ExpirationTime > now)` and check that 1 row changed. A wrong code also consumes it (one attempt per captcha).
    2. Return the same generic success message whether or not the mobile is registered, and send an SMS only when it is.
    3. Create or update the `OTPRateLimit` row for every requested number, and run the rate-limit check-then-update under `AcquireExclusiveLockAsync($"otp:{mobile}")` inside `ExecuteInTransactionAsync`.
    4. Take the IP from `HttpContext.Connection.RemoteIpAddress` in the controller (drop it from the body contract), and bind the captcha to tenant and IP.
    5. Make the Families lookups deterministic (`OrderBy(x => x.Id)`) and share them between `SendCustomerOTP` and `VerifyOTP`. Today both use `FirstOrDefault` without ordering, so a mobile stored on several families can resolve to different persons. (Needs confirmation: whether duplicate mobiles exist in data.)
  - **Web Forms Frontend Impact**: `Breaking Change` (minor) — `CustomerLogin.aspx` no longer sees the "not registered" message. The `ipAddress` field becomes ignored (not breaking).
  - **Status**: ✅ **Resolved 2026-11-12.** (1) New port `ICaptchaStore` → `Persistence/Repositories/CaptchaStore`: one conditional `UPDATE … WHERE Id/TenantId AND !Authenticated AND ExpirationTime > now` consumes the captcha **before** the code is compared (constant-time), so each captcha allows exactly one attempt, right or wrong, and cannot be replayed concurrently; tenant-bound. Used by `SendCustomerOTP` and `ValidateCaptcha` (unused by the frontend, kept). Not bound to the client IP on purpose: mobile carriers rotate addresses, which would reject real customers; the per-IP `AuthPolicy` limiter (SEC-A02) covers floods. (2) No enumeration: `SendCustomerOTP` answers "if this number is registered, a code was sent" for every number and sends an SMS only to customers; `VerifyOTP` gives one failure message for unknown number / no code / used / expired / wrong / out of attempts (the old "not sent yet", "used", "expired", "too many attempts" messages only existed for registered numbers). (3) The per-mobile rate limit now runs for **every** requested number, under `AcquireExclusiveLockAsync("otp-send:{tenant}:{mobile}")` in `ExecuteInTransactionAsync`, and its decision is committed even when it refuses (the old code returned before saving on several paths, and the block-save result was ignored); explicit `TenantId` predicate (`OTPRateLimit` has no filter, DOM-01). (4) New `PhoneExtentions.NormalizeMobile()` (`09…`, `9…`, `+989…`, `00989…` → `09xxxxxxxxx`) applied before lookups and throttling in both commands — different spellings of one number can no longer dodge the limit, and customers typing `+98…` are now found. (5) New shared `Features/Authentication/CustomerByMobile` (deterministic: oldest family's father, then mother) used by both commands, so send and verify always resolve the same person. (6) IP: taken from the connection since SEC-A02. Tests: `Security/MobileNormalizationTests`; opt-in `Integration/CaptchaStoreIntegrationTests` (wrong guess burns the captcha; 10 parallel correct submissions ⇒ 1 success; foreign tenant rejected; rows cleaned). **Frontend:** `CustomerLogin.aspx` shows the server message, so unregistered numbers now see the generic "code sent" text and proceed to the code step (no SMS arrives); no code change needed.

- [x] **[SEC-A06]**: OTP and captcha codes come from a shared, non-cryptographic `System.Random`
  - **Priority & Layer**: HIGH — Application (Authentication)
  - **Files & Lines**: `Features/Authentication/Commands/SendCustomerOTP/SendCustomerOTPCommandHandler.cs` line 11 (`private static Random rnd`), line 148; `Features/Authentication/Commands/GenerateCaptcha/GenerateCaptchaCommandHandler.cs` line 13 (`private static Random _random`), lines 18, 63-77.
  - **Problem Analysis**: The codes are secrets that authenticate a user, but they come from a predictable PRNG. The `Random` instances are static and shared across threads, and `System.Random` is not thread-safe. Concurrent use can corrupt its state; on .NET Framework the known failure mode is `Next(min,max)` returning `min`. Needs confirmation for the .NET 8 xoshiro implementation, but the docs call it unsupported. This is hidden static state, which CLAUDE.md disallows. The captcha handler also uses `System.Drawing` (Windows-only, GDI+, CA1416) inside Application and does not dispose `Font`/`Pen` objects.
  - **Exact Refactoring Plan**:
    1. Use `RandomNumberGenerator.GetInt32(...)` for OTP and captcha values. `Random.Shared` is fine only for noise drawing.
    2. Move captcha image rendering behind an `ICaptchaImageRenderer` port implemented in Infrastructure (ideally not `System.Drawing`, e.g. SkiaSharp/ImageSharp), and dispose the `Font`/`Pen` instances.
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Status**: ✅ **Resolved 2026-11-12.** (1) OTP codes: `OtpPolicy.NewCode()` (`RandomNumberGenerator`, SEC-A02). Captcha codes: `GenerateCaptchaCommandHandler.NewCode()` = `RandomNumberGenerator.GetInt32(100000, 1000000)`; the shared `static Random` fields are gone from both handlers. (2) Rendering moved behind the new port `ICaptchaImageRenderer` → `Studio.Infrastructure/Services/Captcha/GdiCaptchaImageRenderer` (`[SupportedOSPlatform("windows")]`, registered only when `OperatingSystem.IsWindows()`); `Font`, brushes and `Pen`s are now disposed (each call leaked one `Font` and 44 `Pen`s before). Visual noise uses `Random.Shared` (thread-safe; nothing secret depends on it). `System.Drawing.Common` moved from Application to Infrastructure, so Application has no imaging API any more; build warnings 80 → 60 (all of the handler's CA1416/CS8602). (3) Tests: `Security/CaptchaTests` (6-digit range, no repeats, concurrent generation stays well-distributed, renderer emits a JPEG data URI). Live: `Authentication/GenerateCaptcha` → 200, 6-digit tenant-bound key, image rendered. **Not done here:** a cross-platform renderer (SkiaSharp/ImageSharp) and reverting `Studio.Api` to `net8.0` — that is BUILD-02.

- [x] **[SEC-A07]**: Every new tenant is seeded with known default credentials `admin`/`1` and `m`/`1`
  - **Priority & Layer**: HIGH — Application (Tenants)
  - **Files & Lines**: `Features/Tenants/SeedData/TenantCreatedSeedData.cs` line 10 (`InitialPassword = "1"`), `InsertAdmin()` lines 208-234, `GetSecretary()` lines 236-262.
  - **Problem Analysis**: As soon as a tenant is created, anyone who knows the domain can log in as tenant Admin with `admin`/`1`. Nothing forces a password change. The comment "Must be changed after first login" is not enforced, and `ChangePassword` has no policy. This conflicts with the CLAUDE.md auth rules and the CRIT-10 intent: hashing a public constant gives no protection.
  - **Exact Refactoring Plan**:
    1. Add `AdminUserName`/`AdminPassword` (or generate a random one-time password with `RandomNumberGenerator`) to `CreateTenantCommand`. Return the generated password once in the result, or send it by SMS to `request.Mobile`.
    2. Do not seed the secretary account; let the Admin create staff.
    3. Add `User.MustChangePassword`. Login returns a restricted token or `Result.Forbidden` with a flag until the password changes.
    4. Audit existing tenants for users whose password still verifies against `"1"` (one-off script) and force a reset.
  - **Web Forms Frontend Impact**: `Breaking Change` — the SystemAdmin tenant-creation UI must display or deliver the generated credentials. A must-change-password flow needs a login page branch.
  - **Related**: SEC-DB02
  - **Status**: ✅ **Resolved 2026-11-12.** (1) `TenantCreatedSeedData`: the first Admin (`admin`) gets a random one-time password (`TenantAdminPassword.New()`: 14 characters from an unambiguous alphabet via `RandomNumberGenerator.GetString`, ≈ 81 bits), stored only as a PBKDF2 hash. The default secretary account (`m`/`1`) is no longer seeded — the Admin creates staff. (2) `CreateTenant` now returns `Result<CreateTenantResultDto>(TenantId, AdminUserName, AdminPassword)`; the password is shown exactly once. Duplicate domain → `Conflict`. **Contract change:** `Tenant/Create` `data` was the tenant id (an int, unused by the frontend), now an object. (3) Frontend `Panels/Admin/NewTenant.aspx` (separate repo, uncommitted): shows the admin user name and one-time password in an alert before opening `ManageTenants.aspx`, and no longer navigates away when the server answers `success: false` with HTTP 200 (a duplicate domain used to look like success). Inline scripts syntax-checked with Node; not exercised in a browser. (4) Existing tenants: `Scripts/Repairs/SEC-A07_DefaultPasswordAccounts.sql` (read-only) lists staff accounts still on a plaintext legacy password (the default "1" first) and the seeded `admin`/`m` accounts; on the local DB it finds 7 accounts still on "1". Salted hashes of "1" (tenants created after CRIT-10, before SEC-A07) cannot be detected in SQL — treat those tenants' `admin`/`m` users as suspect and have them change their password. (5) Tests: `Security/TenantAdminPasswordTests`. **Not done (deliberately):** a "must change password" flag — enforcing it needs a login-page branch and a restricted-token policy that cannot be tested here; a half-enforced flag would either lock new admins out or do nothing. Tracked with SEC-A08 (password policy / current-password check).

- [x] **[SEC-D03]**: `OnlinePayment` is tenant-owned but has no `TenantId`; payment lookups by Guid ignore the tenant
  - **Priority & Layer**: HIGH — Domain + Application
  - **Files & Lines**: `Studio.Domain/Entities/OnlinePayment.cs` (derives `CreateableEntity`, no `TenantId`); `Studio.Application/Features/Transactions/Commands/OnlinePaymentSetResult/OnlinePaymentSetResultCommandHandler.cs` L19-100; `Features/ShortUrl/Commands/UrlClickCommandHandler.cs` L78; `Features/Transactions/Commands/CreateOnlinePayment/CreateOnlinePaymentCommandHandler.cs` L83
  - **Problem Analysis**: An online payment belongs to a family and therefore to a tenant, but the entity has no tenant column, no query filter, and is invisible to `TenantIntegrityInterceptor`. `OnlinePaymentSetResultCommandHandler` (anonymous gateway callback) loads the payment by `Guid` only, writes `VerifyTime`, `VerifySuccess = true` and `VerifiedMessage` onto it (saved **before** the gateway verify), verifies with the **request tenant's** gateway settings, and on success creates a `Transaction { TenantId = currentTenant, FamilyId = onlinePayment.FamilyId }`. A callback replayed on another tenant's host therefore mutates a foreign tenant's payment row. A successful verify would also create a transaction in tenant B for tenant A's family, and the interceptor cannot detect it because `Transaction.TenantId` matches the scope. Needs confirmation: exploiting the transaction-creation path requires the other tenant's gateway to accept the authority (unlikely with different merchant ids), but the pre-verify state mutation is unconditional. This violates "every tenant-owned entity derives from BaseTenantEntity".
  - **Exact Refactoring Plan**:
    1. Change `OnlinePayment` to derive from `BaseTenantEntity`. Migration: add `TenantId`, backfill from `Families.TenantId`, add the FK/index and a query filter.
    2. Set `TenantId` in `CreateOnlinePaymentCommandHandler` / `CustomerCreateOnlinePaymentCommandHandler`. The interceptor fills it from scope otherwise.
    3. In `OnlinePaymentSetResultCommandHandler`, filter `x.Guid == guid && x.TenantId == tenantId`. Do not save `VerifySuccess = true` before the gateway result. Wrap the verify-then-transaction step in `ExecuteInTransactionAsync` with an app lock on the payment Guid so a double callback cannot create two transactions.
    4. Add encapsulated domain methods `OnlinePayment.MarkVerifying(DateTime)` and `OnlinePayment.ApplyVerifyResult(...)` so the state machine lives in the entity (see DOM-03).
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Status**: ✅ **Resolved 2026-11-12.** (1) `OnlinePayment : BaseTenantEntity` with tenant query filter (`StudioDbContext.QueryFilters.cs`) and `TenantId` column; new rows are stamped from the request scope by `TenantIntegrityInterceptor` (create-link and customer-panel payments both run in a tenant request). Migration `OnlinePaymentTenant`: adds `TenantId`, backfills it from the payment's family, and THROWs if any row cannot be placed. Applied locally. (2) The anonymous callback (`OnlinePaymentSetResultCommandHandler`) therefore only finds payments of the tenant it is called on; a foreign tenant gets `NotFound` before anything is written or the gateway is called. Plan step 3's other parts (no pre-verify state commit semantics issue, lock + transaction) were done in APP-301. All `OnlinePayments` reads run in tenant requests (callback, create-link, URL click) — no background job reads them. (3) Plan step 4 (`MarkVerifying`/`ApplyVerifyResult` domain methods) left to DOM-03 (anemic model refactor). (4) Tests: new `Integration/CustomerPanelPaymentIntegrationTests.Callback_on_another_tenant_cannot_find_or_touch_the_payment` (NotFound, 0 gateway calls, no ledger row, payment untouched); existing payment tests updated to insert `TenantId`; the SEC-D02 guard now covers `OnlinePayment`.

- [x] **[SEC-D04]**: `TenantContext.IsDemo` uses a hard-coded substring host check, and in "demo" the OTP is returned to the caller
  - **Priority & Layer**: HIGH — Shared + Application
  - **Files & Lines**: `Studio.Shared/Tenancy/TenantContext.cs` L15-28; consumer `Studio.Application/Features/Authentication/Commands/SendCustomerOTP/SendCustomerOTPCommandHandler.cs` L165-201
  - **Problem Analysis**: `IsDemo` is true when the tenant's stored `Domain` merely *contains* `"localhost"` or `"stage.studiomanagement.ir"`. When it is true, `SendCustomerOTP` skips the SMS, fakes a successful send, and returns `"کد تأیید برای حالت دیباگ : {otpCode}"` in the response body. Any tenant row whose domain contains those substrings (a dev or stage tenant left in the production DB, or a domain such as `mylocalhoststudio.ir`) lets an anonymous caller log in as any customer of that tenant from a mobile number alone. Environment decisions are business and security rules hidden in a Shared DTO, with magic hosts, which breaks "Shared: no logic with side effects", the Options-pattern rule ("no hardcoded values") and "never return OTPs/tokens".
  - **Exact Refactoring Plan**:
    1. Remove `IsDemo` from `TenantContext`.
    2. Add `OtpOptions { bool ReturnCodeInResponse; string[] DemoTenantDomains }` bound with `ValidateOnStart`, and allow `ReturnCodeInResponse` only when `IHostEnvironment.IsDevelopment()` (fail startup otherwise).
    3. In `SendCustomerOTP`, use the option with an exact, normalized host comparison (`OriginHost.Normalize`). Never include the code in the response outside Development.
    4. Add a unit test that a production environment never returns the code.
  - **Web Forms Frontend Impact**: None (Internal refactor). Stage testers will need the option enabled in the stage config.
  - **Merged duplicates**: also reported as SEC-A09.
  - **Status**: ✅ **Resolved 2026-11-12.** (1) `TenantContext.IsDemo` (substring match on the tenant's domain for `localhost` / `stage.studiomanagement.ir`) removed from Shared. (2) New `Features/Authentication/OtpDeliveryOptions` (`Authentication:Otp:ReturnCodeInResponse`), registered by `ConfigureServices.AddOtpDelivery()` with `ValidateOnStart` and a rule that it may only be `true` when `IHostEnvironment.IsDevelopment()` — any other environment refuses to start. `SendCustomerOTP` uses the option instead of the tenant's domain. `appsettings.Development.json` enables it, so local development behaves as before (the `Cors` block in that file was only re-indented). The plan's `DemoTenantDomains` list was not added: a per-tenant exception would recreate the same class of bug. (3) Tests: `Security/OtpDeliveryOptionsTests` (Production/Staging with the switch ⇒ startup validation fails; Development allowed; default sends SMS; `IsDemo` no longer exists). Verified the API still starts in Development. **Behaviour change:** the stage server now sends real OTP SMS (it used to show the code on screen because its domain matched).

- [x] **[SEC-F01]**: The invoice discount permission can be bypassed: no check without a project, no check on the absolute `DiscountPrice`, and no cap at 100%
  - **Priority & Layer**: HIGH — Application (Invoices) / Security (authorization)
  - **Files & Lines**: `Invoices/Commands/CreateInvoice/CreateInvoiceCommandHandler.cs` `Handle` L31-69, L106-113; `Invoices/Commands/UpdateInvoice/UpdateInvoiceCommandHandler.cs` L53-88, L123-130; `CreateInvoice/CreateInvoiceCommandValidator.cs` L13-14
  - **Problem Analysis**: The max-discount check (`DataPermission.DiscountPercent`) runs only when `request.DiscountPercent > 0 && ProjectId != null && Role != Admin`. A Secretary (CoreStaffs) can:
    - (a) create an invoice without `ProjectId` with any percent, including 100% and above;
    - (b) send `DiscountPercent = 0, DiscountPrice = <whole sum>`, because the absolute discount is never permission-checked;
    - (c) on Update, the check uses the stored `invoice.ProjectId`, so the same bypasses apply.
  - **Status**: ✅ **Resolved 2026-11-12.** New `Features/Invoices/InvoiceDiscountPolicy`, used by CreateInvoice and UpdateInvoice instead of the two copied permission blocks. (1) `Check`: percent in [0,100], amount ≥ 0, and the discount (percent or absolute) can never exceed the invoice total — so `FinalPrice` and the ledger credit cannot go negative, for admins too. For non-admins any discount is converted to an effective percent of the **computed** total (from the lines, not the client's `SumPrice`) and compared with the allowance → `Forbidden`. The absolute `DiscountPrice` path was never checked before. (2) `MaxAllowedPercentAsync`: invoice of a project ⇒ the **strictest** allowance over the project's types (a type without a permission row allows 0%; `CanView = false` forbids discounting); invoice without a project ⇒ the user-role's highest ProjectType allowance (0% if none) — previously unchecked. Decision: not "0% without a project" (stricter, but would silently stop secretaries discounting product-only invoices); this keeps the admin-configured ceilings in force everywhere. Update uses the stored `invoice.ProjectId`. (3) `CreateInvoiceCommandValidator`: `DiscountPercent` 0–100. (4) Tests: `Security/InvoiceDiscountPolicyTests` (amounts, ranges, above-total, percent and absolute caps, admin, zero total). Not verified live (dev DB has no discount permissions configured). **Behaviour change:** non-admin invoices that exceed the allowance — via no project, an absolute amount or >100% — now fail with the policy message (`Forbidden`/`Validation`).

    `SumDiscount` can exceed `SumPrice` and make `FinalPrice` negative, and the ledger gets a `BesPrice` credit larger than the invoice. Missing data-permission rows are treated as allowed (`Any(x => !x.CanView)` only checks existing rows). Business rules must live in Domain/Application (CLAUDE.md), and this one is incomplete.
  - **Exact Refactoring Plan**:
    1. Create a domain service `InvoiceDiscountPolicy.Validate(sumPrice, discountPercent, discountPrice, maxAllowedPercent)` that turns any absolute discount into an effective percent and compares it with the user's max. Return `Result.Forbidden` when it is exceeded.
    2. Resolve `maxAllowedPercent` for non-admins even when `ProjectId` is null (use a tenant default permission or 0). Treat missing permission rows as deny.
    3. Validator: `DiscountPercent` in [0,100]; `DiscountPrice >= 0`; at most one of the two > 0.
    4. Domain invariant: `0 <= SumDiscount <= SumPrice + TaxPrice`.
    5. Use the same policy from Create and Update (see APP-307).
  - **Web Forms Frontend Impact**: Breaking Change — invoice create/edit requests that exceed the user's discount allowance (no project, or absolute discount) now fail with 403/400 instead of succeeding.

- [x] **[SEC-F02]**: Any Secretary can hard-delete any ledger row, including gateway-verified online payments and system invoice rows, with no audit
  - **Priority & Layer**: HIGH — Application (Transactions) / Security (authorization)
  - **Files & Lines**: `Transactions/Commands/DeleteTransaction/DeletePaymentCommandHandler.cs` `Handle` L7-17; `Studio.Api/Controllers/PayController.cs` `Delete` (class-level `CoreStaffs` = Admin, Secretary)
  - **Problem Analysis**: `DeletePaymentCommand(id)` removes any `Transaction`, whatever its `PayRegard`. That includes `InvoicePrice`/`InvoiceDiscount` rows (wiping an invoice's debit while the invoice still exists) and rows with `OnlinePaymentId` (money actually received through the gateway). There is no ownership or business check and no change log. `Invoice/Delete` requires the `Admin` policy, but deleting the payment itself does not, which is inconsistent. The "not found" case returns `Result.Failed` rather than `Result.NotFound`.
  - **Exact Refactoring Plan**:
    1. Reject the delete for `PayRegard` in {InvoicePrice, InvoiceDiscount} (those are only changed through the invoice) and for `OnlinePaymentId != null`, with `Result.Conflict`/`Forbidden`.
    2. Require an Admin policy for payment deletion (`[Authorize(Policy = "Admin")]`), or a dedicated `Finance.DeletePayment` policy.
    3. Record an audit entry (who, amount, family) in the same transaction. Confirm soft delete is used (`Deleted` flag) and not a physical delete.
    4. Return `Result.NotFound` for a missing id.
  - **Web Forms Frontend Impact**: Breaking Change — Secretary users get 403 on `Pay/Delete`, and deleting system/online rows returns 409; the payment list page should hide the delete button for those rows.
  - **Status**: ✅ **Resolved 2026-11-12.** `DeletePaymentCommandHandler` + pure `PaymentDeletionRules`: (1) Admin only (`Result.Forbidden`). Enforced in the handler, not with an API attribute, because `ajaxAuthCall` logs the user out on a non-envelope 403 while it shows a failure envelope via `ShowError(res.message)` (FactorPaids.aspx does exactly that). (2) `InvoicePrice`/`InvoiceDiscount` rows are refused (`Conflict`) — they change only through the invoice. (3) Gateway-verified online payments (`OnlinePaymentId != null`) are refused for everyone (`Conflict`): the money was received, corrections are counter-entries (duplicate credits from before APP-301 are handled by its report script). (4) Confirmed the delete is a soft delete stamped with `DeletedById`/`DeletedTime` by `SoftDeleteInterceptor` — the row, amount and family remain as the audit trail; lookup is now tenant/soft-delete filtered (`FirstOrDefaultAsync` instead of `FindAsync`, which also returned already-deleted rows from the tracker). (5) Missing id ⇒ `NotFound`. Tests: `Security/PaymentDeletionRulesTests`. **Behaviour change:** Secretaries can no longer delete payments (they see the server message); nobody can delete invoice-generated or online-payment rows from the Payments page.

- [x] **[SEC-F03]**: `WorkerCheckListDone` has no authorization and accepts any target step, bypassing all step-transition rules
  - **Priority & Layer**: HIGH — Application (ProjectWorker) / Security
  - **Files & Lines**: `ProjectWorker/Command/WorkerCheckListDone/WorkerCheckListDoneCommandHandler.cs` `Handle` L23-67
  - **Problem Analysis**: `ChangeProjectWorkerStepCommandHandler` enforces assignment (`workerIds.Contains(UserId)`), `CanGoNext`/`CanGoPre`, and one-step-at-a-time. `WorkerCheckListDone` enforces none of these. Any DesignTeam/EditTeam user can post `{ProjectId, CurrentStep, TargetStep}` for any project and step. `CurrentStep` is never compared with the project's real step. When the checklist for `CurrentStep` is empty, `TrueForAll` returns true, so the project jumps straight to any `TargetStep`. Crash paths return 500: `request.Items.Single(...)` (L34) throws when an item is missing, `request.Items` null throws NRE, `SingleAsync` (L25) throws for an unknown project, and `steps.Single` (L65) throws for an invalid target step. The step is assigned (L42-47) before the target is validated against the user's allowed steps. The handler also returns `Result<ChangeProjectWorkerStepResult>.Failed` from a `Result` handler (L61).
  - **Exact Refactoring Plan**:
    1. Extract the transition rules from `ChangeProjectWorkerStepCommandHandler` into a reusable `ProjectStepTransitionPolicy` (assignment check, permissions, adjacency). Call it here before mutating.
    2. Verify `request.CurrentStep == project.<Category>StepId` (or first step when null), else `Result.Conflict`. Verify `TargetStep` is the next permitted step.
    3. Add a validator: `ProjectId > 0`, `Items` not null, `TargetStep > 0`. Use `FirstOrDefault` + `Result.Invalid` instead of `Single`.
    4. Load the project with `FirstOrDefaultAsync` → `Result.NotFound`.
  - **Web Forms Frontend Impact**: Breaking Change (behavioural) — requests that skip steps or come from non-assigned workers now return 400/403/409 on `ProjectWorker/*SetCheckListDone`.
  - **Related**: SEC-D02
  - **Status**: ✅ **Resolved 2026-11-12.** New `Features/ProjectWorker/ProjectStepTransition` (`AssignedWorkerIdsAsync`, `MayWorkOn`, `CheckForwardMove`). `WorkerCheckListDone` now checks everything **before** changing anything: unknown project ⇒ `NotFound`; non-worker category ⇒ `Invalid`; `CurrentStep` must be the project's real step (or the first step) ⇒ `Conflict` (from SEC-D02); the user's permission-filtered steps are loaded first; not assigned (and not core staff) ⇒ `Forbidden`; the target must be one of the user's steps, later than the current one, with "go next" allowed on the current step and every skipped step ⇒ `Invalid`/`Forbidden`; a missing checklist item ⇒ `Invalid`. The old order assigned the target step first and could commit it through the activity logger's save even when loading the steps failed (APP-001 side effect); `steps.Single(...)` (500 on an unknown target) is gone; the non-generic handler no longer returns `Result<ChangeProjectWorkerStepResult>`. The log line distinguishes "moved" from "checklist saved, not all done". `ChangeProjectWorkerStep` uses the shared `AssignedWorkerIdsAsync` (same queries); its own direction rules were left unchanged to avoid regressions. Tests: `Security/ProjectStepTransitionTests` (forward/backward, unknown target, invisible current step, go-next on current and skipped steps, assignment matrix).

- [x] **[SEC-I03]**: Kavenegar sender puts the API key, phone and OTP text in the URL and does not URL-encode the message
  - **Priority & Layer**: HIGH — Infrastructure (SMS)
  - **Files & Lines**: `Studio.Infrastructure/Services/Sms/KavenegarSmsSender.cs` L16-36, L68-81, L97, L102
  - **Problem Analysis**: The request is `GET v1/{apiKey}/sms/send.json?receptor=..&message=..`. At Information level the IHttpClientFactory `LogicalHandler` logs the full request URI, which contains the tenant's API key, the recipient phone and the OTP code. Production Serilog config is not committed; `appsettings.Development.json` sets `System: Warning`, so it is suppressed only in dev. This breaks CLAUDE.md "never log tokens/OTPs". The text is `HttpUtility.HtmlEncode`d instead of URL-encoded: `&` becomes `&amp;`, which splits the query string; `#` truncates the message; `+` becomes a space; recipients see entities like `&quot;`. `receiver`/`sender` are not escaped (parameter injection). `_logger.Error(JsonConvert.SerializeObject(result), "...", receiver)` passes JSON as the message template. Errors log full phone numbers. No `CancellationToken` reaches `GetAsync`/`ReadAsStringAsync`. `Failed(ex.Message)` / `StatusCode + content` flow into Result messages.
  - **Exact Refactoring Plan**:
    1. Use `POST v1/{key}/sms/send.json` with `FormUrlEncodedContent(receptor, sender, message)`, drop `HtmlEncode`, and pass `ct`.
    2. Register a typed/named client with `RemoveAllLoggers()` (or a redacting handler) so URIs are not logged. Use `ILogger<KavenegarSmsSender>` with masked phone numbers (`09xx***1234`).
    3. Return generic failure messages and log the details.
    4. Ops: rotate tenant Kavenegar keys if production logs captured them.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Merged duplicates**: also reported as SEC-N04.
  - **Status**: ✅ **Resolved 2026-11-12.** `KavenegarSmsSender` rewritten: (1) `POST v1/{key}/sms/send.json` with a `FormUrlEncodedContent` body (`receptor`, `sender`, `message`) — recipient and text (incl. OTPs) are no longer in a query string; the key stays a path segment because Kavenegar's API requires it there, now `Uri.EscapeDataString`'d. (2) Named client `Kavenegar` (`BaseAddress`, 15 s timeout) registered with `.RemoveAllLoggers()`, so `IHttpClientFactory` no longer logs the request URI. (3) `HtmlEncode` removed — `&`, `#`, `+`, quotes now arrive intact; receptor/sender are form-encoded (no parameter injection). (4) `ILogger<KavenegarSmsSender>` with structured templates and masked phones (`0912****567`); the JSON-as-template call is gone. (5) Network/HTTP failures return a generic message (details logged); Kavenegar's own status text (e.g. insufficient credit) is still returned because it is actionable for staff and contains no secret. (6) `CancellationToken` passed to `PostAsync`/`ReadAsStringAsync`; the circuit breaker is one static instance for network errors (it was re-created by every scoped instance into a shared static field). `messageid`/`date` widened to `long`. Tests: `Security/KavenegarSmsSenderTests` (POST + empty query + escaped key, special characters round-trip, provider vs HTTP error messages, masking). ⚠️ **Ops:** if production logs at Information level for `System.Net.Http`, they may contain past request URIs with tenant Kavenegar keys and OTPs — purge them and rotate the keys.

- [x] **[SEC-P02]**: `SaveCustomerReactions` IDOR: any customer can approve or reject photos of any project in the tenant
  - **Priority & Layer**: HIGH — Application (authorization)
  - **Files & Lines**: `Studio.Application/Features/Projects/Commands/SaveCustomerReactions/SaveCustomerReactionsCommandHandler.cs`, `Handle` lines 13-32
  - **Problem Analysis**: The comment says "Verify customer is associated with the project family", but the code only checks that a `Person` with `Id == currentUser.UserId` exists. It never checks `project.Family.FatherId/MotherId == customerId`. A customer can loop over `ProjectId` values and post approvals or rejections for other families' media, which can trigger delivery or design workflows. CLAUDE.md requires authorization decisions in handlers based on validated credentials.
  - **Exact Refactoring Plan**:
    1. Load the project with `AnyAsync(p => p.Id == request.ProjectId && (p.Family.FatherId == customerId || p.Family.MotherId == customerId))` and return `Result.NotFound` (to avoid an enumeration oracle) when it does not match.
    2. Apply the family `RequireSettlementForMediaApproval` rule here as well, as `GetCustomerProjects` does.
    3. Reject duplicates and overlap between `Approved` and `Rejected` in the validator (see APP-110). Use `Distinct()` before the count comparison.
    4. Stop setting `TenantId`, `CreationTime` and `CreatedById` by hand; the interceptors own them.
  - **Web Forms Frontend Impact**: None (`CustomerPanel.aspx` only posts its own projects).
  - **Status**: ✅ **Resolved 2026-11-12.** `SaveCustomerReactionsCommandHandler`: (1) the project is loaded only if its family's father or mother is the calling customer; otherwise `NotFound` (same answer as a missing project — no enumeration oracle). (2) The `RequireSettlementForMediaApproval` rule of `GetCustomerProjects` is enforced here too: a family that must settle first and still owes ⇒ `Forbidden` (the API could be called directly to skip the panel's rule). (3) File ids are de-duplicated before the photo count comparison; the validator rejects duplicate ids and ids that are both approved and rejected. (4) The manual `TenantId = person.TenantId` (and the extra `Person` query) removed — the interceptor stamps the tenant. Unauthenticated customer id ⇒ `Unauthorized`. Live (local API): foreign customer ⇒ `NotFound`; owner of an unsettled family ⇒ `Forbidden`; overlapping ids ⇒ 400; no reactions written.

- [x] **[SEC-P03]**: `CreateProjectsForDaySchedules` data-permission check compares `ProjectProjectType.Id` (always 0), so the check is bypassed
  - **Priority & Layer**: HIGH — Application (authorization)
  - **Files & Lines**: `Studio.Application/Features/Projects/Commands/CreateProjectsForDaySchedules/CreateProjectsForDaySchedulesCommand.cs`, `Handle` lines 133-155 (`project.ProjectProjectTypes.Select(x => x.Id).Contains(x.RowId)`)
  - **Problem Analysis**: For a new `ProjectProjectType`, `Id` is 0, so `projectTypeAccess` is always empty and a non-admin can create projects of types they are not allowed to use. The correct key is `ProjectTypeId` (= `schedule.PhotoTopicId`). The same `DataPermissions` query also runs again for every schedule inside the loop.
  - **Exact Refactoring Plan**:
    1. Before the loop, load the permissions once: `var denied = await uow.DataPermissions.Where(x => x.UserRoleId == userRoleId && x.Category == ProjectType && !x.CanView).Select(x => x.RowId).ToListAsync(ct)`.
    2. Check `schedulesWithoutProject.Any(s => denied.Contains(s.PhotoTopicId))` and return `Result<string>.Forbidden(...)` before opening the transaction.
    3. Extract a shared `IProjectTypePermissionChecker` used by Create, Update, Delete and this handler, so the logic cannot drift again (see SEC-P04).
  - **Web Forms Frontend Impact**: None.
  - **Status**: ✅ **Resolved 2026-11-12** (together with SEC-P04). `CreateProjectsForDaySchedules` now checks the project **type** (`schedule.PhotoTopicId`) through the shared `IProjectAccessService.CanUseProjectTypesAsync`; the old check compared `ProjectProjectType.Id` (0 for new rows) and never denied. The denied list is loaded once per request (cached in the scoped service) instead of once per schedule. A denied type rolls the transaction back and returns `Forbidden`.

- [x] **[SEC-P04]**: Project data-permission checks are inconsistent and fail open: Update ignores the project's current types, and read/status endpoints have no check at all
  - **Priority & Layer**: HIGH — Application (authorization)
  - **Files & Lines**: `UpdateProjectCommandHandler.Handle` lines 75-108 (checks only `request.ProjectTypeIds`); `GetProjectQueryHandler.Handle` lines 131-153 (check commented out: "javad goft felan dastresie monshi check nashe"); `GetAllProjectsWithDetailQueryHandler`, `GetAllProjectsQueryHandler`, `ChangeProjectStatusCommandHandler`, `FailedProjectCommandHandler`, `CheckListDoneCommandHandler`, `ProjectSendMessageCommandHandler`, `SendRulesMessageCommandHandler`, `CreateProjectLogCommandHandler` (no check); `CreateProjectCommandHandler` lines 66-87, `DeleteProjectCommandHandler` lines 35-56.
  - **Problem Analysis**: (a) Update validates only the *requested* types. A user without access to the project's *current* type can still edit it, for example by switching it to an allowed type. (b) Every check denies only when a `DataPermission` row exists with `CanView = false`. A missing row means allowed, which is how SEC-P01 and SEC-P03 become exploitable. Needs confirmation: is "no row = allowed" the intended product rule? (c) The same rule is copy-pasted in 4 handlers with different results: `Forbidden` in Create, `Failed` in Update and Delete (Delete returns `Result<long>.Failed` from a `Result` handler). Reads and status changes are not covered at all.
  - **Exact Refactoring Plan**:
    1. Create `IProjectAccessService.CanAccessProjectTypesAsync(IEnumerable<long> typeIds, ct)` and `CanAccessProjectAsync(projectId, ct)` in Application, returning a `Result` with `ErrorType.Forbidden`.
    2. In Update, check the union of the existing `ProjectProjectTypes` and `request.ProjectTypeIds`.
    3. Use the service in Get, ChangeStatus, Failed, CheckListDone, SendSms, SendRulesSms and CreateLog. Filter `GetAllProjectsWithDetail`/`GetAllProjects` with `!denied.Contains(type)` in SQL.
    4. Decide with the owner between deny-by-default and allow-by-default, and document it in the tracker.
  - **Web Forms Frontend Impact**: `Breaking Change` (behavioural) — restricted users will start getting 403/failed results or fewer rows on `ManageProject.aspx` and `AddEditProject.aspx`. JSON shape is unchanged.
  - **Status**: ✅ **Resolved 2026-11-12.** New `Features/Projects/ProjectAccess.cs`: scoped `IProjectAccessService` (`DeniedProjectTypeIdsAsync`, `CanUseProjectTypesAsync`, `CanAccessProjectAsync` → `NotFound`/`Forbidden`) + `WhereAccessible` list filter. (1) **Decision (plan step 4): explicit deny is kept** — a type is denied only when the user-role has a ProjectType `DataPermission` row with `CanView = false`; Admins are unrestricted; a missing row means allowed. Deny-by-default would remove every non-admin's access to all projects wherever permissions were never configured (the local DB has none). Documented on the service. (Discounts differ: missing row = 0%, SEC-F01.) (2) One rule everywhere: Create, Update, Delete and CreateProjectsForDaySchedules use the service instead of four copied blocks (which also returned `Failed`, `Forbidden` and a mistyped `Result<long>.Failed` inconsistently). Update checks the project's **current** types plus the requested ones (a user denied the current type can no longer "switch it" to an allowed one); its existing discount guard for the new types is kept. ChangeStatus, Failed, CheckListDone, SendSms, SendRulesSms and CreateLog — previously unchecked — now call `CanAccessProjectAsync` for every project id first. (3) **Reads left unchecked on purpose:** `GetProject` carries an explicit owner note ("javad: for now don't check the secretary's access") that disabled the read check; `GetProject`/`GetAllProjects*` therefore stay as they are, and `WhereAccessible` is ready for when that decision changes. (4) Tests: `Security/ProjectAccessTests` (filter is a no-op without denied types, translates to `NOT EXISTS … ProjectTypeId` in SQL). **Behaviour change:** users with a `CanView = false` type can no longer change status, fail, tick checklists, SMS or log on projects of that type.

### Domain & Shared

- [x] **[DOM-01]**: Tenant-owned entities bypass `BaseTenantEntity` and/or lack query filters (tenant + soft delete)
  - **Priority & Layer**: HIGH — Domain + Persistence
  - **Files & Lines**:
    - Carry `TenantId` but do not derive `BaseTenantEntity` (excluded from `TenantIntegrityInterceptor`): `Studio.Domain/Entities/AuthKey.cs`, `OTPRateLimit.cs`, `Permissions/Permission.cs`, `Setting.cs`, `ShortUrl.cs`, `ViewFamily.cs` (read-only view, acceptable).
    - Tenant-owned children with no `TenantId` at all: `Invoices/InvoiceChange.cs`, `Projects/ProjectDesc.cs`, `Projects/ProjectProjectType.cs`, `ShiftSchedules/StudioWorkShift.cs`, `ShiftSchedules/StudioWorkShiftStaff.cs` (plus `ProjectCheckListItem` in SEC-D02 and `OnlinePayment` in SEC-D03).
    - `BaseEntity`, but no filter in `StudioDbContext.QueryFilters.cs`: `Projects/CustomerFileReaction.cs`, `Notification.cs` (SEC-D01).
    - Filter present but missing `Deleted == false`: `NotificationTemplate` (it is a `BaseEntity`, and `SoftDeleteInterceptor` turns `Remove()` into a soft delete).
  - **Problem Analysis**: The CLAUDE.md rule "Every tenant-owned entity derives from BaseTenantEntity" is not met, so the write-side guard (`TenantIntegrityInterceptor`, which iterates `Entries<BaseTenantEntity>()`) is silently skipped for these types. Reads depend on every handler remembering a manual predicate, and several do not:
    - `ValidateCaptcha` / `SendCustomerOTP` load `AuthKeys` by Id only (a captcha issued for tenant A is usable on tenant B).
    - `SendCustomerOTP` loads `OTPRateLimits` by mobile only (rate limits are shared across tenants).
    - `GetAllWorkerDesc` loads `ProjectDescs` by `ProjectId` only.
    - `SaveCustomerReactions` "deletes" reactions with `Deleted = true`, but with no soft-delete filter `GetCustomerProjectsQueryHandler` L69 still loads them; the load is also wasted, because its consumer is commented out.
    - `NotificationTemplate` rows soft-deleted through `Remove()` stay visible.
  - **Exact Refactoring Plan**:
    1. Make `AuthKey`, `OTPRateLimit`, `Permission`, `Setting` and `ShortUrl` derive from `BaseTenantEntity`. They already have `TenantId`/`Id`/`CreationTime`; `Setting.Id` is `int` and `Permission`'s id is already `long`, so introduce a `BaseTenantEntity<TKey>` if needed. Remove the duplicated properties. Migration: only the `CreatedById` columns are new, where missing; use a default of the admin id.
    2. Add a `TenantId` column (backfilled from the parent) plus a filter to `InvoiceChange`, `ProjectDesc`, `ProjectProjectType`, `StudioWorkShift` and `StudioWorkShiftStaff`, or document them as owned children that are only reachable through a filtered aggregate root and remove their top-level `DbSet`s from `IStudioUnitOfWork` (MAJ-01 direction).
    3. Add filters: `CustomerFileReaction` (`TenantId && !Deleted`), `AuthKey`/`ShortUrl`/`Permission` (`TenantId`). Change `NotificationTemplate` to `TenantId && !Deleted`. Keep `OTPRateLimit` anonymous, but add `TenantId` to its lookup.
    4. Remove the dead `customerFeedbacks` query in `GetCustomerProjectsQueryHandler`, or restore its use with the `!Deleted` filter.
    5. Extend `TenantIntegrityInterceptor` tests with one case per newly covered type.
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Merged duplicates**: also reported as PERSIST-10.
  - **Status**: ✅ **Resolved 2026-11-12.** (1) New `Domain/Common/ITenantOwned` (`TenantId`); `BaseTenantEntity` implements it, `TenantIntegrityInterceptor` now iterates `Entries<ITenantOwned>()` (tenant property looked up by name), and the SEC-D02 guard test requires a query filter on **every** `ITenantOwned` entity type. (2) `AuthKey`, `OTPRateLimit`, `Setting` implement `ITenantOwned` directly (not `BaseTenantEntity`: anonymous rows have no user for the `CreatedById` FK, which `CreateableEntity` would add); `ShortUrl` → `BaseTenantEntity` (it already had the columns; no schema change). All four get tenant filters. (3) Children `InvoiceChange`, `ProjectDesc`, `ProjectProjectType` → `BaseTenantEntity`; `StudioWorkShift`, `StudioWorkShiftStaff` → `ITenantOwned`; all filtered. Migration `ChildEntitiesTenant`: adds the five `TenantId` columns, backfills them from invoice / project / work day / shift, THROWs on orphans; applied locally (10 invoice changes, 2 project types, 51 shifts, 78 shift-staff rows placed). (4) `NotificationTemplate` filter now also excludes soft-deleted rows. (5) Already covered by earlier items: `Permission` (SEC-A04), `Notification`/`CustomerFileReaction` (SEC-DB01), `ProjectCheckListItem` (SEC-D02), `OnlinePayment` (SEC-D03). (6) Out-of-request readers audited: the SMS workers only read notification templates, projects and short URLs with `IgnoreQueryFilters()` + explicit `TenantId` (navigations included) and settings through `SettingRepo.GetSettingsAsync` (already explicit); `CaptchaStore`/`OtpChallengeStore` bypass the filter with explicit tenants. `SettingRepo.GetSettingAsync(key)` / `GetJsonSettingAsync` previously read **any** tenant's value (and `SingleOrDefault` would throw once two tenants share a key) — now tenant-scoped. (7) Dead `customerFeedbacks` query in `GetCustomerProjects` removed. Tests: guard over `ITenantOwned`, 235 unit + 13 integration pass; live smoke on shifts (incl. staff), invoice changes, templates, settings, projects, invoices, menus, captcha — all 200 with data.

### Application — Core, Auth, Users, Roles, Tenants

- [x] **[APP-001]**: `ProjectActivityLogger.LogAsync` calls `SaveChangesAsync` itself: it commits half-finished handler state and swallows failures
  - **Priority & Layer**: HIGH — Application (Services)
  - **Files & Lines**: `Studio.Application/Services/Logging/ProjectActivityLogger.cs` (lines 18-28). Used by `Features/Projects/Commands/ChangeProjectStatus/ChangeProjectStatusCommandHandler.cs` (lines 20, 27, 42, 46), `Features/ProjectWorker/Command/ChangeStep/ChangeProjectWorkerStepCommandHandler.cs` (lines 29, 35, 44, 93, 105, 117, 190, 196, 205) and `Features/Projects/Commands/CreateProjectLog/CreateProjectLogCommandHandler.cs`.
  - **Problem Analysis**: The logger shares the request's scoped UoW and calls `SaveChangesAsync`. This flushes whatever the calling handler has already tracked. In `ChangeProjectStatus`, `project.StatusId` is set first; if the handler's save fails, the "failure" log re-saves the same failing change set. In `ChangeProjectWorkerStep` line 35, the "remove worker" success log is committed before the removal runs. "Project not found" paths insert a `ProjectLog` whose `ProjectId` does not exist, which fails the FK. The returned `Result` is ignored and the broken `ProjectLog` stays tracked, so the next save in the scope fails too. It also uses `DateTime.Now`. This breaks CLAUDE.md: "One command = one transaction = one SaveChangesAsync", and no helpers with hidden side effects.
  - **Exact Refactoring Plan**:
    1. Change `IProjectActivityLogger` to only *stage* the log (`uow.ProjectLogs.Add(...)`), with no save. The handler's own single `SaveChangesAsync`/`ExecuteInTransactionAsync` commits it.
    2. For failure audit logs that must persist even when the command fails, write them through a separate short-lived scope (`IServiceScopeFactory`) or Dapper insert, after the main UoW is rolled back or cleared.
    3. Do not log "not found" against a non-existent `ProjectId` (use a structured `ILogger` warning instead).
    4. Update the three callers, and move the "remove worker" log after a successful removal.
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Status**: ✅ **Resolved 2026-11-12.** `ProjectActivityLogger` now writes each entry through its **own** short-lived scope (`IServiceScopeFactory` → fresh `IStudioUnitOfWork`): it no longer flushes the calling handler's tracked changes, re-runs failed saves or leaves broken rows tracked; failure entries persist even when the command fails (the point of an audit trail — chosen over "stage in the handler's UoW", which would lose exactly those). An entry for a non-existent project becomes a structured `ILogger` warning instead of an FK-violating insert; a failed write is logged, never thrown. The new scope resolves the same tenant and user from the request. Verified no caller relied on the logger's save to commit its own changes (every mutation path in ChangeStep/ChangeStatus saves itself) and no caller logs inside an open transaction (the separate connection could otherwise wait on the caller's row locks). `ChangeProjectWorkerStep`: the "worker removed" entry is now written after the removal is saved (it was written before it ran), and a failed removal is logged. Live: `Project/CreateLog` writes the row with the request's tenant and user.

- [x] **[APP-002]**: `UserDataPermissionsQuery` ignores `Category`, so permissions from other categories show up (and break the save)
  - **Priority & Layer**: HIGH — Application (Users / DataPermission)
  - **Files & Lines**: `Features/Users/Queries/UserDataPermissions/UserDataPermissionsQueryHandler.cs` lines 35-45 and 55.
  - **Problem Analysis**: `DataPermissions` are filtered only by `UserRoleId`. `ProjectStatus` ids (own table) and `Item` ids (ProjectType/DesignerSteps/EditorSteps/AlbumSteps) come from different sequences, so `RowId` collides; for the first tenants this is certain (status ids 1..6, item ids 1..n). The screen then shows another category's flags and `Id`. If one role has two rows with the same `RowId`, `SingleOrDefault` throws `InvalidOperationException` (500). The wrong `Id` is posted back to `AssignDataPermission`, which loads only that category's rows and hits the `Remove(null)` bug (APP-003). The `SingleOrDefault` inside the loop is also O(n·m).
  - **Exact Refactoring Plan**:
    1. Map `request.PermissionCategory` and add `&& x.Category == request.PermissionCategory.Value` to the query. Return `Result.Invalid` when the category is null (add a validator).
    2. Short-circuit to an empty list when `UserRoleId` is null instead of the `request.UserRoleId != null &&` predicate.
    3. Build a `Dictionary<long, …>` by `RowId` (`ToDictionaryAsync`) instead of `SingleOrDefault` in the loop.
    4. Add a unique index `(TenantId, UserRoleId, Category, RowId)` on `DataPermission` (filtered `Deleted = 0`) with a migration, after de-duplicating existing rows.
  - **Web Forms Frontend Impact**: None (Internal refactor) — same JSON shape, correct data.
  - **Related**: PERSIST-11
  - **Status**: ✅ **Resolved 2026-11-12.** `UserDataPermissionsQueryHandler`: the permissions lookup is now scoped by `Category` as well as `UserRoleId` (row ids of items and project statuses collide); a missing category ⇒ `Invalid`; no user-role ⇒ no rows (instead of a `request.UserRoleId != null &&` predicate in SQL); one entry per row (newest wins for legacy duplicates) in a dictionary instead of `SingleOrDefault` per item (which threw on duplicates). Unique index replaced (migration `DataPermissionCategoryUnique`): `UX_DataPermission_TenantId_UserRoleId_Category_RowId` filtered `[Deleted] = 0` — the old `(UserRoleId, RowId)` was stricter, so existing data cannot violate the new key (no de-duplication needed); EF adds `IX_DataPermission_UserRoleId` for the FK. Live (local API, Admin): a project-type grant shows under project types and not under project statuses. Note: manual SQL that writes `base.DataPermission` now needs `SET QUOTED_IDENTIFIER ON` (filtered index), like `base.[Transaction]`.

- [x] **[APP-003]**: `AssignDataPermissionCommandHandler` calls `Remove(null)` and does not de-duplicate inserts
  - **Priority & Layer**: HIGH — Application (DataPermission)
  - **Files & Lines**: `Features/DataPermission/Commands/AssignDataPermission/AssignDataPermissionCommandHandler.cs` lines 33-40 and 17-30; `AssignDataPermissionCommandValidator.cs` line 19.
  - **Problem Analysis**: `if (permission == null) { uow.DataPermissions.Remove(permission); continue; }` always throws `ArgumentNullException` when the client posts an `Id` that is not in this user-role/category: a stale id, another category's id (see APP-002), or another tenant's id. The whole request fails with 500 and nothing is saved. Rows with `Id == null` are added even when a row for the same `RowId` already exists, which creates duplicates. The validator dereferences `Data` without a null check (`list.Any`), so it throws an NRE (500) instead of returning a 400. `UserRoleId` ownership is not checked (see SEC-A04).
  - **Exact Refactoring Plan**:
    1. Replace the branch with `return Result.NotFound("...")`, or skip unknown ids. Never call `Remove(null)`.
    2. For `Id == null` items, upsert by `RowId` against the loaded `permissions` list.
    3. Validator: `RuleFor(x => x.Data).NotNull()`, `RuleForEach(x => x.Data)` with `DiscountPercent` in the range 0..100 and at most 2 decimals, `RuleFor(x => x.UserRoleId).GreaterThan(0)`, and `RowId > 0`.
    4. Verify that `UserRoleId` exists in the tenant (`Result.NotFound`).
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Status**: ✅ **Resolved 2026-11-12.** `AssignDataPermissionCommandHandler`: every posted entry is an upsert within this user-role and category — matched by its id, otherwise by its row; a stale, foreign or other-category id can no longer reach `Remove(null)` (always a 500) nor create a duplicate row, and two entries for the same row collapse to one. Validator: `UserRoleId > 0`, `Data` not null (the percent rule no longer NREs on null), each `RowId > 0`. User-role ownership/tenant and hierarchy checks come from the SEC-A03 guard (`NotFound`/`Forbidden`). Live: re-posting with a stale id updated the existing row (no crash, no duplicate).

- [x] **[APP-004]**: Tenant creation is not atomic: a failed seed leaves an active tenant with no admin that can never be re-created
  - **Priority & Layer**: HIGH — Application (Tenants)
  - **Files & Lines**: `Features/Tenants/Commands/CreateTenant/CreateTenantCommandHandler.cs` lines 11-39; `Features/Tenants/SeedData/TenantCreatedSeedData.cs` lines 140-204.
  - **Problem Analysis**: The `Tenant` row is committed with its own `SaveChangesAsync` (`Active = true`). Seeding then runs in a separate transaction. If seeding fails, the tenant stays active with no users, settings or items, and a retry is rejected by the "Duplicate DomainName" check. Seeding uses exceptions for control flow (`throw new Exception("Seeding failed:" + result.Message)`). After the inner `RollbackAsync`, the `catch` rolls back again on a completed transaction, which can throw and hide the original error. The DB message is embedded in the exception text. `SetProjectTypeDefaultNotificationTemplateAsync` re-queries the same base template inside the loop and saves once per project type (N+1, 7 extra saves). The duplicate-domain check is check-then-insert, does not normalize case, `www.` or scheme, and returns `Result.Failed` instead of `Conflict`. The scoped UoW stays switched (`UseTenant`) for the rest of the request. This breaks CLAUDE.md: one command = one transaction; DB-enforced invariants; no exceptions for control flow.
  - **Exact Refactoring Plan**:
    1. Wrap the whole handler in `uow.ExecuteInTransactionAsync`. Insert the tenant, `UseTenant(tenant.Id)`, stage all seed entities, and save once (or twice inside the same transaction for the template links).
    2. Make `InsertAllAsync` return `Result` (no `throw`, no own transaction, no double rollback).
    3. Load the base `ProjectRules` template once before the loop and link through navigation (`projectType.NotificationTemplate = clone`), so no per-item save is needed.
    4. Normalize `DomainName` (lower-case, strip scheme, `www.`, trailing slash, matching `ITenantDirectory`) and add a unique index on `Tenant.DomainName` with a migration. Map duplicates to `Result.Conflict`.
    5. Invalidate the `ITenantDirectory`/CORS cache after creation (Needs confirmation: whether the cache already expires quickly).
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Status**: ✅ **Resolved 2026-11-12.** (1) `CreateTenantCommandHandler` runs in one `ExecuteInTransactionAsync` under `AcquireExclusiveLockAsync("tenant-create")`: tenant row, first Admin, settings, items, templates and statuses commit together or not at all (a failed seed used to leave an active empty tenant whose domain was then "duplicate" forever). (2) `TenantCreatedSeedData.InsertAllAsync` returns `Result` — no own transaction, no `throw new Exception(…db message…)`, no double rollback. (3) The project-type rules templates are linked through the navigation (`projectType.NotificationTemplate = copy`) after one lookup of the base template, instead of re-querying it and saving once per project type. (4) Domains: duplicates are detected on the canonical host (`OriginHost.Normalize`: case, scheme, `www.`, path ignored) under the lock ⇒ `Conflict` (was `Failed("Duplicate DomainName")`); unparseable domain ⇒ `Invalid`; stored as entered (trimmed) because an explicit scheme is meaningful to lookups. DB backstop: migration `TenantDomainUnique` (`UX_Tenant_DomainName`, THROWs on existing duplicates). (5) Cache: the directory's not-found entries live 30 s and the CORS origin list 5 min, so a new tenant becomes reachable without explicit invalidation (documented, not changed). (6) Test: opt-in `Integration/CreateTenantIntegrationTests` — runs the real handler inside a rolled-back outer transaction (the handler joins it): admin created with a verifiable hashed one-time password, no `m` account, project types linked to their own templates, and `https://WWW.<same domain>/` ⇒ `Conflict`; nothing persisted.

### Application — Projects & Project Statuses

- [x] **[APP-100]**: `UpdateProject` changes `ProjectTimes` while iterating it, so removing a time always throws (500)
  - **Priority & Layer**: HIGH — Application
  - **Files & Lines**: `Studio.Application/Features/Projects/Commands/UpdateProject/UpdateProjectCommandHandler.cs`, `Handle`, lines 147-151 (`foreach (var oldTime in project.ProjectTimes) { if (...) project.ProjectTimes.Remove(oldTime); }`)
  - **Problem Analysis**: EF materializes the `ICollection<ProjectTime>` navigation as a `HashSet`. Removing an element while enumerating that same collection throws `InvalidOperationException: Collection was modified`. Any edit that deletes a session/time from a project therefore fails with a 500. The ProjectTypes loop just above does it correctly with `.ToList()`. Also, when the request sends an empty `ProjectTimes` list, the whole block is skipped, so the last remaining time can never be removed.
  - **Exact Refactoring Plan**:
    1. Replace the loop with `foreach (var oldTime in project.ProjectTimes.Where(o => newTimes.All(n => n.Id != o.Id)).ToList()) project.ProjectTimes.Remove(oldTime);`.
    2. Run the removal even when `request.ProjectTimes` is empty, if the intended rule is that a project may have zero times; otherwise add a validator rule requiring at least one time.
    3. Replace `project.ProjectTimes.Single(x => x.Id == newTime.Id)` (line 160) with a lookup that returns `Result.Invalid` when the id does not belong to this project (it currently returns a 500).
    4. Add a unit test that removes one of two times.
  - **Web Forms Frontend Impact**: None (internal fix; the AddEditProject page starts working when a time is removed).
  - **Status**: ✅ **Resolved 2026-11-13 — with a correction to the finding.** The audit's "removing a time always throws (500)" is **not accurate on .NET 8**: `UpdateProject` loads the project from the database, EF materializes the `ProjectTimes` navigation as a `HashSet` (reference equality), and since .NET Core 3.0 `HashSet.Remove` does not invalidate a running enumerator — so the old loop did not crash there. It would throw for a `List` (the collection type the create paths use), so iterating a snapshot is still the correct pattern. Changes: (1) new `Features/Projects/Commands/Shared/ProjectTimeSync.RemoveMissing` (removes tracked times whose id is not in the request, iterating a snapshot), used by `UpdateProjectCommandHandler`; (2) the real bug in step 3: `project.ProjectTimes.Single(x => x.Id == newTime.Id)` (a 500 for an id that is not this project's) ⇒ `Result.Invalid`. Step 2 (empty `ProjectTimes` list) deliberately unchanged: it is skipped as before; treating an empty or omitted list as "remove every time" could silently wipe a project's sessions — belongs with APP-110 (validators). Tests: `Projects/ProjectTimeSyncTests` (remove one of two on an EF-style reference-equality `HashSet`, new-only times, unchanged set, and in-place removal throwing on a `List` while the helper does not). Note found while testing: `ProjectTime.Equals`/`GetHashCode` compare fields and ignore `Id` (DOM-05) — two different times with equal fields are "equal" in any default-comparer set.

- [x] **[APP-101]**: `UpdateProject` uses `SetValues` from freshly built entities, which wipes `ProjectTime.ScheduleId` and rewrites the creation audit of times and children
  - **Priority & Layer**: HIGH — Application / Persistence (data loss)
  - **Files & Lines**: `UpdateProjectCommandHandler.Handle` lines 162-181 (`uow.ChangeValues(oldTime, newTime)` and `SyncCollection(..., (o, n) => uow.ChangeValues(o, n))`); `Studio.Infrastructure.Persistence/UnitOfWork/StudioUnitOfWork.cs` `ChangeValues` (`Entry(old).CurrentValues.SetValues(new)`); `Commands/Shared/ProjectTimeBuilder.cs` (does not set `ScheduleId`, `CreationTime`, `CreatedById`); `Studio.Infrastructure.Persistence/Interceptors/CreationInfoInterceptor.cs` (sets CreationTime/CreatedById for any entry with `CreatedById == 0`, whatever its state).
  - **Problem Analysis**: `SetValues` copies every scalar property from the new instance onto the tracked one. The builder leaves `ScheduleId = null`, `CreationTime = default` and `CreatedById = 0`. On every update where a time differs, `ProjectTime.ScheduleId` is cleared, so the link that `CreateProject` and online booking create between a time and its schedule is lost. `CreatedById` becomes 0, and `CreationInfoInterceptor` then overwrites CreationTime and CreatedById with "now / current editor" on these *Modified* rows. That corrupts the audit trail for times, staff, photos, videos, equipment and albums. Any other column not mapped by the builder is reset in the same way. `ProjectTime.Equals` compares child entities by reference, so it is always false and this path runs on every save.
  - **Exact Refactoring Plan**:
    1. Stop using `SetValues` with whole entities. Add domain methods (`ProjectTime.UpdateDetails(...)`, `ProjectStaff.Update(fee)`, …) that assign only the editable fields, or pass a DTO or dictionary limited to the editable properties.
    2. If `ChangeValues` stays, mark `Id`, `TenantId`, `ProjectId`, `ScheduleId`, `CreationTime`, `CreatedById`, `Deleted*` as `IsModified = false` after `SetValues`.
    3. Fix `CreationInfoInterceptor` to act only on `EntityState.Added`. This is cross-scope; note it in the tracker.
    4. Remove or replace the `ProjectTime.Equals`/`GetHashCode` override on the EF entity. Equality on an entity with mutable fields is fragile.
    5. Add a test: create a project with a schedule, edit a time's hall, then assert `ScheduleId` and `CreationTime` are unchanged.
  - **Web Forms Frontend Impact**: None (internal fix).
  - **Related**: PERSIST-03
  - **Status**: ✅ **Resolved 2026-11-13.** `StudioUnitOfWork.ChangeValues` copies the incoming instance's scalars and then **restores** `Id`, `TenantId`, `CreationTime`, `CreatedById`, `Deleted*`, the parent link (`ProjectId`, `ProjectTimeId`) and `ScheduleId` (marked unmodified) — the builder's detached instances no longer clear the time↔schedule link, orphan children or zero the creation info; editable fields still update. Together with PERSIST-03 (`CreationInfoInterceptor` stamps creation info on `Added` entries only), edits no longer rewrite "created by / at" to the editor and now. (Code landed in commit `b7e33ba`; this item adds the tests.) Tests: `Projects/ChangeValuesPreservationTests` — a time keeps `ScheduleId`, `ProjectId`, tenant and creation info while hall/location/date change (only the edited columns marked modified); a staff row keeps its `ProjectTimeId`; the interceptor stamps inserts and leaves a modified row with `CreatedById = 0` untouched. Plan step 4 (`ProjectTime`/children `Equals` overrides — field equality, so the update path runs on every save) is tracked by DOM-05.

- [x] **[APP-102]**: `GetProject` never fills `ProjectTypeId`, `DesignerId`, `EditorId`, `AlbumDesignerId`, so `HasRule` and every `Show*Steps` flag are always false
  - **Priority & Layer**: HIGH — Application (functional bug)
  - **Files & Lines**: `Studio.Application/Features/Projects/Queries/GetProject/GetProjectQueryHandler.cs` lines 43-97 (VM initializer), 157-167 (`uow.Items.Where(x => x.Id == project.ProjectTypeId)`), 254-291; `GetProjectVM.cs`
  - **Problem Analysis**: After the multi-type refactor (`ProjectTypeIds`), `project.ProjectTypeId` stays 0, so `projectTypeRule` is always null and `HasRule = false`. The whole "rules" section (template, SMS sent by, agreed by) is dead code. `DesignerId`, `EditorId` and `AlbumDesignerId` are never assigned either, so `ShowDesignerSteps`, `ShowEditorSteps` and `ShowAlbumDesignerSteps` are never true. The frontend uses both: `assets/js/project-registration.js` `if (!d.hasRule) …` and `if (d.showDesignerSteps)`. `TagIds` and `ScheduleId` are also never filled. Separately, "rule SMS sent" is detected as *any* successful notification for the project (debt SMS included), here and in `Specifications` `WhereRulesSmsSent`.
  - **Exact Refactoring Plan**:
    1. Compute the rules per type over `ProjectTypeIds` (`uow.Items.Where(x => typeIds.Contains(x.Id) && x.Active && x.Desc != null)`); set `HasRule` if any exist.
    2. Derive the designer, editor and album-designer flags from the time children (`Photos.Any(p => p.DesignerId != null)`, etc.), or drop those VM fields and compute the `Show*` flags directly.
    3. Find the rule SMS by `TemplateId == rule.NotificationTemplateId` (or a Notification type), not by any notification.
    4. Fill `TagIds` and `ScheduleId`, or remove them from the VM.
  - **Web Forms Frontend Impact**: None (the JSON shape is unchanged; `AddEditProject.aspx` starts showing the rules and steps panels as intended).
  - **Status**: ✅ **Resolved 2026-11-13.** `GetProjectQueryHandler`: (1) the rule is the first active project type (by priority) of the project's `ProjectTypeIds` that has rules text, and `ProjectTypeId` is filled (rule type, else first type) — `HasRule` and the rules section work again. (2) `DesignerId`/`EditorId`/`AlbumDesignerId` are derived from the active photos/videos/albums of the times, so the `Show*Steps` flags can become true. (3) `ScheduleId` (first linked time) and `TagIds` (project tags) are filled. (4) "Rules SMS sent" now means a successful SMS of the project created at/after one of its **rules-acceptance links**, not any successful SMS (debt reminders used to count): shared `ProjectSpecifications.RulesSmsNotifications` (used by GetProject) and the same condition inlined in `WhereRulesSmsSent` (EF cannot translate a method call inside the list filter — caught by the new test). `SendRulesMessage` now stores the project as the link's `TypeEntityId`; older links are matched through `"ProjectId":<id>,` in their JSON data. Tests: `Projects/RulesSmsSpecificationTests` (both queries translate to SQL tied to the rules link). Live: `Project/Get` returns `projectTypeId`/`scheduleId`; the project list with `RulesSmsNotSent`/`RulesNotAgreed` runs on SQL Server. Not verified in a browser.

- [x] **[APP-103]**: `GetAllProjectsWithDetail` `RulesSmsNotSent` filter is inverted (returns projects whose SMS *was* sent)
  - **Priority & Layer**: HIGH — Application
  - **Files & Lines**: `GetAllProjectsWithDetailQueryHandler.BuildFilteredQuery` lines 132-135; `Studio.Application/Specifications/*` `WhereRulesSmsSent`/`WhereRulesNotAgreed`
  - **Problem Analysis**: `else if (r.RulesSmsNotSent) q = q.WhereRulesSmsSent(uow);` applies the *sent* predicate. The `ManageProject.aspx` checkbox `filter_RulesSmsNotSent` shows the opposite set. As noted in APP-102, "sent" also matches any notification, not only the rules SMS.
  - **Exact Refactoring Plan**:
    1. Add `WhereRulesSmsNotSent` (`!uow.Notifications.Any(...)`) and use it.
    2. Restrict both predicates to the rules template, notification type or `ShortUrlTypes.RulesAcceptance`.
    3. Add a unit test on the specifications.
  - **Web Forms Frontend Impact**: None (the filter starts returning the correct rows).
  - **Status**: ✅ **Resolved 2026-11-13.** New `ProjectSpecifications.WhereRulesSmsNotSent`, used by `GetAllProjectsWithDetail` for `RulesSmsNotSent` (it applied `WhereRulesSmsSent` — the opposite set). Both filters are built from one private expression (`RulesSmsSent`), the "not sent" one by negating it, so they cannot drift apart; the condition itself is tied to the project's rules-acceptance links since APP-102 (step 2). Tests: `Projects/RulesSmsSpecificationTests.Not_sent_is_the_negation_of_sent` (SQL is `NOT EXISTS …`) and an opt-in, read-only `Sent_and_not_sent_partition_the_projects` (sent + not sent = all projects of the tenant on the local SQL Server).

- [x] **[APP-104]**: Schedule linking in `CreateProject` and `CreateProjectsForDaySchedules` has no ownership/state checks and no lock, so a schedule can be hijacked or get two projects
  - **Priority & Layer**: HIGH — Application (race / business rule)
  - **Files & Lines**: `CreateProjectCommandHandler.PersistAsync` lines 158-181; `CreateProjectsForDaySchedulesHandler.Handle` lines 56-62, 84-180
  - **Problem Analysis**: `PersistAsync` sets `schedule.ProjectId = project.Id` without checking that `schedule.ProjectId == null`, `!schedule.IsCanceled`, or `schedule.FamilyId == request.FamilyId`. Any `ScheduleId` (even another family's, already linked) is re-pointed to the new project. The day-batch handler reads "schedules without project", then inserts, with no lock. Two concurrent runs, or a run concurrent with `CreateProject`, both link the same schedules and create duplicate projects. No DB constraint prevents it. CLAUDE.md: "Check-then-act on shared resources runs under a lock in a transaction" (`AcquireExclusiveLockAsync`).
  - **Exact Refactoring Plan**:
    1. In both handlers, inside the transaction, call `uow.AcquireExclusiveLockAsync($"schedule-project:{tenantId}:{hallId}:{date}")` (or per schedule), then re-query with `ProjectId == null && !IsCanceled`.
    2. In `CreateProject`, return `Result.Conflict` if the schedule already has a project, and `Result.Invalid` if its family differs from the request or it is canceled.
    3. Optionally add a filtered unique index on `Schedule.ProjectId` (migration) as the DB-level invariant.
  - **Web Forms Frontend Impact**: None (new conflict messages only in the edge cases).
  - **Status**: ✅ **Resolved 2026-11-13.** Linking a schedule to a project is now serialized and validated. New `Projects/Commands/Shared/ScheduleProjectLock.For(tenantId, shamsiDate)` names one `sp_getapplock` per tenant and day, which both create paths take inside their transaction. `CreateProject.PersistAsync` takes the lock, then re-reads the schedule and refuses it before anything is written: `Conflict` if it already has a project, `Invalid` if it was cancelled or belongs to another family. `CreateProjectsForDaySchedules` takes the same lock and re-checks which candidates are still free (`ProjectId == null && !IsCanceled`, a no-tracking scalar re-query). It skips schedules that were linked meanwhile, and returns `Conflict` if none are left. No unique index on `Schedule.ProjectId`: a project may own several schedules, one per session. Verified by build and the existing suite (247 green). The lock primitive itself is covered by earlier integration work; no new automated race test.

- [x] **[APP-105]**: `CreateProjectsForDaySchedules`: manual transaction rolls back after commit, leaks `ex.Message`, and runs N+1 queries per schedule
  - **Priority & Layer**: HIGH — Application (transaction / perf)
  - **Files & Lines**: `CreateProjectsForDaySchedulesCommand.cs` `Handle` lines 80-210
  - **Problem Analysis**: (a) Domain events are dispatched inside the same `try` after `CommitAsync`. If a handler throws (see APP-111), the `catch` calls `RollbackAsync` on a committed transaction, which throws again. Otherwise the user gets `Result.Failed(ex.Message)` although the projects were created, and raw exception text reaches the client (CLAUDE.md: "Never return exception.Message"; "Exceptions … converted … by a single global IExceptionHandler"). (b) It uses `BeginTransactionAsync` plus two `SaveChangesAsync` per schedule instead of `ExecuteInTransactionAsync` (drift from CreateProject / CRIT-07). (c) For every schedule, the shift list (`StudioWorkDays…SelectMany(Shifts)`) and `DataPermissions` are queried again, and `hasShiftToday` duplicates the same query. (d) After commit, `uow.Projects.Where(projectIds…)` re-queries entities that are already tracked.
  - **Exact Refactoring Plan**:
    1. Load the shifts with staff once before the loop. Load the permissions once (see SEC-P03).
    2. Add all projects through navigations (`schedule.Project = project`, deposits `Project = project`) and call `ExecuteInTransactionAsync` with **one** `SaveChangesAsync`.
    3. Dispatch events after the transaction call returns, outside any rollback path, using the in-memory project list.
    4. Remove the `try/catch(Exception)`; let the global handler deal with infrastructure failures.
  - **Web Forms Frontend Impact**: None.
  - **Status**: ✅ **Resolved 2026-11-13.**
- `Handle` now runs `uow.ExecuteInTransactionAsync` with a single `SaveChangesAsync`, and the APP-104 day lock plus re-check run inside it.
- Projects are linked through navigations: `schedule.Project`, `deposit.Project`, and also `ProjectTime.Schedule`, as CreateProject does.
- The `try/catch(Exception)`, the rollback after commit and the `ex.Message` leak are gone; infrastructure failures go to the global handler.
- Events are dispatched after the commit, from the in-memory projects, so there is no re-query.
- The day's shifts (with staff) are loaded once (`AsNoTracking`), replacing `hasShiftToday` and the per-schedule query.
- The SEC-P03 project-type access check now runs once for the batch's distinct `PhotoTopicId`s, before the transaction.

Verified by build and the suite (247 green). The opt-in integration DB was not used here.

- [x] **[APP-106]**: Project status state machine is inconsistent across `FailedProject` and `ChangeProjectStatus`
  - **Priority & Layer**: HIGH — Application / Domain (business rule)
  - **Files & Lines**: `FailedProject/FailedProjectComnandHandler.cs` lines 22-41; `ChangeProjectStatus/ChangeProjectStatusCommandHandler.cs` lines 13-47
  - **Problem Analysis**: (a) `FailedProject` with `IsFailed = false` (un-fail) still sets `StatusId` to the FailedFinished status, while setting `IsFailed = false` and `FailedReasonId = null`: an inconsistent state. (b) `ChangeProjectStatus` can move a project *into* FailedFinished without a reason, or out of it without clearing `IsFailed`/`FailedReasonId`. Afterwards `FailedProject` says "already failed" forever. It can also move to an inactive status, and it has no transition rules (for example SuccessFinished with an open debt). (c) Both use `SingleAsync` on the status lookup. A wrong or foreign `StatusId`, or a tenant without a FailedFinished status, gives `InvalidOperationException` → 500 instead of `Result.NotFound/Invalid`. (d) `ChangeProjectStatus` writes an activity log row for a project id that does not exist, and logs a not-found as `Result.Failed`. Business rules belong in the Domain entity (CLAUDE.md "Separation of concerns").
  - **Exact Refactoring Plan**:
    1. Add `Project.ChangeStatus(ProjectStatus target)`, `Project.MarkFailed(reasonId, desc, failedStatus)` and `Project.ReopenFromFailed(status)` domain methods that enforce the invariants.
    2. Un-fail: move to a caller-supplied (or first-priority) status, not FailedFinished.
    3. ChangeStatus: reject FailedFinished (use `/Project/Failed`) and inactive statuses; when leaving FailedFinished, clear the failed fields.
    4. Replace `SingleAsync` with `SingleOrDefaultAsync` plus `Result.NotFound`. Add validators (`Id > 0`, `StatusId > 0`, `Desc` max length).
  - **Web Forms Frontend Impact**: None for the current `ManageProject.aspx` flows (they always send `isFailed: true`). Dragging a card onto the "failed" column through ChangeStatus would start returning a validation message.
  - **Status**: ✅ **Resolved 2026-11-13.** New domain methods on `Project`: `MarkFailed(failedStatus, reasonId, desc)`, `ReopenFromFailed(status)` and `ChangeStatus(status)`. Each returns null on success or the business-rule message, and the failed fields always change together with the FailedFinished status.
- **FailedProject, un-fail (`IsFailed=false`):** moves the project to the first active, non-failed status by priority, and clears the reason and description. It no longer leaves the project in FailedFinished with `IsFailed=false`.
- **FailedProject, fail:** without a reason → `Invalid`. Already failed → `Conflict`. A tenant without a FailedFinished status → `Invalid`; this was a `SingleAsync` 500.
- **ChangeProjectStatus:** an unknown status → `NotFound` (was a `SingleAsync` 500). FailedFinished, an inactive status, or the same status → `Invalid`. Leaving the failed state clears the failed fields.
- **Not-found project:** returns `NotFound` and no longer writes an activity-log row.
- **New validators:** `Id`/`StatusId` > 0, `FailedReasonId` > 0, `Desc` ≤ 2000.
- **Not added:** a "SuccessFinished with open debt" rule. It is a business decision that the code base doesn't define.
- **Tests:** `Projects/ProjectStatusTransitionTests` (4). Suite: 251 green.
- **Frontend:** the ManageProject flows always send `isFailed: true`, so they are unchanged. Moving a card to the failed column through ChangeStatus now gets a message.

### Application — Schedules, Shifts, Holidays, Families

- [x] **[APP-200]**: Un-cancelling a schedule re-occupies a slot without lock/availability check and sends a "cancelled" SMS
  - **Priority & Layer**: HIGH — Application
  - **Files & Lines**: `Studio.Application/Features/Schedules/Commands/CancelSchedule/CancelScheduleCommandHandler.cs` (`Handle`, L25-64); `Events/CancelScheduleEventHandler.cs`
  - **Problem Analysis**: `CancelScheduleCommand(IsCanceled=false)` restores a cancelled schedule. Cancelled schedules are excluded by `ScheduleAvailability.Overlapping`, so the slot may already have been rebooked; restoring it is a "move into a slot" path that bypasses `ScheduleBookingLock` + `IsSlotTakenAsync`/`FamilyHasOverlapAsync` → double booking (CRIT-06 regression on this path). On restore it also overwrites `CancelTime`/`CanceledById`, keeps the old `CancelCauseId` when sent, and still raises `CancelScheduleEvent` → cancel SMS sent and reminder deleted on a *restore*. Also loads the row twice (second query for `Family.Title`) and uses `DateTime.Now`.
  - **Exact Refactoring Plan**: 1. Split into `CancelScheduleCommand` and `RestoreScheduleCommand` (or branch explicitly). 2. Restore path: `BeginTransactionAsync` → `AcquireExclusiveLockAsync(ScheduleBookingLock.For(tenant, schedule.Date))` → `IsSlotTakenAsync`/`FamilyHasOverlapAsync(excludeScheduleId)` → `Result.Conflict` on overlap → clear cancel fields → commit → raise a restore/`CreateScheduleEvent` (re-create reminder). 3. Raise `CancelScheduleEvent` only on actual cancel. 4. Project `Family.Title` in the initial load; return `Result.NotFound` when missing.
  - **Web Forms Frontend Impact**: None (Internal refactor) — same route/shape; restore may now return a conflict failure.
  - **Status**: ✅ **Resolved 2026-11-13.** `CancelScheduleCommandHandler` has two explicit paths. The route and command shape are unchanged.
- **Cancel:** no reason → `Invalid`; already cancelled → `Conflict`; schedule missing → `NotFound`. The family title is loaded with the schedule (one query). `CancelScheduleEvent` is raised only here.
- **Restore** runs in `ExecuteInTransactionAsync`:
  - it takes the `ScheduleBookingLock` for the schedule's day and re-reads the schedule;
  - not cancelled → `Conflict`;
  - `IsSlotTakenAsync` and `FamilyHasOverlapAsync` (excluding itself) → `Conflict`;
  - otherwise it clears all cancel fields.
- **After the commit,** a `CreateScheduleEvent` (`IsReserv=false`) re-creates the reminder that the cancel removed. No SMS is sent; before, the cancel SMS went out on a restore.
- **`CancelTime`** stays local time (`DateTime.Now`), as the SMS worker writes it and the Excel export and SMS text show it.
- **Verified:** build plus suite (251).

- [x] **[APP-201]**: UpdateSchedule validates against the requested hall but never changes the schedule's hall, and the working-hours check is inverted
  - **Priority & Layer**: HIGH — Application
  - **Files & Lines**: `Studio.Application/Features/Schedules/Commands/UpdateSchedule/UpdateScheduleCommandHandler.cs` (`Handle`: L41-42 `IsSlotTakenAsync(..., request.HallId, ...)`, L92 `if (isShiftValidated)`, L139 `//schedule.HallId = request.HallId;`, L223-224 `locationId.Value` / `request.HallId.Value`)
  - **Problem Analysis**: (1) Overlap is checked for `request.HallId` while `schedule.HallId` is left unchanged (assignment commented out), so a reschedule is validated against the wrong hall and can double-book the schedule's real hall. (2) `CreateSchedule` applies tenant work hours/slot interval when **no** shift matched (`if (!isShiftValidated)`); Update has `if (isShiftValidated)` — the global hours are applied only after a shift already validated (can wrongly reject valid shift times) and never when no shift exists. Handler drift (MIN-04 claimed shared rules). (3) When a `ProjectId` is set and no `ProjectTime` exists, `locationId.Value` / `request.HallId.Value` throw `InvalidOperationException` for hall-less schedules → 500. (4) `SingleAsync(x => x.Id == request.Id)` throws instead of `Result.NotFound`.
  - **Exact Refactoring Plan**: 1. Decide the rule: either persist `schedule.HallId = request.HallId` (and recompute `LocationId`) or validate against `schedule.HallId`; load the schedule first. 2. Extract the shift/work-hours validation from Create into one method in `ScheduleAvailability` (e.g. `ValidateWorkingTimeAsync`) and call it from Create, Update and CreateApointment. 3. Guard the ProjectTime creation when `HallId` is null. 4. `FirstOrDefaultAsync` + `Result.NotFound`. 5. Unit tests for hall change and no-shift-configured cases.
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Status**: ✅ **Resolved 2026-11-13.**
- **Hall rule.** An update keeps the schedule's hall. The client sends the hall selected in the page header (`masterPageHallId`, which can be null), not the schedule's own hall, so persisting it could move or erase the hall. Availability is therefore checked against `schedule.HallId`; before, it checked `request.HallId` and could double-book the real hall.
- **Load first.** The schedule is loaded first with `FirstOrDefaultAsync`, and a missing schedule returns `NotFound` (was a `SingleAsync` 500).
- **Shared working-time rule.** New `ScheduleAvailability.ValidateWorkingTimeAsync`:
  - off day → `Invalid`;
  - shifts configured → the slot must fit one shift and its slot duration;
  - no shifts → the tenant's work hours and slot interval.
  - `CreateSchedule` and `UpdateSchedule` both call it. This removes the drift and Update's inverted `if (isShiftValidated)`.
- **Linking to a project.** A new ProjectTime requires the schedule's hall and takes its location from `schedule.LocationId`, or else the hall's parent. Missing either returns `Invalid` (was `.Value` on a null → 500).
- **Not done.** `CreateApointment` (online booking, no hall) has no shift model and was left as it is. No unit tests for the working-time rule: the test project has no in-memory or SQLite EF provider. Verified by build and suite (251).

- [x] **[APP-202]**: Rescheduling moves the reminder to AFTER the appointment, and the change is usually never saved
  - **Priority & Layer**: HIGH — Application
  - **Files & Lines**: `Studio.Application/Features/Schedules/Commands/UpdateSchedule/UpdateScheduleCommandHandler.cs` (L275-294); compare `Events/CreateScheduleEventHandler.cs` `GetNotificationScheduleAsync` L149
  - **Problem Analysis**: Creation sets `SendAt = scheduleTime.AddHours(SendHoursToEvent * -1)`; update sets `SendAt = scheduleTime.AddHours(notificationTemplate.SendHoursToEvent)` — sign flipped, so the reminder fires N hours after the session. The edit happens after `transaction.CommitAsync` and no `SaveChangesAsync` follows; it is only persisted by accident if the time-change event handler later saves a notification (SMS path active). Otherwise the reminder keeps the old time. A schedule that had no reminder (e.g. no time before) never gets one. Also `isScheduleTimeChanged` ignores `Duration` changes.
  - **Exact Refactoring Plan**: 1. Move reminder recalculation inside the transaction before the single `SaveChangesAsync`. 2. Put the `SendAt` calculation in one place (domain method on `NotificationSchedule`, e.g. `Reschedule(DateTime eventTime, int hoursBefore)`) used by create and update. 3. Create the reminder when missing. 4. Unit test: reminder after reschedule equals event time minus `SendHoursToEvent`.
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Status**: ✅ **Resolved 2026-11-13.**
- **One calculation.** `NotificationSchedule.ReminderTime(eventTime, hoursBefore)` (event time minus the hours) is now used by both `CreateScheduleEventHandler` and `UpdateSchedule`. The update path had the sign flipped, so the reminder fired after the session.
- **`NotificationSchedule.Reschedule`** moves a reminder and clears `SentAt`, so a reminder already sent for the old time is sent again. A cancelled reminder stays where it is.
- **`UpdateSchedule`** now recalculates the reminder inside the transaction, before the single `SaveChangesAsync`. Before, the change was made after the commit and never saved. It also creates the reminder when the schedule had none, unless the schedule is cancelled.
- **Duration changes** still don't count as a time change. The reminder and the "time changed" SMS depend only on the start date and time.
- **Tests:** `Schedules/ReminderTimeTests` (2). Suite: 253.

- [x] **[APP-203]**: Zero/negative durations and unparseable times skip the overlap check → double booking
  - **Priority & Layer**: HIGH — Application (validators)
  - **Files & Lines**: `Schedules/Commands/CreateSchedule/CreateScheduleCommandValidator.cs`; `CreateSchedule/CreateScheduleCommandHandler.cs` L30-34; `UpdateSchedule/UpdateScheduleCommandHandler.cs` L30-34; `CreateApointment/CreateApointmentValidator.cs`; `ScheduleAvailability.Overlapping` (`x.Time < end && x.EndTime > start`); `Persistence/Configuration/ScheduleConfig.cs` (`EndTime` computed `CAST(... AS time)`)
  - **Problem Analysis**: No validator checks `Duration > 0`, `Time` format or the date. With `Duration = 0` the request range is empty (`end == start`), so a booking exactly at an existing schedule's start (`x.Time == start`, not `< start`) is not seen → same-slot double booking; negative durations behave the same. `TimeSpan.TryParse` failure (e.g. Persian digits, "10.30") silently stores a schedule with no time and skips every availability check; `TimeSpan.TryParse("10")` yields 10 days. Bookings crossing midnight get a wrapped `EndTime` (computed `time`), so overlaps are missed and `requestEnd > 24h` overflows the `time(0)` parameter. An invalid date makes `persianDate.MiladiDate.Value` throw (500) after the lock is taken. The public `CreateApointment` also has no work-hours/shift/holiday/past-date checks.
  - **Exact Refactoring Plan**: 1. Validators (Create/Update/CreateApointment): `Duration` in (0, 24h], `Time` matches `^\d{2}:\d{2}$` and parses with `TimeSpan.TryParseExact("hh\:mm")`, `Time + Duration <= 24:00`, `Date` valid via `PersianDate.IsValidDate`, not in the past for the public endpoint. 2. Handler: return `Result.Invalid` when time is given but unparseable, not a silent null. 3. Apply the shared working-time validation (APP-201) to CreateApointment. 4. Tests for zero-duration and boundary overlaps.
  - **Web Forms Frontend Impact**: None (Internal refactor) — invalid payloads now get 400 instead of being saved.
  - **Status**: ✅ **Resolved 2026-11-13.**
- **New `Schedules/ScheduleTimeRules`.**
  - `TryParseTime` accepts only `H:mm`, `HH:mm` or `HH:mm:ss`, with Persian or Arabic digits normalized, and the result must be under 24 h. "10" is no longer read as 10 days.
  - `FitsInDay` requires a duration above 0 and at most 24 h, with the booking ending by midnight.
- **Validators.**
  - New shared base `ScheduleCommandValidator<T>`, used by `CreateScheduleCommandValidator` and the new `UpdateScheduleCommandValidator` (rescheduling had no validator).
  - Rules: valid Persian date, duration within 0–1440, a given time must parse, and a timed booking must fit in the day. Update also requires `Id > 0`.
  - `CreateApointmentValidator` adds: no past date, duration and time ranges, and fits-in-day.
- **Handlers.**
  - `CreateSchedule` and `UpdateSchedule` return `Invalid` when a time is given but unparseable. Before, the time was silently dropped and every availability check was skipped.
  - `CreateApointment` now applies the shared working-time rule (tenant hours and slot interval; no hall, so no shifts).
- **Tests.** `Schedules/ScheduleTimeRulesTests` (19 cases, including the zero-duration boundary that the overlap rule cannot see). The `OnlineBookingTests` fixture date was moved to the future. Suite: 272.
- **Frontend impact.** Invalid payloads (zero duration with a time, malformed time, past online date) now get a validation failure instead of being saved.

- [x] **[APP-204]**: Post-commit failures are reported as failures (or crash on rollback) although data was committed; exception text returned to clients
  - **Priority & Layer**: HIGH — Application
  - **Files & Lines**: `Schedules/Commands/CreateApointment/CreateApointmentHandler.cs` L184-244 (`catch (Exception ex) { await transaction.RollbackAsync(ct); return Failed(ex.Message); }` wraps dispatch after `CommitAsync`); `Families/Commands/CreateFamilyWithDetails/CreateFamilyWithDetailsCommandHandler.cs` L224-234; `Families/Commands/UpdateFamilyWithDetails/UpdateFamilyWithDetailsCommandHandler.cs` L230-233; `Families/Events/FamilyRegisterEventHandler.cs` L25-27 (`SingleAsync` on template key)
  - **Problem Analysis**: Domain events are dispatched after commit but inside the `try`. Any exception from an event handler (e.g. `FamilyRegisterEventHandler` `SingleAsync` when the tenant has no welcome template, SMS/DB errors, cancellation) lands in `catch`: CreateApointment calls `RollbackAsync` on an already-committed transaction (throws → unhandled 500), CreateFamilyWithDetails returns `Failed(ex.Message)` for a family that exists — the user retries and gets "duplicate mobile". All three handlers return raw `ex.Message` (e.g. "Sequence contains more than one element"), violating "never return exception.Message" and "no exceptions for control flow". Same issue already noted under MAJ-02 (outbox) — this is the concrete per-handler impact.
  - **Exact Refactoring Plan**: 1. Remove the broad `catch` blocks; let unexpected exceptions reach the global `IExceptionHandler`. 2. Dispatch events outside the transaction scope and swallow+log handler failures (or move to outbox, MAJ-02) so a committed write always returns `Ok`. 3. `FamilyRegisterEventHandler`: `FirstOrDefaultAsync` and return when no template. 4. Prefer `uow.ExecuteInTransactionAsync` over manual begin/rollback.
  - **Web Forms Frontend Impact**: None (Internal refactor) — error messages become generic ProblemDetails text.
  - **Status**: ✅ **Resolved 2026-11-13.**
- `DomainEventDispatcher` runs only after commit. A failing handler is now logged (`LogError` with the event type) and the remaining events still run. If the request was cancelled after the commit, the dispatcher logs that and skips the events. Either way, a committed write always returns its normal result. Durable delivery is still the outbox, MAJ-02.
- `CreateApointment`, `CreateFamilyWithDetails` and `UpdateFamilyWithDetails` no longer have a `catch (Exception)` that returned `ex.Message`; for CreateApointment, the catch also called `RollbackAsync` after the commit. Unexpected failures now reach the global `IExceptionHandler` (ProblemDetails). An exception before the commit rolls back through the disposed transaction.
- `FamilyRegisterEventHandler` uses `FirstOrDefaultAsync`: a tenant without a welcome template gets no SMS. Before, `SingleAsync` threw.
- Not done: the move to `ExecuteInTransactionAsync` for these handlers (plan step 4). They have many early returns that use the dispose-rollback pattern, which behaves correctly now.
- Test: `Events/DomainEventDispatcherTests`. Suite: 273.
- Frontend impact: unexpected errors show generic ProblemDetails text instead of exception text.

- [x] **[APP-205]**: Duplicate-mobile protection is broken on family update and missing at DB level, which breaks online booking for that mobile
  - **Priority & Layer**: HIGH — Application / Persistence
  - **Files & Lines**: `Families/Commands/UpdateFamilyWithDetails/UpdateFamilyWithDetailsCommandHandler.cs` L19-33, L81-95; `CreateFamilyWithDetails/CreateFamilyWithDetailsCommandHandler.cs` L29-43, L70-83; `Schedules/Commands/CreateApointment/CreateApointmentHandler.cs` L66-70 (`SingleOrDefaultAsync` by mobile); `Persistence/Configuration/PersonConfig.cs` (no index on `Mobile`); `Shared/Extentions/PhoneExtentions.IsValidMobile`
  - **Problem Analysis**: Update runs the check only when `request.Father.Id.HasValue` (a newly added parent with an existing mobile passes), selects `x.FatherId` even when the match was on `Mother.Mobile` (wrong person compared), does not exclude the current family, and compares `long?` with `0`. Create is check-then-insert without a lock or unique index (race). `IsValidMobile` only checks `StartsWith("09") && Length == 11` (accepts non-digits, no Persian-digit/`+98` normalization), so the same number can be stored in different forms. Once two families share a mobile, `CreateApointment`'s `SingleOrDefaultAsync` throws → online booking fails for that customer (ex.Message leaked, see APP-204).
  - **Exact Refactoring Plan**: 1. Normalize mobiles (Persian/Arabic digits → ASCII, `+98`/`0098` → `0`) in one Shared helper used by validators and handlers; regex `^09\d{9}$`. 2. Update: `AnyAsync(p => p.Mobile == m && p.Id != request.X.Id && !belongsToThisFamily)` for both parents regardless of `Id`. 3. Add a filtered unique index `(TenantId, Mobile) WHERE Mobile IS NOT NULL AND Deleted = 0` on Person (migration; clean duplicates first) and map the violation to `Result.Conflict`. 4. CreateApointment: handle multiple matches deterministically instead of `SingleOrDefault`.
  - **Web Forms Frontend Impact**: None (Internal refactor) — duplicates now consistently rejected.
  - **Status**: ✅ **Resolved 2026-11-13.**
- **Normalization (`NormalizeMobile`).** Now also accepts Persian or Arabic-Indic digits, spaces and dashes.
- **Validity checks.** `IsValidMobile` is strict: `09` followed by 9 ASCII digits. Before, it accepted any 11 characters starting with "09". `CheckMobile` in validators accepts any spelling that normalizes, and handlers store the canonical form.
- **New `Families/FamilyMobileGuard`.** A mobile belongs to one non-deleted family. Persons are kept when their family is deleted (see the handler comment), so this can't be a unique index on `Person` without breaking re-registration. Instead every check-then-write on a mobile runs under `sp_getapplock("family-mobile:{tenant}:{mobile}")` inside the caller's transaction (CLAUDE.md "unique index, rowversion **or locking**").
- **`UpdateFamilyWithDetails`.** Checks both parents against any **other** family (excluding `request.Id`), whether the parent is new or existing. Before:
  - only parents with an `Id` were checked;
  - when the match was on the mother, it compared `FatherId`.
- **`CreateFamilyWithDetails`.** Same lock and check; duplicates → `Conflict`.
- **`CreateApointment`.** Normalizes the mobile and takes the same lock. The family lookup is `OrderBy(Id).FirstOrDefault`, so legacy duplicates no longer throw.
- **Data check.** The local dev DB has no duplicate Person mobiles.
- **Tests.** `Security/MobileNormalizationTests` (+7 cases). Suite: 280.

- [x] **[APP-206]**: UpdateFamilyWithDetails lets the caller overwrite/delete any Person by id and crashes on null collections
  - **Priority & Layer**: HIGH — Application
  - **Files & Lines**: `Families/Commands/UpdateFamilyWithDetails/UpdateFamilyWithDetailsCommandHandler.cs` L36-41, L71-75, L98-103, L133-138, L143-147, L190-195; `Families/Commands/Shared/FamilyUpsertValidator.cs` L15-30
  - **Problem Analysis**: `request.Father.Id` / `request.Mother.Id` are loaded and updated (or `Remove`d when the DTO is empty) without verifying they are this family's `FatherId`/`MotherId` — within a tenant any person (another family's parent) can be rewritten, re-linked or deleted. The family itself is loaded only *after* those writes with `SingleAsync` (not-found → exception). `request.Children` is dereferenced without a null check (Create checks it). Validator: `RuleFor(x => x.Father.Mobile)` / `HasData()` throw `NullReferenceException` when `Father`/`Mother` is omitted; `CheckPersonName` always returns true (dead rule). Update writes `Desc/Phone/Address` as null while Create coalesces to `""` (drift).
  - **Exact Refactoring Plan**: 1. Load the family first (`FirstOrDefaultAsync` → `Result.NotFound`). 2. Accept parent ids only if they equal `family.FatherId/MotherId`; otherwise `Result.Forbidden`/`Invalid`. 3. `request.Children ?? []`. 4. Validator: `.When(x => x.Father != null)`, `SetValidator` for `PersonDto`, remove/implement `CheckPersonName`. 5. Same coalescing as Create. 6. Single `SaveChangesAsync` (navigation-based parent creation).
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Status**: ✅ **Resolved 2026-11-13.**
- **Load first.** `UpdateFamilyWithDetails` loads the family first, with its parents and children; a missing family returns `NotFound` (was `SingleAsync` after the writes).
- **Parent ids.** A sent parent id must equal the family's own `FatherId`/`MotherId`, otherwise `Invalid`. Before, any person of the tenant could be rewritten, re-linked or deleted by id.
- **Parent upsert.** Parents are updated in place, or created through the navigation when the family had none. A parent sent without data is unlinked, not deleted: persons outlive families, are referenced by notifications and logins, and only linked parents count for APP-205.
- **Single save.** The handler now does one `SaveChangesAsync`.
- **Other fixes.** `Children` defaults to an empty list (was a NullReferenceException). `Desc`, `Phone` and `Address` are coalesced to `""`, and parent names to `"-"`, as in Create.
- **Validator.** Parent rules run only when the parent is sent (`When(Father != null)`, which was a NullReferenceException), parent ids must be > 0, and the always-true `CheckPersonName` was removed.
- **Behaviour change.** Clearing a parent no longer deletes the Person row.
- **Tests.** `Families/FamilyUpsertValidatorTests` (2); the suite is at 282.

### Application — Invoices, Transactions, Costs, Products, Project Workers

- [x] **[APP-302]**: For Toman tenants, the amount sent to Zarinpal verify does not match the amount charged, the `IsToman` flag is never saved, and no gateway checks the confirmed amount
  - **Priority & Layer**: HIGH — Application (Transactions) / Domain (OnlinePayment)
  - **Files & Lines**: `Transactions/Commands/CreateOnlinePayment/CreateOnlinePaymentCommandHandler.cs` L152 (`Amount = json.IsToman ? Price*10 : Price`); `CustomerCreateOnlinePayment/CustomerCreateOnlinePaymentCommandHandler.cs` L150; `OnlinePaymentSetResult/OnlinePaymentSetResultCommandHandler.cs` L77 (`Amount = (long)onlinePayment.Price`); `Studio.Domain/Entities/OnlinePayment.cs` ctor (sets `PriceUnit` but never `IsToman`); `Studio.Infrastructure/Services/Payments/PG/NovinArian/NovinPaymentGateway.cs` `VerifyAsync` (amount not sent or compared)
  - **Problem Analysis**: `BeginAsync` sends the amount in Rial (`Price*10` for Toman tenants), but `VerifyAsync` sends `onlinePayment.Price` unscaled (Toman). Zarinpal v4 rejects a verify whose amount differs from the request (-50/-51). So for Zarinpal + `IsToman=1` tenants every payment is captured but never verified, and the customer is charged and then auto-refunded after 72h. `OnlinePayment.IsToman` is never assigned in the constructor, so the column is always `false` and the verify step cannot recover the unit. The Novin path never compares the confirmed amount with `onlinePayment.Price`. The ledger credits `BesPrice = onlinePayment.Price` without checking what the gateway confirmed. Needs confirmation: which tenants run Zarinpal with `IsToman=1`.
  - **Exact Refactoring Plan**:
    1. Set `IsToman = isToman` in the `OnlinePayment` constructor. Add a domain method `long GatewayAmountRial() => (long)(IsToman ? Price * 10 : Price)`.
    2. Use `GatewayAmountRial()` for both `PGBeginRequest.Amount` and `PGVerifyRequest.Amount`. Persist the Rial amount sent (`GatewayAmount` column) so verify uses exactly the begin value.
    3. Extend `PGVerifyResponseData` with `ConfirmedAmount` (Zarinpal/Novin both return it). In the handler, refuse to credit and log an alert when `ConfirmedAmount != GatewayAmount`.
    4. Backfill `IsToman` from `PriceUnit = 'IRT'` in a data migration.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Related**: APP-301
  - **Status**: ✅ **Resolved 2026-11-13.**
- **Unit saved:** the `OnlinePayment` constructor now sets `IsToman`. Before, only `PriceUnit` was set.
- **One amount rule:** new domain method `GatewayAmountRial()` returns `Price × 10` for Toman, otherwise `Price`. Both begin paths (`CreateOnlinePayment`, `CustomerCreateOnlinePayment`) and `OnlinePaymentSetResult` verify use it. Verify used to send `Price` unscaled. Zarinpal rejects a verify whose amount differs from the request, so Toman payments were captured, never verified, then auto-refunded.
- **Backfill:** data migration `20261113070415_BackfillOnlinePaymentIsToman` sets `IsToman = 1` where `PriceUnit = 'IRT'`. No schema change; applied to the local dev DB.
- **No `GatewayAmount` column:** `Price` and `IsToman` are stored and fixed after begin, so verify recomputes exactly the begin value.
- **Not done (needs confirmation):** comparing a confirmed amount from the gateway.
  - Zarinpal v4 verify returns no amount; it checks the sent amount itself (-50/-51).
  - Novin's `confirm` uses only the token, which is bound to the amount at begin. Its documented response (`Status`, `RRN`, `Token`) has no amount field.
  - Adding `ConfirmedAmount` would mean inventing fields.
- **Still to confirm:** which tenants run Zarinpal with `IsToman=1`.
- **Tests:** `Payments/GatewayAmountTests` (2). Suite: 284.

- [x] **[APP-303]**: `UpdateInvoiceCommand` has no validator because its validator targets the wrong type, so the client can control `SumPrice`; Create validators run twice
  - **Priority & Layer**: HIGH — Application (Invoices, Costs)
  - **Files & Lines**: `Invoices/Commands/UpdateInvoice/UpdateInvoiceCommandValidator.cs` L7 (`AbstractValidator<CreateInvoiceCommand>`); `Costs/Commands/UpdateCost/UpdateCostCommandValidator.cs` L8 (same mistake, patched by manual registration in `Studio.Application/ConfigureServices.cs` L24); `UpdateInvoiceCommandHandler.cs` L31-39, L105, L120-121
  - **Problem Analysis**: `AddValidatorsFromAssembly` registers `UpdateInvoiceCommandValidator` as `IValidator<CreateInvoiceCommand>`. MS DI does not resolve contravariant generics, so `ValidationBehaviour<UpdateInvoiceCommand,…>` gets no validators. `Invoice/Update` therefore accepts negative `DiscountPrice`/`DiscountPercent`, an empty or null `InvoiceDetails` (null → `NullReferenceException` at L31 → 500), and an empty date. With empty details, `invoice.SumPrice = request.SumPrice` (L105) stays client-supplied, because the recompute only runs `if (InvoiceDetails.Any())`. The client can then set any invoice total and ledger debit. Meanwhile `CreateInvoiceCommand` and `CreateCostCommand` each run two validators, which duplicates error messages. `UpdateCost` was fixed by a one-off manual registration rather than by fixing the generic type. This breaks CLAUDE.md "FluentValidation validators auto-registered … executed by ValidationBehaviour".
  - **Exact Refactoring Plan**:
    1. Change both validators to `AbstractValidator<UpdateInvoiceCommand>` / `AbstractValidator<UpdateCostCommand>`. Use `Include(new CreateInvoiceCommandValidator(localizer))` plus `RuleFor(x => x.Id).GreaterThan(0)`.
    2. Remove the manual `AddTransient<IValidator<UpdateCostCommand>, …>` line.
    3. Handlers: always compute `SumPrice` from the details and ignore `request.SumPrice`. Reject an empty details list in the domain.
    4. Add a unit test that resolves `IEnumerable<IValidator<T>>` for each command and asserts count == 1.
  - **Web Forms Frontend Impact**: Breaking Change (minor) — invalid `Invoice/Update` payloads that were accepted before now return 400 `ValidationProblemDetails`; duplicate error messages on Create disappear.
  - **Status**: ✅ **Resolved 2026-11-13.**
- **Validators target their own commands.** `UpdateInvoiceCommandValidator` and `UpdateCostCommandValidator` now target `UpdateInvoiceCommand`/`UpdateCostCommand`. Each one is `Include(Create…Validator)` plus `Id > 0`.
  - The manual `IValidator<UpdateCostCommand>` registration is gone.
  - Invoice updates are validated for the first time. The 0–100 discount-percent rule now applies there too (update had only ≥ 0).
  - Creates no longer run two validators, so error messages are no longer duplicated.
- **Invoice totals.** Both invoice handlers reject a null or empty `InvoiceDetails` with `Invalid` (was a NullReferenceException). They always compute `SumPrice` from the items: update had `invoice.SumPrice = request.SumPrice`, which a client could set when it sent no items.
- **Tests.** `Validation/ValidatorRegistrationTests`: exactly one validator for each invoice and cost command, and no request type with more than one validator. Suite: 286.
- **Frontend impact (minor).** Invalid `Invoice/Update` payloads now get a validation failure.

- [x] **[APP-304]**: Changing an invoice's family leaves its ledger rows on the old family
  - **Priority & Layer**: HIGH — Application (Invoices)
  - **Files & Lines**: `Invoices/Commands/UpdateInvoice/UpdateInvoiceCommandHandler.cs` L103 (`invoice.FamilyId = request.FamilyId`), L167-201 (payments updated without `FamilyId`)
  - **Problem Analysis**: Update overwrites `invoice.FamilyId`, but the existing `InvoicePrice`/`InvoiceDiscount` transactions (and any customer payments linked to the invoice) keep the old `FamilyId`. Balances are always computed as `Family.Transactions.Sum(Bed - Bes)` (e.g. `GetInvoicesQueryHandler` L53-54, `CustomerCreateOnlinePayment` L34). After the edit, the old family still owes the invoice and the new family owes nothing, and the SMS shows the wrong family's balance. `request.ProjectId` is silently ignored on update, unlike Create.
  - **Exact Refactoring Plan**:
    1. Decide the rule. Recommended: forbid a family change when the invoice has non-system payments (`PayRegard` not InvoicePrice/InvoiceDiscount) and return `Result.Conflict`. Otherwise move the system rows.
    2. When the change is allowed, set `FamilyId` on the `InvoicePrice`/`InvoiceDiscount` transactions in the same `SaveChangesAsync`.
    3. Put this in an `Invoice.ChangeFamily(newFamilyId)` domain method that updates its owned `Payments`.
    4. Either apply `ProjectId` on update (with validation that the project belongs to the family) or document that it is immutable.
  - **Web Forms Frontend Impact**: None (Internal refactor); Breaking Change only if a family change with existing customer payments becomes a 409.
  - **Status**: ✅ **Resolved 2026-11-13.**
- New domain method `Invoice.ChangeFamily(newFamilyId)` moves the invoice together with its InvoicePrice and InvoiceDiscount ledger rows, in the same `SaveChangesAsync`.
- `UpdateInvoice` refuses the change (`Conflict`) when any other payment row is linked to the invoice. Money one family paid can't silently move to another family.
- `UpdateInvoice` now uses `FirstOrDefaultAsync` for the invoice and the family, returning `NotFound`. Before, `SingleAsync` made the null check unreachable.
- `ProjectId` is documented as fixed at creation, so it is still ignored on update.
- Tests: `Invoices/InvoiceChangeFamilyTests` (2). Suite: 288.

- [x] **[APP-306]**: Payment initiation is check-then-act, so the same debt can be paid twice through parallel sessions
  - **Priority & Layer**: HIGH — Application (Transactions)
  - **Files & Lines**: `Transactions/Commands/CreateOnlinePayment/CreateOnlinePaymentCommandHandler.cs` L83-90 (`isPaid` per short URL, no lock); `CustomerCreateOnlinePayment/CustomerCreateOnlinePaymentCommandHandler.cs` L78-87 (`isPaid = false` TODO stub); `OnlinePaymentSetResult/OnlinePaymentSetResultCommandHandler.cs` (never re-checks whether the short URL / debt is already settled)
  - **Problem Analysis**: Each call to `PaymentGateway/Create` with the same token opens a new `OnlinePayment` and gateway session. The only guard is "a verified payment already exists for this short URL", which is checked before the gateway redirect and never again at verify time. Two tabs or a double-click give two open sessions, both can be paid, and both are credited (`BesPrice = Price`), so the customer is charged twice. The customer-panel flow has no guard at all (`isPaid` hard-coded `false`). Each session uses the full current `DebitPrice`, so paying in two tabs doubles the payment.
  - **Exact Refactoring Plan**:
    1. At begin, run under `sp_getapplock("pay:{familyId}" or "pay:shorturl:{id}")` in a transaction. Reuse or expire existing pending `OnlinePayment` rows for the same short URL/family instead of creating new ones.
    2. At verify (inside the APP-301 lock), if the short URL already has a verified payment, or the family debt is already ≤ 0, still record the money: a verified gateway payment must be credited. Flag the row as overpayment (`NeedsRefund`) and alert staff.
    3. Implement the customer `isPaid` check (pending/verified sessions for the family within N minutes).
  - **Web Forms Frontend Impact**: None (Internal refactor); the second click returns a "payment already in progress" message on `r.aspx` / CustomerPanel.
  - **Status**: ✅ **Resolved 2026-11-13.** New `Transactions/OnlinePaymentGuard`.
- **Begin:** both begin handlers (`CreateOnlinePayment` for short links, `CustomerCreateOnlinePayment` for the customer panel) now run check plus begin in `ExecuteInTransactionAsync`, under `sp_getapplock("online-payment-family:{tenant}:{family}")`. The gateway call is included, so a parallel request sees the new session's authority.
- **Refusal:** begin returns `Conflict` ("a payment is in progress") while the family has a session that reached the gateway (`Authority != null`) and is not verified, within a 3-minute window. The window is short so a customer who closed the gateway page can retry soon.
- **Customer panel:** the `isPaid = false` TODO is replaced. The debt is re-read under the lock, and `≤ 0` → "already paid".
- **Verify:** a verified payment is always credited, since the money was received. If the same short link already has another verified payment, a `LogWarning` "Possible double payment" with payment, family and short-link ids flags it for staff.
- **Not done:** no `NeedsRefund` column or staff UI. The structured log warning is the alert.
- **Tests and fixtures:** the integration test constructor now passes a logger. The `OnlineBookingIntegrationTests` fixture now books inside the tenant's work hours, because APP-203 applies them to online bookings.
- **Verified:** suite 288 and integration tests 14/14 on the local SQL Server.
- **Frontend impact:** a second click or tab within 3 minutes gets the "payment in progress" message.

### Application — Notifications, Templates, ShortUrl, Tags, Tracks, BasicInfo, Dashboard

- [x] **[APP-400]**: `CreatePaymentNotification` ignores the send result and the final save result, so it schedules automatic cancellation of an appointment whose deposit link never reached the customer
  - **Priority & Layer**: HIGH — Application (Notification)
  - **Files & Lines**: `Features/Notification/Commands/CreatePaymentNotification/CreatePaymentNotificationHandler.cs` — `Handle` lines 146-170 (duplicate guard), 232-240 (`res` from `SendAllAsync` never checked), 242-269 (reminder and expiry schedules added, `SaveChangesAsync` result discarded), 279-383 (`GetNotificationDepositPaymentReminderAsync` creates another short URL per person); `Features/Families/Services/SendNotificationService.cs:89-165`
  - **Problem Analysis**:
    1. `SendAllAsync` returns `Ok` with a per-person error array even when every SMS failed (for example, SMS not configured). The handler never reads `res` and still adds `DepositPaymentExpired` schedules. `MinutelySmsSenderWorker` then **cancels the appointment** at expiry ("لغو سیستمی به علت عدم پرداخت بیعانه") even though the customer never got a link. If `SendAllAsync` fails outright (no mobile numbers), the handler still answers "پیام ها به صف ارسال اضافه شدند".
    2. `await uow.SaveChangesAsync(ct);` at line 269 discards its `Result`. If saving the reminders or expiries fails, the user still sees success.
    3. The flow is not atomic. Each person costs `ShortUrlRepo.GenerateUrlAsync` (a SaveChanges), a `Notification` insert (a SaveChanges), an SMS, and another SaveChanges, and the schedules come in a final SaveChanges after the SMS has been sent. This breaks CLAUDE.md "One command = one transaction … dispatch side effects after commit". CRIT-07 is marked Done, but this handler is still not covered.
    4. The "already sent" guard (`hasActiveUrl`, lines 159-170) is a check-then-act with no lock. A double click sends two deposit links and creates two sets of reminders and expiries.
    5. Each reminder generates its own extra active `ScheduleDeposit` short URL (line 355), so one booking ends up with 2–4 live payment links.
  - **Exact Refactoring Plan**:
    1. Return `Result.Failed/Invalid` when `SendAllAsync` fails, or when every per-person result failed. Only create reminder and expiry schedules for recipients whose send succeeded.
    2. Check the final `SaveChangesAsync` result and return it if it failed.
    3. Restructure the handler: under `uow.AcquireExclusiveLockAsync($"deposit-link:{scheduleId}")` inside `ExecuteInTransactionAsync`, re-check `hasActiveUrl`, insert the ShortUrls, the `Notification` rows (status pending) and the `NotificationSchedule`s, then commit **once**. Send the SMS after commit, either inline (then update the status) or, better, let the worker pick up pending notifications (outbox, MAJ-02).
    4. Reuse the URL that was generated for the person's first SMS in the reminder text instead of generating a new token.
  - **Web Forms Frontend Impact**: None (Internal refactor). Failures now return `success:false` with a message, which the frontend already handles.
  - **Status**: ✅ **Resolved 2026-11-13.**
- **One transaction.** `CreatePaymentNotificationHandler` now runs in a single `ExecuteInTransactionAsync`. For a deposit link it also holds `sp_getapplock("deposit-link:{tenant}:{schedule}")`, and the "already paid" and "link already sent" checks run under that lock. A double click therefore sends one link, with one set of reminders and expiries.
- **Send outcome is checked.**
  - If `SendAllAsync` fails (for example, no recipient), the handler returns that failure.
  - If every per-person send failed, it returns `Failed` with their messages. Everything is rolled back: no live link, no automatic cancellation.
  - Reminder and expiry schedules are created only for recipients the first SMS actually reached. Before, an expiry for an unreached customer cancelled the booking.
- **Final save result.** The result of the final `SaveChangesAsync` is checked and returned on failure; it used to be discarded.
- **Link reuse.** The reminder repeats the link the person already received. Before, every reminder created a new active `ScheduleDeposit` link.
- **Per-recipient results.** `SendNotificationService` returns `PersonSendResult` (`PersonId`, `Url`) per recipient. The type is still `Result`, so the bulk `CreateNotification` caller is unchanged. Partial failures are added to the OK message list.
- **Known window.** The SMS is still sent inside the transaction. A database failure after sending would roll back the link in that SMS. The outbox (MAJ-02) removes this window.
- **Verification.** Build and suite: 288 tests.

- [x] **[APP-401]**: Bulk `CreateNotification` sends synchronously inside the HTTP request, has no recipient cap or idempotency, and reports "queued" even when everything failed
  - **Priority & Layer**: HIGH — Application (Notification / Families service)
  - **Files & Lines**: `Features/Notification/Commands/CreateNotification/CreateNotificationCommandHandler.cs:16-39`; `CreateNotificationCommandValidator.cs`; `Features/Families/Services/SendNotificationService.cs:20-166` (`SendAllAsync`; `SendAsync` throws `NotImplementedException`)
  - **Problem Analysis**: The message "پیام ها به صف ارسال اضافه شدند" ("added to the send queue") is false. `SendAllAsync` loops over every father and mother and, for each one, runs SaveChanges, then a Kavenegar HTTP call, then another SaveChanges, all on the request thread. `FamilyIds` is unbounded in the validator, so sending to hundreds of families runs past the IIS/HTTP timeout. When the client aborts, `ct` cancels partway: some SMS are sent, the rest are not, and a rows stays with `SentTime = FailedTime = null` ("ارسال نشده"). It is never retried because `RetrySend` only selects `FailedTime != null`. When the user resubmits, the families that already got the SMS get it again. Per-recipient failures are swallowed because the handler only checks `res.Success`. `SendAsync` is a public method that throws `NotImplementedException`.
  - **Exact Refactoring Plan**:
    1. Make the command enqueue only: insert `Notification` rows as pending in one SaveChanges and return their count. Have `MinutelySmsSenderWorker` (or a new `PendingNotificationSenderWorker` that creates a scope per batch) send pending rows and mark them sent or failed. This is the MAJ-02 outbox direction.
    2. Until that exists, add `RuleFor(x => x.FamilyIds.Length).LessThanOrEqualTo(N)` and `Text.MaximumLength(...)`, return the per-recipient failures (`Result<Result[]>`) instead of a fixed success message, and do the sending with `CancellationToken.None` after the batch insert.
    3. Remove `ISendNotificationService.SendAsync` or implement it.
  - **Web Forms Frontend Impact**: None (Internal refactor) as long as the envelope stays `{success,message,data}`. If `data` changes from `[ {message} ]` to a count, check the bulk-SMS page that calls `Notification/Create`.
  - **Status**: ✅ **Resolved 2026-11-13 (interim; full outbox = MAJ-02).**
- **Bounds:** the validator caps a bulk send at 200 distinct families (`CreateNotificationCommandHandler.MaxFamilies`) and the text at 1000 characters.
- **No cut-off mid-send:** the handler checks cancellation once before it starts, then sends with `CancellationToken.None`. Every recipient therefore ends up sent or failed. Before, a client abort left rows "not sent" that were never retried, and a resubmit sent duplicates.
- **Honest response:** instead of the fixed "added to the queue", the response says "sent to X of Y recipients" followed by each failure (same `{success, message, data: [ {message} ]}` envelope). If no recipient got the SMS, it returns `Failed` with the reasons.
- **Removed:** `ISendNotificationService.SendAsync`, which was public and threw `NotImplementedException`.
- **Still open:**
  - Sending still happens on the request thread (bounded now). Moving it to a pending queue plus a worker is MAJ-02.
  - No idempotency key.
- **Verified:** build, suite 288.

- [x] **[APP-402]**: The track list handlers load every track of the tenant with all details into memory, then filter and paginate there
  - **Priority & Layer**: HIGH — Application (Tracks)
  - **Files & Lines**: `Features/Tracks/Queries/GetTrackGrid/GetTrackGridQueryHandler.cs:12-82`; `GetMyFollowupsForCurrentUser/GetMyFollowupsForCurrentUserQueryHandler.cs:15-52`; `GetOpenTrackListByFamilyId/GetOpenTrackListByFamilyIdQueryHandler.cs:14-45`
  - **Problem Analysis**: `GetTrackGrid` runs `Include(Type, Family, CreatedBy, Details.CreatedBy).ToListAsync()` with tracking and no filter except family, type and reason. It then applies last-detail, date and search filters, `Count()`, `Skip/Take`, all in memory. Every grid page load reads the whole Track and TrackDetail tables of the tenant, and the cost grows without bound. `GetMyFollowups` loads every open track with every detail on each dashboard load. The in-memory `Contains` is case and culture sensitive, unlike the SQL collation, and throws `NullReferenceException` (500) when `Family.Title` or a legacy `Last.Desc` is null. This breaks CLAUDE.md "Reads: AsNoTracking + explicit Select projection; avoid in-memory work".
  - **Exact Refactoring Plan**:
    1. Project on the server. Use `uow.Tracks.AsNoTracking().Select(t => new { t, Last = t.Details.OrderByDescending(d => d.Id).Select(d => new {...}).FirstOrDefault() })` and apply the `LastTrackBy`, date and `searchText` filters on that projection in SQL. Then run `CountAsync` and `OrderByDescending(Id).Skip().Take()` and project to `TrackRowDto` in SQL.
    2. For `GetMyFollowups`, filter in SQL with `t.Details.OrderByDescending(d=>d.Id).First().NextTrackById == userId && …NextMiladiDate <= today`.
    3. Consider a `LastDetailId` or denormalised "last next date" column on `Track`, with an index on `(TenantId, IsCaseClosed)`.
  - **Web Forms Frontend Impact**: None (Internal refactor). Keep the `page`/`perPage` query names and the DTO shape.
  - **Status**: ✅ **Resolved 2026-11-13.** All three track queries now run as no-tracking SQL projections that read only the last detail of each track (`Details.OrderByDescending(Id).Select(...).FirstOrDefault()`).
- **`GetTrackGrid`:** every filter runs in SQL, as do `CountAsync` and `OrderByDescending(Id).Skip/Take`. That covers family, type and reason, the last-detail author, the date range on the last detail (`>= from`, `< to+1`) and the search (`LIKE`, collation-based and null-safe). Only the page is mapped to `TrackRowDto` in memory, for the Shamsi formatting.
- **`GetMyFollowupsForCurrentUser`:** the due filter runs in SQL: the last detail's `NextTrackById` is the current user and `NextMiladiDate` is before tomorrow.
- **`GetOpenTrackListByFamilyId`:** uses the same projection.
- **Unchanged:** the DTO shapes and the `page`/`perPage` names.
- **Not done:** the optional denormalized `LastDetailId` column (plan step 3).
- **Tests:** opt-in, read-only `Integration/TrackQueriesIntegrationTests` (2), passing on the local SQL Server. They cover translation and that the grid count equals the tenant's tracks. Suite: 288.

- [x] **[APP-403]**: `DeleteItem` only checks usage for 5 categories, so soft-deleting a referenced project type, step or track type silently hides dependent rows
  - **Priority & Layer**: HIGH — Application (BasicInfo)
  - **Files & Lines**: `Features/BasicInfo/Commands/DeleteItem/DeleteItemCommandHandler.cs:7-76` (`CheckCanDeleteAsync`)
  - **Problem Analysis**: The usage checks cover only ExpenseType, PayType, ScheduleCancelationReason, Hall and Location. `ProjectType` (`Schedule.PhotoTopicId` is a required `long`, plus `ProjectProjectTypes`), DesignerSteps, EditorSteps, AlbumSteps, TrackType, TrackFailureReason, HospitalOfBirth, album sizes and others can be deleted while in use. `SoftDeleteInterceptor` turns this into `Deleted = true`, and the `Item` query filter then hides the row. Where the relationship is required (for example `Schedule.PhotoTopic`), EF inner-joins the filtered principal, so the schedules or projects that use it **disappear** from lists (the known EF "required end of relationship has a global filter" pitfall). The cloned `NotificationTemplate` created in `CreateItem` for that item is left orphaned and active. Needs confirmation: the exact list of required FKs to `Item` per category (see `ScheduleConfig`, `ProjectConfig`, `TrackConfig`).
  - **Exact Refactoring Plan**:
    1. Replace the if-chain with a per-category usage-check map that covers every FK to `Item`: Schedules.PhotoTopicId, ProjectProjectTypes.ProjectTypeId, project step ids, Tracks.TypeId/CloseReasonId, Children.HospitalOfBirth, ProjectCheckListItems and so on. Return `Result.Conflict(...)` when the item is in use.
    2. When the delete is allowed, also soft-delete or deactivate `item.NotificationTemplate`, `PreStepNotificationTemplate` and the `ProjectTypeNotificationTemplate` overrides in the same SaveChanges.
    3. Restore the `Category.IsSystemic` guard, which is commented out (lines 18-21), or delete the comment.
  - **Web Forms Frontend Impact**: None (Internal refactor). `BasicData.aspx` already shows the `message` from a failed delete.
  - **Status**: ✅ **Resolved 2026-11-13.**
- **New port.** `IEntityUsageChecker` (Application), implemented by `Persistence/Repositories/EntityUsageChecker`. It walks the EF model's referencing foreign keys of `Item` and runs one `AnyAsync` per FK, so every relationship is covered: project types, steps, track types and reasons, hospitals, halls (`DefaultProjectTypeId`, `ParentId`) and FKs added later. Query filters apply, so only live rows of the tenant count.
- **`DeleteItem`.** Keeps its five specific messages. All usage failures now return `Conflict`; the generic in-use check suggests deactivating the item instead. The item's `ProjectTypeNotificationTemplate` overrides are removed with it. Its own cloned templates, when no other item uses them, are deactivated rather than deleted, which keeps the history of sent notifications. A missing item returns `NotFound`.
- **IsSystemic guard.** The commented-out `IsSystemic` guard was removed rather than restored. It is a per-category flag and would block deleting user-created items in system categories.
- **Tests.** Opt-in `Integration/EntityUsageCheckerIntegrationTests` passes on the local DB: a used project type is referenced and an unknown id is not. Suite: 291.

### Persistence

- [x] **[PERSIST-02]**: `InvoiceNumberInterceptor` can issue duplicate invoice numbers (soft-deleted rows ignored, query filter applied, race condition, batch inserts)
  - **Priority & Layer**: HIGH — Persistence (Interceptors)
  - **Files & Lines**: `Studio.Infrastructure.Persistence/Interceptors/InvoiceNumberInterceptor.cs` L16-31; `Configuration/Invoices/InvoiceConfig.cs` (no unique index on `TenantId, InvoiceNumber`, confirmed in snapshot)
  - **Problem Analysis**:
    - (a) `context.Set<Invoice>()` applies the global filter `Deleted == false`. If the highest-numbered invoice is soft-deleted, its number is reissued.
    - (b) The filter also adds `TenantId == CurrentTenantId`. In system scope (`CurrentTenantId == 0`) with an explicit `entity.TenantId`, `AnyAsync` returns false and every invoice gets number 1.
    - (c) Read MAX then write +1, with no lock and no unique constraint, is a check-then-act race. Two concurrent invoice creations get the same number. CLAUDE.md: "Concurrency-sensitive invariants must be enforced by the database".
    - (d) Several `Added` invoices in one `SaveChanges` all read the same MAX.
    - (e) Business logic (numbering) lives in an interceptor. CLAUDE.md: "never in middleware, filters, or interceptors".
    - (f) Only the async override exists, so a sync `SaveChanges()` skips numbering.
  - **Exact Refactoring Plan**:
    1. Move numbering into an Application service or port (`IInvoiceNumberGenerator`) called inside the create-invoice transaction. Under `AcquireExclusiveLockAsync($"invoice-number:{tenantId}")`, compute `MAX(InvoiceNumber)` with `IgnoreQueryFilters().Where(i => i.TenantId == tenantId)` (soft-deleted rows included). Alternatively use a per-tenant counter row updated with `UPDATE … OUTPUT`.
    2. Add a unique index `(TenantId, InvoiceNumber)` with a migration. First check for existing duplicates with a pre-migration script and renumber or report them.
    3. Handle multiple added invoices in one save by incrementing locally.
    4. Delete the interceptor once the generator is in place.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Merged duplicates**: also reported as APP-305.
  - **Merged detail**: Also from APP-305: invoice creation relies on this interceptor with no lock; serialize numbering with `AcquireExclusiveLockAsync("invoice-number:{tenantId}")` inside the create transaction (or a per-tenant sequence table) and add a unique `(TenantId, InvoiceNumber)` index.
  - **Status**: ✅ **Resolved 2026-11-13** (also closes APP-305).
- **Numbering moved out of the interceptor.** `InvoiceNumberInterceptor` is deleted. New `Application/Features/Invoices/InvoiceNumbering.AssignAsync` replaces it. `CreateInvoice` calls it inside `ExecuteInTransactionAsync`, together with the insert.
- **How the number is chosen.** Under `sp_getapplock("invoice-number:{tenant}")`, the next number is `MAX(InvoiceNumber)+1` with `IgnoreQueryFilters` and an explicit tenant, so soft-deleted invoices keep their numbers.
  - Fixes (a): numbers were reissued after a soft delete.
  - Fixes (b): system scope gave every invoice number 1.
  - Fixes (c): no more race between concurrent creates.
  - Fixes (f): the sync `SaveChanges` path is gone with the interceptor.
  - (d) cannot occur: one invoice is created per command.
- **Database backstop.** Migration `20261113071806_UniqueInvoiceNumberPerTenant` adds unique `UX_Invoice_TenantId_InvoiceNumber`. It first renumbers duplicate numbers: the live, then oldest, invoice of each group keeps its number, and the others get numbers above the tenant max.
- **Verified on the local DB.** It had exactly bug (a): soft-deleted #3 had been reissued to a live invoice. After migrating, the live invoice kept 3 and the deleted one became 4.
- **Tests.** Opt-in `Integration/InvoiceNumberingIntegrationTests` (rolled back). Integration 18/18, suite 292.

- [x] **[PERSIST-03]**: `ChangeValues` combined with `CreationInfoInterceptor` overwrites creation audit data (`CreatedById`, `CreationTime`) on every update
  - **Priority & Layer**: HIGH — Persistence (UoW + Interceptors)
  - **Files & Lines**: `Studio.Infrastructure.Persistence/UnitOfWork/StudioUnitOfWork.cs` `ChangeValues` L108-111; `Interceptors/CreationInfoInterceptor.cs` L16-25; caller `Studio.Application/Features/Projects/Commands/UpdateProject/UpdateProjectCommandHandler.cs` L164-180 (ProjectTime, Equipments, Staffs, Photos, Videos, Albums)
  - **Problem Analysis**: `ChangeValues` calls `Entry(old).CurrentValues.SetValues(new)`, which copies **all** scalar properties, audit and soft-delete columns included. The new objects come from `ProjectTimeBuilder.Build`, which never sets `CreatedById` or `CreationTime`. The update therefore sets `CreatedById = 0` and `CreationTime = 0001-01-01`, and also overwrites `Deleted`, `DeletedById`, `ModifiedById` and the rest. `CreationInfoInterceptor` then fires for any entry with `CreatedById == 0`, whatever its state, and stamps `CreationTime = DateTime.Now` and `CreatedById = current user`. Every project edit rewrites the "created by / created at" of all changed times and their children to the editor and the current time.
  - **Exact Refactoring Plan**:
    1. In `CreationInfoInterceptor`, only act on `entry.State == EntityState.Added`.
    2. In `ChangeValues`, after `SetValues`, restore the audit and tenant columns with `IsModified = false` for `Id`, `TenantId`, `CreationTime`, `CreatedById`, `Deleted`, `DeletedById` and `DeletedTime`. Better still, replace `ChangeValues` with explicit domain update methods on `ProjectTime` and its children (`oldTime.UpdateFrom(dto)`).
    3. Optionally mark `CreationTime` and `CreatedById` as `.Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore)` in `SetCreatableEntityConfig`, so EF never updates them.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Related**: APP-101
  - **Status**: ✅ **Resolved 2026-11-13** (with APP-101): `CreationInfoInterceptor` acts only on `EntityState.Added`; `ChangeValues` preserves creation info and links. Covered by `Projects/ChangeValuesPreservationTests.Creation_info_is_stamped_on_insert_only`.

- [x] **[PERSIST-05]**: Business keys have no unique constraints, so check-then-insert races are possible and `SingleOrDefault` can throw
  - **Priority & Layer**: HIGH — Persistence (Configuration)
  - **Files & Lines**: `Configuration/TenantConfig.cs` (`DomainName`, `ApiKey`: no index; used by `Readers/TenantDirectory.cs` for every request's tenant resolution and by `CreateTenantCommandHandler` L11 `AnyAsync`); `Configuration/UserConfig.cs` (`UserName`: no `(TenantId, UserName)` unique index, checked by `CreateUserCommandHandler` L30 / `UpdateUserCommandHandler` L25, read by Login); `Configuration/SettingConfig.cs` (no `(TenantId, Key)` unique index; `Repositories/SettingRepo.cs` uses `SingleOrDefaultAsync` at L19, L26, L82, L95, L121, and `TenantDirectory.SettingSql`); `Configuration/ShortUrlConfig.cs` (`Token`: no index, looked up by `UrlClickCommandHandler` L19 on a public endpoint); `Configuration/AuthKeyConfig.cs`
  - **Problem Analysis**: Uniqueness exists only as application checks. Concurrent requests can create two tenants with the same domain or API key, which makes tenant resolution ambiguous (`QueryFirstOrDefault` silently picks one). They can also create two users with the same username in a tenant (ambiguous login) or two setting rows for a key, after which `SingleOrDefaultAsync` throws and the request returns 500. Lookups on `ApiKey`, `DomainName` and `Token` are table scans. This breaks CLAUDE.md "Concurrency-sensitive invariants … must be enforced by the database".
  - **Exact Refactoring Plan**:
    1. Add a pre-migration duplicate-check SQL and clean up any duplicates.
    2. Add unique indexes: `Tenant(ApiKey)`, `Tenant(DomainName)`, `Setting(TenantId, Key)`, `ShortUrl(Token)`. Add `User(TenantId, UserName)` filtered on `[Deleted] = 0` (User is TPH on Person, so filter on `[Discriminator] = 'User'` as well).
    3. Map unique-violation `DbUpdateException`s (SqlException 2601/2627) to `Result.Conflict` in `StudioUnitOfWork.SaveChangesAsync` (see PERSIST-08).
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Related**: DOM-02, APP-411
  - **Status**: ✅ **Resolved 2026-11-13.**
- **New unique indexes** (migration `20261113072038_UniqueBusinessKeys`):
  - `UX_Tenant_ApiKey`
  - `UX_ShortUrl_Token`
  - `UX_Setting_TenantId_Key`
  - `UX_User_TenantId_UserName`, filtered to `Discriminator='User' AND Deleted=0 AND UserName <> ''`. Staff without a login name have an empty user name; the local DB has three such users in one tenant.
  - `Tenant.DomainName` already had `UX_Tenant_DomainName` (APP-004).
- **Duplicate guard:** before creating the indexes, the migration checks for duplicates and `THROW`s a clear error instead of guessing which row is right. `Scripts/PERSIST-05_find_duplicate_business_keys.sql` lists them (read-only). The local DB had none; the migration is applied there.
- **Error mapping:** `StudioUnitOfWork.SaveChangesAsync` maps unique violations (SqlException 2601/2627) to `Result.Conflict` with a "duplicate" message and logs a warning. Before, they were a generic failure. This is the part of PERSIST-08 that PERSIST-05 needs.
- **Tests:** opt-in `Integration/UniqueBusinessKeyIntegrationTests`; a duplicate Setting key is rolled back and returns `Conflict`. Integration 19/19, suite 293.

- [x] **[PERSIST-06]**: `usp_FamilyChild_LunarCalendar` applies `DAY()`/`MONTH()` to Shamsi strings and drops single-parent families
  - **Priority & Layer**: HIGH (Needs confirmation) — Persistence (SQL)
  - **Files & Lines**: deployed definition in `Migrations/20250910084351_InitScripts.cs`, mirrored in `Studio.Infrastructure.Persistence/Scripts/Scripts.cs` L51-55, L68, L109-110, L157-160; caller `Readers/FamilyEventsReader.cs`
  - **Problem Analysis**: `@TodaySh`, `@NextNDaysSh` and `Child.BirthDate` are Shamsi strings (`1404/08/19`). `DAY(...)`/`MONTH(...)` implicitly convert them to a Gregorian date. Shamsi day 31 in months 2, 4 and 6 (e.g. `1403/02/31`) is not a valid Gregorian date, and the result also depends on `SET DATEFORMAT` and year range. A single child with such a birth date can make the whole procedure fail for the tenant. Needs confirmation: run it on a DB that has such a row. The final `SELECT` also uses `INNER JOIN` on both `mother` and `father`, so families missing either parent never get birthday or month-anniversary events. Tenant predicates are present on the Child CTEs, which is correct.
  - **Exact Refactoring Plan**:
    1. Reproduce with a seeded child `BirthDate = '1403/02/31'`.
    2. Replace `DAY(x)`/`MONTH(x)` with `CAST(SUBSTRING(x, 9, 2) AS int)` / `CAST(SUBSTRING(x, 6, 2) AS int)`. Pass the day and month numbers as parameters from C# instead of Shamsi strings.
    3. Change the parent joins to `LEFT JOIN` and handle a NULL mobile.
    4. Ship this as a new migration (`ALTER PROCEDURE`). Never edit `InitScripts`.
  - **Web Forms Frontend Impact**: None (Internal refactor). More events appear for single-parent families.
  - **Status**: ✅ **Resolved 2026-11-13.**
- **Reproduced on the local DB.** With `@TodaySh='1405/02/31'`, the procedure failed: "Conversion failed when converting date and/or time from character string" (Msg 241).
- **Fix: new migration `20261113072240_FixLunarCalendarShamsiParts`.** It uses `CREATE OR ALTER`, so `InitScripts` stays untouched, and `Down` restores the old definition.
  - **Date parts:** the Shamsi day and month come from string positions with `TRY_CONVERT(INT, SUBSTRING(...))`, for the parameters and in `ORDER BY` (which also used `DAY()` on the Shamsi string). Before, `DAY()`/`MONTH()` converted the string as a Gregorian date.
  - **Malformed dates:** child birth dates must match `yyyy/MM/dd` (`LIKE`).
  - **Parents:** both parents are now `LEFT JOIN`ed. A family is kept when at least one parent exists; a missing parent gives ids `0` and empty names, which the non-nullable DTO needs. Before, single-parent families got no events.
  - **Also fixed, same procedure:**
    - A birthday window inside one month matched every earlier day of that month.
    - A month-anniversary window crossing a month end (28 → 04) matched nothing.
- **Verified:** after migrating, the same call returns rows, and a single-parent family now appears.
- **Tests:** opt-in `Integration/LunarCalendarProcedureIntegrationTests` (2 windows). Integration 21/21, suite 295.

### Infrastructure

- [x] **[INFRA-01]**: MinutelySmsSenderWorker: one bad row aborts the batch every minute and blocks notifications for all tenants
  - **Priority & Layer**: HIGH — Infrastructure (BackgroundServices)
  - **Files & Lines**: `Studio.Infrastructure/BackgroundServices/Notifications/MinutelySmsSenderWorker.cs` L60-72 (`OrderBy(SendAt).Take(100)`), L97 (`templates.Single(...)`), L131-137 (`schedule.PhotoTopic.Title`), L400/L421 (`invoice.Family.FatherId` with no `Include(Family)`), L549-552
  - **Problem Analysis**: The whole batch runs in one try/catch. `templates` is filtered to `Deleted == false`, so a `NotificationSchedule` whose template was soft-deleted makes `Single` throw. A schedule with a null `PhotoTopic`, or any `Invoice` schedule, throws `NullReferenceException`: the project has no lazy loading and `Family` is not included. Needs confirmation whether Invoice schedules are currently produced; the invoice SMS is sent from `CreateOrUpdateInvoiceEventHandler`. The failing row is never marked sent or canceled. On the next tick it is again first (oldest `SendAt`), so every later due reminder, deposit reminder, deposit-expiry cancel and project SMS for every tenant waits behind it indefinitely. This violates the CLAUDE.md rule that exceptions are for exceptional failures.
  - **Exact Refactoring Plan**:
    1. Wrap each `n` in its own try/catch. On failure, log `TenantId`/`NotificationScheduleId` and mark the row failed or canceled with a reason (add `FailCount`, give up after N), then continue.
    2. Replace `Single` with a lookup. If the template is missing or deleted, call `SetCanceledAsync(n, "template deleted")`.
    3. Include `Family` (and use `PhotoTopic?.Title`) in the Invoice and Schedule queries, or project to DTOs.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Status**: ✅ **Resolved 2026-11-13.**
- **Per-row isolation.** `MinutelySmsSenderWorker` processes each due row in its own DI scope and try/catch. The row is reloaded in that scope and skipped if it was cancelled or sent meanwhile. One bad row no longer aborts the batch, and a failed `SaveChanges` can no longer poison the change tracker for the next row.
- **Bounded retries.** A failure is logged with `NotificationScheduleId` and recorded in a fresh scope: `FailCount++` and `LastError` (internal, at most 1000 characters). After 5 attempts the row is cancelled with a reason, so it can't sit at the head of the queue (oldest `SendAt` first) for every tenant.
- **Missing template.** A deleted or missing template cancels the row ("template deleted"). The old `Single` threw.
- **Missing navigations.** Invoice schedules now `Include(Family)`; there is no lazy loading, so `invoice.Family` was always null. `schedule.PhotoTopic?.Title` is null-safe.
- **Migration.** `20261113072630_NotificationScheduleFailCount` adds `FailCount` (default 0) and `LastError` to `NotificationSchedule`; it is applied to the local DB.
- **Verification.** Build and suite (295) only. The worker is disabled in DEBUG (`#if DEBUG return`), so it was not run live.

- [x] **[INFRA-02]**: Tenant Excel export always throws when any project has a time; the frontend hides the failure as "already exported today"
  - **Priority & Layer**: HIGH — Infrastructure (Export) / Api
  - **Files & Lines**: `Studio.Infrastructure/Services/Export/ExcelExportService.cs` `AddProjectsSheetAsync` L171-191; `Studio.Domain/Entities/Projects/ProjectTime.cs` (`Staffs`, `Photos` have no initializer); frontend `MasPage.Master` L3311-3325
  - **Problem Analysis**: The query includes `ProjectTimes` but not `ProjectTimes.Photos`/`Staffs`, and those collections are null when not loaded. `p.ProjectTimes.SelectMany(x => x.Photos)` therefore throws `ArgumentNullException` for any tenant with at least one project time, so `TenantController.ExportData` returns 500 every time. The frontend error callback always shows "شما امروز یکبار خروجی گرفته‌اید", so users believe a backup exists when none was made. The computed `files`/`beneficiaries` are not even used, since the cell writes are commented out (TODO).
  - **Exact Refactoring Plan**:
    1. Remove the unused `files`/`beneficiaries` computation, or `Include(x => x.ProjectTimes).ThenInclude(t => t.Photos)` and `.ThenInclude(t => t.Staffs)` and guard with `?? []`.
    2. Add a unit test with a project that has a time.
    3. Frontend: show the server message or status instead of the hard-coded text. That needs a coordinated change and is noted here only.
  - **Web Forms Frontend Impact**: None (Internal refactor). The existing download flow starts working.
  - **Status**: ✅ **Resolved 2026-11-13.**
- **Cause.** `AddProjectsSheetAsync` computed `files` and `beneficiaries` with `SelectMany(Photos)` and `SelectMany(Staffs)` on collections that were never loaded (null). The export threw `ArgumentNullException` for any tenant with a project time. The results were never used anyway, since their cell writes were commented out.
- **Fix.** I removed that computation and the always-empty columns 10–15. Each project now gets one row. The query is `AsNoTracking`, and the start dates are ordered and null-safe.
- **Test.** Opt-in `Integration/TenantExportIntegrationTests` runs the full workbook against the local DB. It fails on the old code and passes now. Suite: 295.
- **Not done (frontend).** `MasPage.Master` still shows the hard-coded "شما امروز یکبار خروجی گرفته‌اید" for every error. It should show the server message; that needs a coordinated frontend change.

- [x] **[INFRA-03]**: Zarinpal adapter does not match the v4 API: wrong JSON casing and an `errors: []` deserialization failure
  - **Priority & Layer**: HIGH — Infrastructure (Payments)
  - **Files & Lines**: `Studio.Infrastructure/Services/Payments/PG/ZarrinpalPG/ZarinpalPaymentGateway.cs` L45-77, L98-127; `ZarrinpalPG/Models/*.cs`
  - **Problem Analysis**: `PostAsJsonAsync` uses web defaults (camelCase), so it sends `merchantId`/`callbackUrl`. Zarinpal v4 requires `merchant_id`/`callback_url`, so the request is rejected. Zarinpal returns `"errors": []` on success and `"data": []` on failure; deserializing an array into the object-typed `ZarinpalError`/`Data` throws `JsonException`, which surfaces as the generic "خطای سیستمی". `ref_id` never binds to `RefId`, so it is always 0. In BeginAsync the `success` flag is computed but ignored, so a non-100 code returns `Ok` with an unusable URL. Needs confirmation of which tenants have `PaymentGatewayName = Zarinpal`. Zarinpal checkout is effectively broken for them.
  - **Exact Refactoring Plan**:
    1. Add `[JsonPropertyName]` snake_case names to all Zarinpal models (or use `JsonNamingPolicy.SnakeCaseLower` options).
    2. Parse `data`/`errors` with `JsonElement`, checking `ValueKind`.
    3. Return `Result.Failed` when `Code` is not 100/101 in BeginAsync.
    4. Add contract tests with recorded sample responses.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Status**: ✅ **Resolved 2026-11-13.**
- **Requests:** request models now carry snake_case `[JsonPropertyName]` (`merchant_id`, `callback_url`, …). Before, the web defaults sent camelCase.
- **Responses:** the typed response models are replaced by `ZarinpalEnvelope`, a `JsonDocument` parser. `data` and `errors` can each be an object or an empty array. The typed models had thrown `JsonException`, which surfaced as "خطای سیستمی".
  - The body is read even on HTTP 4xx, so Zarinpal's own message and code reach the user.
  - `ResponseContent` stores the raw body.
- **Begin:** `BeginAsync` returns `Ok` only for `code == 100` with an authority; any other code is a failure. Before, it returned `Ok` with an unusable URL.
- **Verify:**
  - `100` and `101` (already verified) count as success, and `ref_id` is read (it was always 0).
  - A definitive gateway refusal, such as -50 amount mismatch, is `Ok` with `FinalSuccess = false` and Zarinpal's message.
  - Only an answer that can't be parsed is a failure the caller may retry.
- **Tests:** `Payments/ZarinpalContractTests` (7) use recorded v4 request and response shapes through a fake `HttpMessageHandler`. Suite: 302.
- **Still needs confirmation:** which tenants use `PaymentGatewayName = Zarinpal`. Not run against the live gateway (needs a merchant id).

- [x] **[INFRA-05]**: BirthdaySmsSenderWorker spins in a tight loop after any exception
  - **Priority & Layer**: HIGH — Infrastructure (BackgroundServices)
  - **Files & Lines**: `Studio.Infrastructure/BackgroundServices/Notifications/BirthdaySmsSenderWorker.cs` L44-220
  - **Problem Analysis**: The only delays are inside the `try` (L50, L58, L208). The `catch (Exception)` at L216 logs and goes straight back to the `while`. During a database outage or with a persistent bad row, the worker retries with no back-off, hammering SQL Server and flooding the logs. The Minutely worker delays at the top of its loop, so it is not affected.
  - **Exact Refactoring Plan**:
    1. Move `await Task.Delay(delay, stoppingToken)` into a `finally`, or use a `PeriodicTimer`.
    2. Add exponential back-off on consecutive failures.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Status**: ✅ **Resolved 2026-11-13.**
- `BirthdaySmsSenderWorker`'s `catch` now waits before retrying, with exponential back-off over consecutive failures: 5, 10, 20, 40 minutes, capped at the normal 1-hour delay.
- The error log includes the failure count and the wait (named placeholders).
- A successful run resets the counter.
- A cancellation during the back-off wait is a graceful shutdown.
- Before, the loop retried immediately and hammered SQL Server during an outage.
- Verified by build only: the worker is disabled in DEBUG (`#if DEBUG return`).

- [x] **[INFRA-06]**: SMS workers send at least once with no dedupe or instance lock, and auto-cancel races with deposit payment
  - **Priority & Layer**: HIGH — Infrastructure (BackgroundServices)
  - **Files & Lines**: `MinutelySmsSenderWorker.cs` L268-321 (deposit-expiry cancel), L542 (`SetSentAsync` after all sends), L616-674; `BirthdaySmsSenderWorker.cs` L223-278
  - **Problem Analysis**:
    - The SMS is sent before `NotificationSchedule.SentAt` is saved. A crash or recycle in between re-sends the SMS next minute. Unlike the birthday worker, the Minutely worker has no "already sent" check.
    - Neither worker takes a distributed lock. IIS overlapped recycling, or a second instance, runs two workers and sends duplicates, which costs money.
    - The deposit-expiry branch checks `isPaid` and then cancels the schedule and expires the pay links without the booking or payment lock. A payment verified between the check and the save leaves a paid but canceled booking. This breaks CLAUDE.md: check-then-act under a lock in a transaction.
    - When `SendNotificationsAsync` fails to save it returns 0, and the schedule is still marked sent, so the notification is silently lost.
  - **Exact Refactoring Plan**:
    1. Take `sp_getapplock("sms-worker")` per tick (or per row) through `AcquireExclusiveLockAsync`.
    2. Claim the row first (set `ProcessingAt` and save), then send, then mark it sent. Skip a person when a `Notification` already exists for `(NotificationScheduleId, PersonId)`, backed by a unique index.
    3. Run the deposit-expiry cancel under the same lock that `OnlinePaymentSetResult` uses (see INFRA-04), inside `ExecuteInTransactionAsync`.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Related**: APP-400
  - **Status**: ✅ **Resolved 2026-11-13.**
- **One worker instance per tick.** New `BackgroundServices/WorkerInstanceLock` holds `sp_getapplock("worker:{name}")` in an idle transaction on its own connection for the length of a tick. `MinutelySmsSenderWorker` (`minutely-sms`) and `BirthdaySmsSenderWorker` (`birthday-sms`) take it. A second instance (overlapped IIS recycle or scale-out) times out and skips the tick.
- **At most one SMS per (schedule row, person).** `SendNotificationsAsync` skips a person who already has a `Notification` for that `NotificationScheduleId`. A re-run after a crash between the SMS and `SentAt` therefore no longer sends again.
  - **No unique index.** Production can hold historical duplicates from the old double-send bug, which are real send history. A unique index would block the deployment or force deleting that history. The instance lock serializes runs, so the check cannot race.
  - **Trade-off.** A crash after the row is saved but before the SMS leaves a "not sent" row that can be re-sent manually, rather than a duplicate paid SMS.
- **No lost notifications.** A failed notification save now throws, so INFRA-01 counts and retries it. Before, it returned 0 and the schedule row was still marked sent.
- **Text bug.** Each recipient now gets their own rendered text. Before, the template variable was overwritten, so the second parent received the first parent's text.
- **Deposit-expiry race.** The paid check, booking cancel and link expiry now run in one `ExecuteInTransactionAsync` under the new `ScheduleDepositLock.For(tenant, schedule)`. `OnlinePaymentSetResult.CreditAsync` takes the same lock before crediting a schedule deposit, so a payment can no longer land between "not paid" and "cancel". Expiry now also deactivates links with `ExpiresAt == null`.
- **Tests.** Opt-in `Integration/WorkerInstanceLockIntegrationTests`: a second instance is refused while the first holds the lock and allowed after release. Integration 23/23, including the payment-callback tests that now take the deposit lock. Suite: 302.

### Api

- [x] **[API-01]**: Users with more than one role never receive a JWT, so the multi-role login flow cannot work
  - **Priority & Layer**: HIGH — Api (AuthenticationController)
  - **Files & Lines**: `Studio.Api/Controllers/AuthenticationController.cs` `Login` L25-36; frontend `Login.aspx` L200-232
  - **Problem Analysis**: The token is issued only when `user.Roles.Count == 1`. Login.aspx shows a role-selector modal for several roles and then calls `redirectPageByRole`, but `res.data.token` is undefined and no endpoint issues a token for a chosen role (`GenerateToken` is called only here and in VerifyOTP). Every following `ajaxAuthCall` sends `Bearer undefined` and gets 401. Choosing the role is token-issuance business logic, and it sits in the controller (CLAUDE.md: thin controllers).
  - **Exact Refactoring Plan**:
    1. Add an `ITokenIssuer` port (Application), implemented by `JwtTokenHelper`.
    2. Add `LoginQuery.UserRoleId?` and a `SelectRole` command that re-validates the credentials, or uses a short-lived pre-auth token, and issues the role-bound JWT.
    3. Move the `Roles.Count == 1` logic into the handler.
    4. Frontend: call the new endpoint from the role-selector buttons.
  - **Web Forms Frontend Impact**: `Breaking Change` (additive) — new `Authentication/SelectRole` route; the Login.aspx role-selector must call it.
  - **Status**: ✅ **Resolved 2026-11-13** (premise corrected).
- **The multi-role flow already works.** `Login.aspx` calls `redirectPageByRole` without a token, stores `selectedRole` and logs in again. `LoginQuery.SelectedRole` narrows the roles to that one, and a token is issued. No new `SelectRole` route is needed, so there is no breaking change.
- **What changed:**
  - Token issuance moved out of the controller (thin controllers). New Application port `ITokenIssuer` is implemented by `Api/Helpers/JwtTokenHelper` and registered as a singleton that forwards to the existing helper.
  - `AuthenticationQueryHandler` issues the token when exactly one role remains.
  - `VerifyOTPCommandHandler` issues the customer token and clears `Roles`, as the controller did.
  - The `Login` and `VerifyOTP` actions now only send the request.
- **Verified:**
  - Build passes, suite 303.
  - Live API in Development, on the tenant origin: `Login` with bad credentials returns the `Unauthorized` envelope and `VerifyOTP` returns the `Validation` envelope. Both handlers resolve with the new port.
  - A successful login wasn't exercised; no known dev password.

- [ ] **[API-02]**: Upload/CreateDesignerPhotoForProject always throws NRE, and both upload actions orphan their files
  - **Priority & Layer**: HIGH — Api (UploadController)
  - **Files & Lines**: `Studio.Api/Controllers/UploadController.cs` L106-118 (`projectFile.ProjectTime.ProjectId` without `Include`), L69-81 and L130-131 (persisting commented out as TODO), L44/L100 (`file.Length` when `file` is null), L51-57 (`SingleAsync` gives 500 for an unknown project)
  - **Problem Analysis**: `ProjectPhotos` is loaded without `ProjectTime`, and there is no lazy loading. Evaluating `projectFile.ProjectTime.ProjectId` as a query parameter throws `NullReferenceException`, so every call from DesignerProcessPhoto.aspx / DesignerProcessAlbum.aspx returns 500. When an upload does succeed (CreateForProject), the `File` row is not linked to the project, so it is orphaned while still counting against the FTP capacity.
  - **Exact Refactoring Plan**:
    1. Move both actions into `UploadProjectPhotoCommand` / `UploadDesignerPhotoCommand` handlers. They load the project code through a projection (`Where(p => p.Id == x.ProjectTime.ProjectId)` inside one query), link the file, and return `Result.NotFound` for unknown ids.
    2. Do the capacity check in the handler, under a lock.
    3. Validate that `file` is not null.
  - **Web Forms Frontend Impact**: None (Internal refactor). Same routes and the same `Result<long>`.

---

## [MEDIUM]

### Security

- [ ] **[SEC-A08]**: `ChangePassword` does not ask for the current password and has no password policy
  - **Status**: 🟡 **Mostly done 2026-12-14** (AUTH plan 0-2). `PasswordPolicy` (8–64, common passwords, user name) on ChangePassword, CreateUser, UpdateUser and SetTenantUserPassword; `ChangePasswordCommand.CurrentPassword` is verified when sent. **Open:** (1) set `Authentication:Passwords:RequireCurrentPassword=true` once the frontend is deployed; (2) the same switch makes `User/Update` refuse a password for your own account; (3) old sessions are revoked in AUTH plan phase 1.
  - **Priority & Layer**: MEDIUM — Application (Authentication)
  - **Files & Lines**: `Features/Authentication/Commands/ChangePassword/ChangePasswordCommand.cs`, `ChangePasswordCommandHandler.cs`, `ChangePasswordCommandValidator.cs`; the same policy is missing in `Features/Users/Commands/CreateUser/CreateUserCommandValidator.cs` and `UpdateUser/UpdateUserCommandValidator.cs` (no `Password`/`UserName` rules).
  - **Problem Analysis**: Anyone holding a valid token (stolen token, XSS on a Web Forms page, shared workstation) can set a new password without knowing the old one, which makes the takeover permanent. The only rule is `NotEmpty`, so `"1"` is accepted. Other sessions stay valid after the change, because `ValidateUserSessionQuery` checks only `Active`.
  - **Exact Refactoring Plan**:
    1. Add `CurrentPassword` to `ChangePasswordCommand`. Verify it with `IPasswordHasher.Verify` and return `Result.Unauthorized` on mismatch.
    2. Add a shared `PasswordRules` validator extension (minimum length 8, not equal to the username), used by ChangePassword, CreateUser and UpdateUser (when a password is supplied).
    3. Add a `SecurityStamp`/`PasswordChangedAt` on `User`, put it in the JWT, and check it in `ValidateUserSessionQuery` so old tokens stop working (migration).
  - **Web Forms Frontend Impact**: `Breaking Change` — `MasPage.Master` (~line 2286) sends `{ password: newPassword }` and must add a current-password field (`currentPassword`).

- [ ] **[SEC-D05]**: Tenant secrets (SMS/FTP/gateway keys, tenant API key) are stored in plaintext in business tables
  - **Priority & Layer**: MEDIUM — Domain / Shared
  - **Files & Lines**: `Studio.Shared/Constants/SettingKeys.cs` (`KavenegarApiKey`, `FTPPassword`, `FTPUsername`, `Novin_CorporationPin`, `Novin_TerminalId`, `MerchentCode` stored as rows in `Setting.Value`); `Studio.Domain/Entities/Tenant.cs` `ApiKey`; consumers `KavenegarSmsSender`, `FtpUploader`, payment gateways, `TenantCreatedSeedData` L281
  - **Problem Analysis**: CLAUDE.md requires secrets to come from a secret store, never from committed config. Per-tenant credentials sit unencrypted in the same `Setting` key/value table as UI settings (`IsToman`, `ui_config`), behind the generic `GetSettingQuery(key)` and `SetSettingCommand`. Only server-side constant keys are used today, so there is no current leak (verified in `SettingController`). Even so, any future endpoint or export (`TenantController.ExportData`) that reads settings generically, or any DB backup, exposes every tenant's SMS, FTP and gateway credentials. `Tenant.ApiKey` is stored in plaintext and compared directly.
  - **Exact Refactoring Plan**:
    1. Split secret keys into an `ITenantSecretStore` port (Application), implemented in Infrastructure with ASP.NET Data Protection (or Always Encrypted) over a separate `TenantSecrets` table.
    2. Block secret keys in `SetSettingCommandValidator`/`GetSettingQuery` with an allow-list of non-secret keys.
    3. Store a SHA-256 hash of `Tenant.ApiKey` and compare hashes in constant time. Provide a one-off migration for existing keys.
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Related**: SEC-DB03, SEC-I04

- [ ] **[SEC-DB02]**: Seed data commits credentials and PII, and the design-time factory contains an `sa` password
  - **Priority & Layer**: MEDIUM — Persistence (Seed / Design-time)
  - **Files & Lines**: `Seed/UserSeed.cs` L15-16 (`UserName = "admin"`, `Password = "admin"`, plaintext); `Seed/TenantSeed.cs` L15-20 (`ApiKey = "SajadAPIkEYYYYy"`, owner's personal mobile and full name); `StudioDbContextFactory.cs` L12 (`User ID=sa;Password=1`, `LogTo(Console.WriteLine)`); `Seed/RoleUserSeed.cs` (unused)
  - **Problem Analysis**: The seeded admin is `Active=false, Deleted=true` and the seeded tenant is `Active=false`, so neither is exploitable today. But the values sit in source and in every migration's `HasData`. If someone re-activates the row, admin/admin works through the CRIT-10 rehash-on-login legacy path (Needs confirmation that plaintext fallback is still accepted). The same applies to the predictable API key once tenant 1 is activated (compare SEC-NEW-01). Personal phone and name are PII in the repo. A committed `sa` credential, even for local use, breaks CLAUDE.md "Secrets … never from committed" files.
  - **Exact Refactoring Plan**:
    1. Replace the seeded password with a PBKDF2 hash of a random value, or an unusable marker such as `"!"`, which the hasher rejects. Replace the API key with a random 32-byte value. Do both in a new migration via `HasData` changes.
    2. Replace the PII with placeholders.
    3. Make `StudioDbContextFactory` read `STUDIO_DESIGN_CONNECTION` from the environment or user-secrets and throw if it is missing.
    4. Delete `RoleUserSeed`.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Related**: SEC-A07

- [ ] **[SEC-DB03]**: Gateway and FTP secrets are stored in plaintext in `base.Setting`, in a column too short for the UI JSON
  - **Priority & Layer**: MEDIUM — Persistence (Configuration / Repositories)
  - **Files & Lines**: `Configuration/SettingConfig.cs` L19-21 (`Value` max 255); keys `FTPPassword`, `KavenegarApiKey`, `Novin_CorporationPin`, `MerchentCode` (`Studio.Shared/Constants/SettingKeys.cs`); `Repositories/SettingRepo.cs` `SaveUiConfigAsync` L91-114
  - **Problem Analysis**: Per-tenant secrets are kept in plaintext in a general settings table that any `SELECT` on `Setting` returns. Needs confirmation whether a settings list endpoint returns them to the browser. `ui_config` JSON is written to a 255-character column. `SaveUiConfigAsync` ignores the `Result` from `SaveChangesAsync`, so an overflow (truncation `DbUpdateException`) fails silently. That method currently has no callers.
  - **Exact Refactoring Plan**:
    1. Encrypt secret-valued settings with ASP.NET Data Protection behind an `ISecretSettingProtector` in Infrastructure, and never project them in read DTOs.
    2. Widen `Value` to `nvarchar(4000)` via a migration.
    3. Have `SaveUiConfigAsync` return `Result` and propagate it, or delete the method if it stays unused.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Related**: SEC-D05, SEC-I04

- [ ] **[SEC-F04]**: `PaymentGatewayController` has no explicit authorization, and the customer payment endpoint accepts any authenticated or anonymous caller
  - **Priority & Layer**: MEDIUM — Api / Application / Security
  - **Files & Lines**: `Studio.Api/Controllers/PaymentGatewayController.cs` (no `[Authorize]`/`[AllowAnonymous]`; no fallback policy in `Studio.Api/ConfigureServices.cs` L87-91); `CustomerCreateOnlinePaymentCommandHandler.cs` L21
  - **Problem Analysis**: CLAUDE.md requires "[Authorize] by default with explicit [AllowAnonymous]". `Create`/`Result` are intentionally public but not marked. `CreateCustomerPayment` should require the Customer role: anonymous → UserId 0 → `families.Single()` → 500, and a staff JWT is treated as a Person id (`User : Person`). There is no rate limiting on payment-session creation.
  - **Exact Refactoring Plan**:
    1. `[AllowAnonymous]` on `Create`/`Result`.
    2. A Customer role/policy on `CreateCustomerPayment`.
    3. A rate-limit policy on all three actions.
    4. Consider a global `RequireAuthenticatedUser()` fallback policy.
  - **Web Forms Frontend Impact**: None for `r.aspx`/`PayResult.aspx`/CustomerPanel; non-customer tokens get 403 on `CreateCustomerPayment`.

- [ ] **[SEC-F05]**: Worker descriptions and step changes ignore assignment and project-type permissions
  - **Priority & Layer**: MEDIUM — Application (ProjectWorker) / Security
  - **Files & Lines**: `ProjectWorker/Queries/GetAllWorkerDesc/GetAllWorkerDescQueryHandler.cs` L13-44 (checks are commented-out TODOs); `ProjectWorker/Command/CreateWorkerDesc/CreateWorkerDescCommandHandler.cs` L13-44 (`DesignerId == null ||`; album designers not handled); `ChangeProjectWorkerStepCommandHandler.cs` L52-121 (no `DataPermissions` ProjectType check, unlike `GetAllProjectsWithDetailForDesignerQueryHandler.cs` L83-97)
  - **Problem Analysis**: Any DesignTeam/EditTeam user can read any project's worker descriptions by id. They can also add descriptions and move steps on projects whose project type they may not view, or that are assigned to nobody. The list query hides those projects but the commands don't enforce the same rule (drift).
  - **Exact Refactoring Plan**:
    1. Create a shared `IProjectWorkerAccess.CanAccessAsync(projectId, category, ct)` with the same predicate as the list query.
    2. Use it in `GetAllWorkerDesc`, `CreateWorkerDesc`, `ChangeStep` and `WorkerCheckListDone` (SEC-F03) → `Result.Forbidden`.
    3. Remove the TODO stubs.
  - **Web Forms Frontend Impact**: None for legitimate users.

- [ ] **[SEC-I04]**: FTP uploader blocks on sync I/O, sends credentials and files in plaintext, and stores the password in plaintext
  - **Priority & Layer**: MEDIUM — Infrastructure (FileUpload)
  - **Files & Lines**: `Studio.Infrastructure/Services/FileUpload/FtpUploader.cs` L17-43
  - **Problem Analysis**: An `async` method calls the synchronous `FtpClient.Connect`/`UploadStream`, blocking a thread-pool thread for the whole upload, and ignores `ct` (CLAUDE.md: no blocking, propagate CancellationToken). `FtpClient` defaults to no encryption, so the FTP username and password and every customer photo cross the network in cleartext. `FTPPassword` is read in plaintext from the tenant `Setting` table. `CurrentTenant.TenantId` gives NRE outside a request.
  - **Exact Refactoring Plan**:
    1. Use `AsyncFtpClient` with `Config.EncryptionMode = FtpEncryptionMode.Explicit` (and certificate validation), `await Connect(ct)` / `UploadStream(..., token: ct)`.
    2. Encrypt secret settings at rest with ASP.NET Data Protection, behind an `ISecretSettingProtector` port.
    3. Return `Result` instead of `bool`, with a logged reason.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Related**: SEC-D05, SEC-DB03

- [ ] **[SEC-I05]**: Committed configuration and hygiene: production CORS includes localhost/http origins, MigrateOnStartup is on in the base file, dev secrets are committed, /health leaks details, legacy tokens are accepted
  - **Priority & Layer**: MEDIUM — Api config
  - **Files & Lines**: `Studio.Api/appsettings.json` (`Cors:AdditionalOrigins` includes `https://localhost:44381`, `http://localhost:57706`, `http://stage.studiomanagement.ir`, `https://localhost:44393`; `Database:MigrateOnStartup: true`); `appsettings.Development.json` (Seq `apiKey`, `sa`/`Password=1`; ARCH-03 accepted only the dev JWT secret); `Extentions/ApplicationBuilderExtensions.cs` L28-47 (anonymous `/health` returns the environment, the version and `e.Message`); `Middlewares/UserValidationMiddleware.cs` L31 (tokens without a `TenantId` claim are accepted on any tenant)
  - **Problem Analysis**: Base settings apply to production, so localhost pages become trusted CORS origins and production auto-migrates, which contradicts the tracker's "off by default" (OPS-NEW-02). The committed Seq key is reusable. Pre-MAJ-10 tokens, which had the old one-year lifetime, stay valid across tenants until the production JWT secret is rotated (tracker "still required").
  - **Exact Refactoring Plan**:
    1. Move the dev/stage origins to environment-specific files and set `MigrateOnStartup: false` in the base file.
    2. Move the Seq key and connection string to user-secrets.
    3. Return only `status` from `/health` outside Development.
    4. After the secret is rotated, reject tokens that lack `TenantId`.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [x] **[SEC-N05]**: The notification log returns OTP SMS texts to staff
  - **Status**: ✅ **Resolved 2026-12-14** (AUTH plan 0-1). `GetNotifications` excludes `OTPCode != null` rows before every filter, so neither the list, the search, nor the total count reveals them; `RetrySendNotification` skips them. The recovery temporary-password SMS was never stored as a row, and `Tenant/ExportData` has no notification sheet. Tests: `Security/OtpLogExposureTests`. Not done: hashing the stored code (step 2 of the plan below). No API contract change.
  - **Priority & Layer**: MEDIUM — Application (Notification)
  - **Files & Lines**: `Features/Notification/Queries/GetNotifications/GetNotificationsQueryHandler.cs:18-102` (projects `Text` for every row, including `OTPCode != null`)
  - **Problem Analysis**: OTP notifications (written by `SendCustomerOTP` and read by `VerifyOTPCommandHandler`) appear in `SentSms.aspx` with their full text. A Secretary can read a live code within its 120-second window and log in to the customer panel as that customer. This breaks CLAUDE.md "never log passwords/tokens/OTPs" in spirit, because the OTP is persisted in clear and displayed.
  - **Exact Refactoring Plan**:
    1. In `GetNotifications`, mask the text of OTP rows (`Text = x.OTPCode != null ? "کد یکبار مصرف ارسال شد" : x.Text`), or exclude those rows.
    2. Longer term, store an OTP hash in the OTP table instead of the plain `OTPCode` and text.
  - **Web Forms Frontend Impact**: None (Internal refactor). Only the displayed text changes on OTP rows.

- [ ] **[SEC-N06]**: `ShortUrl` is tenant-owned but is not a `BaseTenantEntity`, has no query filter and no unique index on `Token`, and its anonymous endpoint has no rate limit
  - **Priority & Layer**: MEDIUM — Domain / Persistence / Api
  - **Files & Lines**: `Studio.Domain/Entities/ShortUrl.cs:3` (`: CreateableEntity` with its own `TenantId`); `Studio.Infrastructure.Persistence/Configuration/ShortUrlConfig.cs` (no `HasIndex(Token)`); `QueryFilters.cs` (no `ShortUrl` filter); `Features/ShortUrl/Commands/UrlClickCommandHandler.cs:19-47`; `CreatePaymentNotificationHandler.cs:160-165` (`uow.ShortUrls` with no `TenantId` predicate); `Studio.Api/Controllers/ShortUrlController.cs` (no `[EnableRateLimiting]`)
  - **Problem Analysis**: CLAUDE.md says "Every tenant-owned entity derives from BaseTenantEntity". `ShortUrl` gets no read filter and no `TenantIntegrityInterceptor` coverage. The anonymous `Click` runs `SingleOrDefaultAsync(Token == …)` without an index (a table scan per anonymous request, which is a DoS surface) and without a uniqueness guarantee (`Single` throws on duplicates). It reports "inactive" or "expired" before it checks the tenant, so it leaks whether a token from another tenant exists. Tokens are GUIDs, so enumeration risk is low. The redirect origin comes from the stored `Url`, so there is no open redirect.
  - **Exact Refactoring Plan**:
    1. Derive `ShortUrl` from `BaseTenantEntity` and add `Entity<ShortUrl>().HasQueryFilter(x => x.TenantId == CurrentTenantId)`. Add a migration with a unique index on `Token` (and on `(TenantId, ShortUrlType, TypeEntityId, IsActive)` for the deposit guard).
    2. In `UrlClickCommandHandler`, query `Token == t` (the filter then supplies the tenant) and return a single generic "invalid link" result for not-found, other tenant, inactive and expired alike.
    3. Add a fixed-window rate-limit policy for `ShortUrl/Click` and put `[AllowAnonymous]` on it explicitly (see SEC-N01).
  - **Web Forms Frontend Impact**: None (Internal refactor). `r.aspx` and `ProjectRules.aspx` show the `message`, and only some message texts change.

- [ ] **[SEC-P05]**: Anonymous `ProjectRules/Create` accepts any short-URL type, is not rate limited, and records duplicate acceptances under concurrency
  - **Priority & Layer**: MEDIUM — API / Application (anonymous endpoint)
  - **Files & Lines**: `Studio.Api/Controllers/ProjectRulesController.cs` (no `[AllowAnonymous]`/`[Authorize]`, no `[EnableRateLimiting]`); `ProjectRulesAcceptance/Commands/ProjectRulesAcceptanceCreate/ProjectRulesAcceptanceCreateCommandHandler.cs` lines 15-133; `Studio.Infrastructure.Persistence/Configuration/Projects/ProjectAcceptedRuleConfig.cs` (no unique index)
  - **Problem Analysis**: The token is a GUID (`ShortUrlRepo.GenerateUrlAsync`), so guessing is not practical. However: (a) the handler never checks `shortUrl.Type == ShortUrlTypes.RulesAcceptance`; any payment, debt or OTP short link (it falls back to `ShortUrlPaymentInfo`) can record a legally meaningful "rules accepted" on the customer's behalf. Needs confirmation whether accepting from the payment page is intended; if so, make it explicit by type. (b) The endpoint is anonymous only implicitly. CLAUDE.md wants explicit `[AllowAnonymous]` and rate limiting on public endpoints. (c) Check-then-insert (`AnyAsync` then `Add`) with no unique index on (ProjectId, CustomerId) / (ScheduleId, CustomerId), so a double click creates two rows. (d) `JsonSerializer.Deserialize` returning null gives an NRE. (e) Only the *first* project type's rules are accepted for multi-type projects (`//TODO:row(5)`). (f) Messages such as "درخوست عیجیبیست!!!" and `Result.Failed` for not found or expired should be `Result.NotFound/Invalid`. (g) `DateTime.Now` expiry comparison (MAJ-08).
  - **Exact Refactoring Plan**:
    1. Add `[AllowAnonymous]` and `[EnableRateLimiting(<public policy>)]` to `ProjectRulesController`.
    2. Validate the token type (`RulesAcceptance`, or an explicit allow-list including payment) and the JSON (non-null, CustomerId > 0).
    3. Add filtered unique indexes on `ProjectAcceptedRule` (ProjectId, CustomerId) and (ScheduleId, CustomerId) with a migration, and map a unique violation to `Result.Conflict`.
    4. Record one acceptance per project type, with the rules text from each type.
    5. Use `ErrorType`-based results with neutral messages.
  - **Web Forms Frontend Impact**: None (`Panels/Customer/ProjectRules.aspx` posts a RulesAcceptance token). Status codes change only if `MapFailuresToHttpStatusCodes` is on.

- [x] **[SEC-S02]**: Public API rate limiter can be bypassed by rotating the `x-api-key` header
  - **Priority & Layer**: MEDIUM — Api
  - **Files & Lines**: `Studio.Api/Extentions/RateLimitingExtensions.cs` L20-35 (`PublicApiKeyPolicy`); used by `Controllers/Public/PublicBaseController.cs`
  - **Problem Analysis**: The limiter partitions by the raw, unvalidated `x-api-key` value and runs before tenant resolution. Each random key gets a fresh 60/min bucket, so an attacker can flood `GET/POST appointments` (DB lock contention via `sp_getapplock`, tenant-lookup queries) without limit. Rate limiting on public/booking endpoints is required by CLAUDE.md.
  - **Exact Refactoring Plan**: 1. Partition by client IP (`RemoteIpAddress`, behind `ForwardedHeaders`) with a global IP cap, and add a second per-tenant partition after the key is validated. 2. Tighter policy for `POST appointments` (e.g. 5/min per IP). 3. Return ProblemDetails on 429.
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Related**: SEC-A02
  - **Status**: ✅ **Resolved 2026-12-19** (branch `feature/booking-website`, phase 0 of `../BOOKING_WEBSITE_PLAN.md`). Two stages: (1) the middleware policy `PublicApi` counts per connection address (`ClientAddress`, IPv6 per /64), never the key text: 240/min; (2) `PublicTenantRateLimitAttribute` on `PublicBaseController` runs after tenant resolution and counts per studio: 60/min in total, 20/min for bookings. Calls identified only by `Origin` have their own studio budget, so they cannot use up the one of the website that holds the key. Configurable: `RateLimiting:PublicApi`. Both answer the same 429 ProblemDetails. **Deviation from the plan above:** bookings are limited per studio, not 5/min per address, because the caller is a website server that carries all its visitors. **Not done:** `ForwardedHeaders` (no proxy in front of the API today; behind one all clients would share a budget). Counters are per process. Tests: `Security/PublicRateLimitTests` (real HTTP, real tenant middleware).

### Domain & Shared

- [ ] **[DOM-02]**: `Setting` has no unique `(TenantId, Key)` index; check-then-insert writers and `Single*` readers
  - **Priority & Layer**: MEDIUM — Domain / Persistence
  - **Files & Lines**: `Studio.Domain/Entities/Setting.cs`; `Studio.Infrastructure.Persistence/Configuration/SettingConfig.cs` (key only, no index); writers `Studio.Application/Features/Settings/Commands/SetSetting/SetSettingCommand.cs`, `Studio.Infrastructure.Persistence/Repositories/SettingRepo.SaveUiConfigAsync`; readers `SettingRepo.GetSettingAsync/GetBaseUrlAsync/GetUiConfigAsync` (`SingleOrDefaultAsync`), `OnlinePaymentSetResultCommandHandler` (`SingleAsync` on `PaymentGatewayName`)
  - **Problem Analysis**: Settings are a key/value store per tenant, but uniqueness is enforced only by check-then-insert. Two concurrent `SetSetting` calls (for example a double-submitted `WorkingHours` PUT) can insert duplicate keys. After that, every `Single*` reader throws `InvalidOperationException` (500), and the payment callback breaks. CLAUDE.md: "Concurrency-sensitive invariants must be enforced by the database". `SaveUiConfigAsync` also ignores the `Result` of `SaveChangesAsync`, so failures are lost.
  - **Exact Refactoring Plan**:
    1. Add a migration with a de-duplicate script (keep the max Id per `(TenantId, Key)`) and then `HasIndex(x => new { x.TenantId, x.Key }).IsUnique()`.
    2. In `SetSettingCommandHandler`/`SaveUiConfigAsync`, treat a unique-violation `DbUpdateException` as "re-read and update" (or upsert with `MERGE` through Dapper), and return the `Result` from `SaveUiConfigAsync` (change the port to `Task<Result>`).
    3. Make the `ISettingRepo` methods take `tenantId` consistently (see DOM-06).
  - **Web Forms Frontend Impact**: None (Internal refactor).
  - **Related**: PERSIST-05

- [ ] **[DOM-03]**: Anemic domain model: invariants and state transitions live in handlers, not entities
  - **Priority & Layer**: MEDIUM — Domain
  - **Files & Lines**: all entities under `Studio.Domain/Entities/**` (public setters everywhere); the most important aggregates are `Schedule.cs` (`IsCanceled/CancelTime/CancelCauseId/CanceledById` set by handlers), `Invoices/Invoice.cs` (`SumPrice/TaxPrice/SumDiscount/DiscountPercent/DetailCount` set externally while `FinalPrice` is derived), `Projects/Project.cs` (step ids, `IsFailed/FailedReasonId/FailedDesc`), `OnlinePayment.cs` (verify fields), `Track.cs` (`IsCaseClosed/CloseSuccess/ClosedTime`), `AuthKey.cs`/`OTPRateLimit.cs` (expiry/block logic in `SendCustomerOTPCommandHandler` and `ValidateCaptchaCommandHandler`)
  - **Problem Analysis**: Entities are property bags, and the same rules are re-implemented in several handlers. Examples: the debt rule `Transactions.Sum(BedPrice - BesPrice)` is copied into about 8 handlers; captcha expiry/used checks are duplicated in `ValidateCaptcha` and `SendCustomerOTP`; invoice totals are computed in both Create and Update handlers. No invariant is protected: `Invoice.TaxPercent` can exceed 100, a `Schedule` can be cancelled twice, and an `OnlinePayment` can be marked verified before the gateway answers (SEC-D03).
  - **Exact Refactoring Plan** (incremental, alongside MAJ-01 per aggregate):
    1. `Schedule.Cancel(long byUserId, long? causeId, string desc, DateTime now)`: refuses a double cancel. Use it in `CancelScheduleCommandHandler`.
    2. `Invoice.Recalculate(details, taxPercent, discount)`: guards `0 ≤ taxPercent ≤ 100` and `discount ≤ sum`; the total setters become `private set`.
    3. `AuthKey.TryConsume(code, now, out error)` and `OTPRateLimit.RegisterAttempt(now, waitSeconds, maxAttempts)`, used by both OTP handlers.
    4. `OnlinePayment.MarkVerifying` / `ApplyVerifyResult`; `Track.Close(success, reasonId, byUserId, now)`.
    5. Add a `FamilySpecifications.Debt` expression and replace the copies in `CreateInvoice`, `UpdateInvoice`, `GetInvoices`, `ProjectSendMessage`, `GetAllProjectsWithDetail` and `GetCustomerProjects`.
    6. Once the handlers use the methods, switch the setters to `private set` (EF binds through backing fields).
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[DOM-04]**: `ProjectAlbum.Create` drops `Id`/`TenantId`/`ProjectTimeId`, so every changed project time soft-deletes and re-inserts all albums
  - **Priority & Layer**: MEDIUM — Domain + Application
  - **Files & Lines**: `Studio.Domain/Entities/Projects/ProjectAlbum.cs` `Create` L28-40; `Studio.Domain/Dtos/Project/CreateProjectAlbumDto.cs` (no `Id`/`TenantId`/`ProjectTimeId`, unlike the Photo/Video/Staff/Equipment DTOs); `Studio.Application/Features/Projects/Commands/Shared/ProjectTimeBuilder.cs` L134-149; `ProjectAlbumItemModel.cs` (no `Id`); `UpdateProjectCommandHandler.SyncCollection` L221-246
  - **Problem Analysis**: Albums are always built with `Id = 0`. When a time differs, `SyncCollection` computes `newIds = {0}` and removes every existing album, which `SoftDeleteInterceptor` turns into a soft delete, then inserts new rows. Each edit leaves soft-deleted album rows behind and changes the album ids. Album `TenantId` is never set, which breaks the builder's own contract ("tenantId required; interceptor only a safety net"), and the interceptor throws when no tenant scope exists. `ProjectTime.Equals` also orders albums by `Id`, so old albums (real ids) are compared with new ones (all 0).
  - **Exact Refactoring Plan**:
    1. Add `long Id, int TenantId, long ProjectTimeId` to `CreateProjectAlbumDto` (after moving it to Application, DOM-06) and set them in `ProjectAlbum.Create`.
    2. Add `long? Id` to `ProjectAlbumItemModel`, return the album id in the project read DTO, and pass `album.Id ?? 0` in `ProjectTimeBuilder`.
    3. Until the frontend posts album ids, keep the current replace behaviour but pass `TenantId` explicitly.
  - **Web Forms Frontend Impact**: None (Internal refactor) for steps 1 and 3. Step 2 is additive (optional `id` in the album JSON), and the frontend can adopt it later.

- [ ] **[DOM-05]**: Entities override `Equals`/`GetHashCode` with mutable value equality
  - **Priority & Layer**: MEDIUM — Domain
  - **Files & Lines**: `Studio.Domain/Entities/Projects/ProjectTime.cs` L49-70, `ProjectPhoto.cs` L44-58, `ProjectVideo.cs` L42-54, `ProjectStaff.cs` L25-32, `ProjectEquipment.cs` L29-37, `ProjectAlbum.cs` L45-56; consumer `UpdateProjectCommandHandler` L162
  - **Problem Analysis**: Entities have identity. Value equality over mutable properties breaks this DDD rule and is a known EF Core pitfall: hash codes change while an object is in a set, and LINQ `Contains`, `Distinct` and `Except` silently compare by value. The overrides are also inconsistent: `ProjectAlbum` ignores `Id` while the others include it, and `ProjectTime` ignores `ScheduleId`/`ProjectId`. Their only use is detecting a changed time in `UpdateProject`.
  - **Exact Refactoring Plan**:
    1. Move the logic into `Studio.Application/Features/Projects/Commands/Shared/ProjectTimeChangeComparer` (an `IEqualityComparer<ProjectTime>` plus child comparers).
    2. Replace `newTime.Equals(oldTime)` with `ProjectTimeChangeComparer.Instance.Equals(newTime, oldTime)`.
    3. Delete the six overrides from the entities and add unit tests for the comparer.
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[DOM-06]**: DTOs, ports, UI config and text renderers are misplaced in Domain (`Dtos/`, `Models/`, `Repositories/`, `NotifyHelper/`)
  - **Priority & Layer**: MEDIUM — Domain
  - **Files & Lines**: `Studio.Domain/Dtos/Project/*.cs` (5 records, consumed only by `Application/.../ProjectTimeBuilder.cs`); `Studio.Domain/Models/TenantUiConfig.cs`; `Studio.Domain/Repositories/ISettingRepo.cs`, `IShortUrlRepo.cs` (implemented in Persistence, consumed by Application/Api/Infrastructure); `Studio.Domain/NotifyHelper/*.cs` (template keys + `GenerateText` string-replace renderers; `NotifyHelper.Notification` class collides by name with the `Entities.Notification` entity and is called as `Domain.NotifyHelper.Notification.CloneTemplate`)
  - **Problem Analysis**: CLAUDE.md says: "Do not add DTOs to Studio.Domain/Dtos — new DTOs go in Application". It also says ports live in `Application/Common/Interfaces`. `ISettingRepo` is a port for infrastructure concerns (FTP base URL, SMS config check, UI tab config) and mixes implicit-tenant methods (`GetSettingAsync(key)` relies on the query filter) with explicit-tenant methods (`GetSettingsAsync(tenantId, …)` uses `IgnoreQueryFilters`), which invites mistakes. The application also has its own `Notifications/Rendering` + `Placeholders`, so `NotifyHelper` is a second rendering path.
  - **Exact Refactoring Plan**:
    1. Move `Domain/Dtos/Project/*` to `Studio.Application/Features/Projects/Commands/Shared/` and change the entity factories to take primitives (or keep the factories in Application builders).
    2. Move `ISettingRepo`/`IShortUrlRepo` to `Studio.Application/Common/Interfaces`. Make every method take `int tenantId` explicitly, or none (pick one and document it). Move `TenantUiConfig` to `Studio.Application/Dtos`.
    3. Keep the template **key constants** in Domain (`NotificationTemplateKeys`). Move the `GenerateText` renderers into the existing `Application/Notifications/Rendering`. Rename `NotifyHelper.Notification` to `NotificationTemplateCloner` (or make it a `NotificationTemplate.CloneAsCustom()` method).
    4. Pure namespace moves; build must stay at 0 errors.
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[DOM-07]**: `PersianDate` / `ToMiladi` use exceptions for control flow and crash on valid-looking input
  - **Priority & Layer**: MEDIUM — Domain + Shared
  - **Files & Lines**: `Studio.Domain/ValueObjects/PersianDate.cs` (`IsValidDate` try/catch L24-39, `MiladiDateOnly` L17-23, ctor L41-48); `Studio.Shared/Extentions/DateTimeExtentions.cs` `ToMiladi` L38-45; consumers `Application/Common/BaseAbstractValidator.cs`, `CreateCostCommandValidator`, `UpdateCostCommandValidator`, `ProjectTimeBuilder`, schedule/track handlers
  - **Problem Analysis**: `ToMiladi` parses with fixed `Substring(0,4)/(5,2)/(8,2)`. `"1405/4/5"` throws `ArgumentOutOfRangeException`, and `"1405-04-05"` and other formats either parse wrongly or throw. `PersianDate` accepts any string, and `MiladiDateOnly` throws `NullReferenceException` when there is no date (`Date` is null). `IsValidDate` relies on catching exceptions (CLAUDE.md: "Do not throw for control flow"). A value object that can hold an invalid value enforces no invariant.
  - **Exact Refactoring Plan**:
    1. Add `static bool PersianDate.TryParse(string input, out PersianDate date)` using a regex `^\d{4}/\d{1,2}/\d{1,2}$` plus `PersianCalendar` range checks, and normalize to `yyyy/MM/dd`.
    2. Make the constructor private (or have it throw `ArgumentException` on an invalid date only). Validators call `TryParse`.
    3. Change `MiladiDateOnly` to `DateOnly?`. Add `string.TryToMiladi(out DateTime)` in Shared and have `ToMiladi` delegate to it.
    4. Add unit tests: single-digit month/day, Persian digits, empty, garbage, 1403/12/30 (leap).
  - **Web Forms Frontend Impact**: None (Internal refactor). Invalid dates that currently cause a 500 become 400 validation errors.

- [ ] **[DOM-08]**: Domain-event plumbing is duplicated, raised by handlers instead of aggregates, and event types live in Application
  - **Priority & Layer**: MEDIUM — Domain
  - **Files & Lines**: identical `_domainEvents`/`AddDomainEvent`/`RemoveDomainEvent`/`ClearDomainEvents` blocks in `Studio.Domain/Entities/Family.cs`, `Invoices/Invoice.cs`, `Projects/Project.cs`, `Schedule.cs`, `Transaction.cs`; `Studio.Domain/Events/IDomainEventDispatcher.cs`; events in `Studio.Application/Features/*/Events/*Event.cs` (implement `IDomainEvent, INotification`, `OccurredOn = DateTime.Now`); 13 handlers call `entity.AddDomainEvent(...)` + `dispatcher.DispatchEventsAsync(entity.DomainEvents)` + `ClearDomainEvents()` by hand
  - **Problem Analysis**: There is no shared base type (`IHasDomainEvents`), so a dispatcher cannot collect events generically from the change tracker, and each handler must remember to dispatch after commit. That repeated manual step is the root of MAJ-02. Events are raised by handlers rather than by the state change, so they are not domain events in the DDD sense, and they depend on MediatR (`INotification`) in Application. `OccurredOn` uses local time.
  - **Exact Refactoring Plan**:
    1. Add `Studio.Domain/Common/IHasDomainEvents` + `AggregateRoot : BaseEntity, IHasDomainEvents`, and make the 5 entities derive from it (delete the duplicates).
    2. In the UoW `ExecuteInTransactionAsync`, after commit, collect `ChangeTracker.Entries<IHasDomainEvents>()` events, clear them, and dispatch (the basis for the MAJ-02 outbox).
    3. Raise events inside the domain methods from DOM-03 (e.g. `Schedule.Cancel` adds `ScheduleCanceled`). Keep MediatR wrapping in Application via an adapter, so Domain events stay MediatR-free.
    4. Move `IDomainEventDispatcher` to `Application/Common/Interfaces`.
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[SHR-01]**: Pagination has no bounds: `PageSize` is unvalidated and `TotalPages` divides by zero
  - **Priority & Layer**: MEDIUM — Shared + Application
  - **Files & Lines**: `Studio.Shared/Requests/PaginatedRequestBase.cs`; `Studio.Shared/Dtos/PaginatedResultDto.cs` L9-11; 13 request types deriving `PaginatedRequestBase` (e.g. `GetItemsQueryHandler` L20, `GetCostsQueryHandler` L55, `GetFamiliesQueryHandler` L43, `GetInvoicesQueryHandler` L40); no `PageIndex`/`PageSize` rule exists in any validator
  - **Problem Analysis**: A client can send `PageSize=1000000` (unbounded query, a DoS vector), or a negative `PageSize`/`PageIndex` (EF emits a negative `OFFSET/FETCH`, causing a SQL error and a 500). `PageSize=0` makes `TotalPages = (int)Math.Ceiling(x/0.0)`: Infinity/NaN cast to int, which is `int.MinValue` on .NET 8. CLAUDE.md requires FluentValidation for every request.
  - **Exact Refactoring Plan**:
    1. Add `PaginatedRequestValidator<T> : AbstractValidator<T> where T : PaginatedRequestBase` with `PageIndex >= 0` and `PageSize` in `1..1000` (the frontend uses up to `pageSize=1000`). Include it from each concrete validator, or register it generically.
    2. Guard `TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(...)`.
  - **Web Forms Frontend Impact**: None (Internal refactor). The largest frontend value (1000) stays allowed; out-of-range values become 400.

### Application — Core, Auth, Users, Roles, Tenants

- [ ] **[APP-005]**: `CreateUser`/`UpdateUser`: exception text leaked, wrong failure types, duplicate checks not enforced by the DB, required column not validated
  - **Priority & Layer**: MEDIUM — Application (Users)
  - **Files & Lines**: `Features/Users/Commands/CreateUser/CreateUserCommandHandler.cs` lines 11-95 (manual `BeginTransactionAsync`, `catch (Exception ex) => Result.Failed(ex.Message)`, commented-out block 58-79); `Features/Users/Commands/UpdateUser/UpdateUserCommandHandler.cs` line 34 (`SingleAsync` throws for an unknown id) and line 48 (`Update(user)` on a tracked entity); `Studio.Infrastructure.Persistence/Configuration/UserConfig.cs` (`UserName` `IsRequired`, no unique index).
  - **Problem Analysis**: `ex.Message` (EF/SQL text) is returned to the client, which CLAUDE.md forbids. The catch also swallows `OperationCanceledException` and calls `RollbackAsync(ct)` with a cancelled token. The validators do not require `UserName` while the column does, so a missing username becomes a DB error that is then leaked. The duplicate mobile/username checks are check-then-insert with no unique index, so concurrent creates can store the same `UserName`, and `LoginQuery` then picks one at random with `FirstOrDefault`. Duplicates return `Failed` instead of `Conflict`. An unknown id in `UpdateUser` becomes a 500. A transaction around a single save adds nothing.
  - **Exact Refactoring Plan**:
    1. Remove the manual transaction and the `catch`. Let the global `IExceptionHandler` handle real exceptions.
    2. Add a filtered unique index `(TenantId, UserName) WHERE Deleted = 0` with a migration. Map unique violations to `Result.Conflict` in `StudioUnitOfWork.SaveChangesAsync`.
    3. Validators: `UserName` `NotEmpty().MaximumLength(59)`, password rules (SEC-A08), max lengths for `Phone`/`Address`/`Desc`, `MaxDiscount >= 0`.
    4. `UpdateUser`: `SingleOrDefaultAsync` → `Result.NotFound`. Drop `uow.Users.Update(user)`.
    5. Use `Result.Conflict` for duplicates. Remove the commented-out code.
  - **Web Forms Frontend Impact**: None (Internal refactor) — status codes change only when `MapFailuresToHttpStatusCodes=true`.

- [ ] **[APP-006]**: `AssignRole` input handling: the validator does nothing, `Enum.Parse`/`SingleAsync` throw (500), undefined role ids reach the DB
  - **Priority & Layer**: MEDIUM — Application (Roles)
  - **Files & Lines**: `Features/Roles/Commands/AssignRole/AssignRoleCommandValidator.cs` lines 16-24 (`AllRolesAreValid` returns `true`, logic commented out); `AssignRoleCommandHandler.cs` lines 10-13, 17, 25, 30.
  - **Problem Analysis**: Unknown names throw `ArgumentException` (500). Numeric strings such as `"200"` parse to undefined enum values and cause an FK violation. `"Unknown"` (0) is accepted. An unknown or other-tenant `UserId` throws from `SingleAsync`. The strings are parsed again in every loop iteration (O(n²)). This breaks CLAUDE.md: expected failures → `Result`, do not throw for control flow.
  - **Exact Refactoring Plan**:
    1. Validator: `RuleForEach(x => x.RoleIds).Must(r => Enum.TryParse<Roles>(r, true, out var v) && Enum.IsDefined(v) && v != Roles.Unknown)`. Also `UserId > 0`.
    2. Handler: parse once into a `HashSet<byte>`. Use `SingleOrDefaultAsync` → `Result.NotFound`. Change `Active` only on roles that change, with no `Update(...)` calls.
    3. Apply the hierarchy rule from SEC-A03.
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[APP-007]**: Requests with missing or incomplete validators (paging, settings, permission queries, OTP and captcha)
  - **Priority & Layer**: MEDIUM — Application (Validation)
  - **Files & Lines**: no validator for `GetUsersQuery` and `GetTenantsQuery` (`PageSize` unbounded; a negative `PageIndex` makes `Skip` throw), `UserDataPermissionsQuery`, `GetPermissionsQuery`, `GetAllRolesQuery`, `SetSettingCommand` (any `Key`; `HH:mm` and interval values from `SettingController.WorkingHours` not checked), `DeleteUserCommand`, `VerifyOTPCommand`, `ValidateCaptchaCommand`, `LoginQuery`. Too weak: `CreatePermissionCommandValidator` (null `PageIds` causes an NRE in the handler), `UploadFileCommandValidator` (checks only the server-built `Path`; `FileName` and `Content` size not checked), `GetUserQueryValidator` (English message).
  - **Problem Analysis**: CLAUDE.md requires FluentValidation validators run by `ValidationBehaviour<,>`, with failures returned as 400. Without them, bad input becomes 500s (negative `Skip`, null arrays), unbounded result sets (`PageSize=100000`), or bad settings that break slot generation (`WorkStartTime="abc"`). `SettingController.WorkingHours` sends three separate `SetSettingCommand`s (three saves), so one failure leaves a partial update.
  - **Exact Refactoring Plan**:
    1. Add a reusable `PaginatedRequestValidator<T>`: `PageIndex >= 0`, `PageSize` between 1 and 100, `SearchText` max 100.
    2. Replace the three sends with one `SetWorkingHoursCommand` (one save) whose validator checks `^\d{2}:\d{2}$`, start < end, and interval in 5..240. Restrict `SetSettingCommand.Key` to a whitelist from `SettingKeys`.
    3. Add validators for the other requests listed (ids > 0, `Code` in range, the shared mobile rule, `Username`/`Password` NotEmpty, `PageIds` NotNull).
    4. Use `localizer[...]` consistently: several validators inject `IStringLocalizer` but hardcode strings.
  - **Web Forms Frontend Impact**: None (Internal refactor) — invalid input returns 400 instead of 500. `Dashboard.aspx` keeps `PUT /Setting/WorkingHours`.

- [ ] **[APP-008]**: In-scope handlers throw for expected failures or report them with the wrong `ErrorType`
  - **Priority & Layer**: MEDIUM — Application (Result pattern)
  - **Files & Lines**: `Features/Tenants/Queries/GetTenantInfoForReport/GetTenantInfoForReportQueryHandler.cs` line 33 (`.Single()` throws when the `IsToman` setting is missing) and line 31 (`SingleAsync`); `GetUserQueryHandler.cs` line 32 and `DeleteUserCommandHandler.cs` line 11 (`Failed` instead of `NotFound`); `DeleteUser` lines 16 and 26 (instead of `Conflict`); `CreateTenantCommandHandler.cs` line 13 (`Failed("Duplicate DomainName")`); `SendCustomerOTP`/`ValidateCaptcha`/`VerifyOTP` (all `Failed` where `Invalid`/`Unauthorized` apply); `UploadFileCommandHandler.cs` line 10; `SendCustomerOTPCommandHandler.cs` lines 143 and 185 (save results ignored).
  - **Problem Analysis**: The MAJ-09 mapping from `ErrorType` to HTTP status only works if handlers classify their failures. `.Single()`/`SingleAsync` turn a missing row into a 500. This breaks CLAUDE.md: use `Result.NotFound/Conflict/Forbidden/Unauthorized/Invalid`.
  - **Exact Refactoring Plan**:
    1. Replace each listed `Failed` with the specific factory.
    2. In `GetTenantInfoForReport`, use `FirstOrDefault(...)?.Value == "1"` and `SingleOrDefaultAsync` → `Result.NotFound`.
    3. Check and propagate the ignored save results.
  - **Web Forms Frontend Impact**: None (Internal refactor) while `MapFailuresToHttpStatusCodes=false`. With `true`, the affected endpoints return 404/409/401 (frontend reported ready).

- [ ] **[APP-009]**: MAJ-01 instances in scope: EF Core types leak through the Application ports
  - **Priority & Layer**: MEDIUM — Application (Ports) — tracker MAJ-01 (open)
  - **Files & Lines**: `Common/IStudioUnitOfWork.cs` (`using Microsoft.EntityFrameworkCore.Storage`; `BeginTransactionAsync` returns `IDbContextTransaction`; 50 `DbSet<T>`; `ChangeValues<T>`); `GlobalUsing.cs` (`global using Microsoft.EntityFrameworkCore`); `Specifications/ProjectSpecifications.cs` (extensions take `IStudioUnitOfWork`); `CreateUserCommandHandler` and `TenantCreatedSeedData` call `BeginTransactionAsync` by hand instead of `ExecuteInTransactionAsync`.
  - **Problem Analysis**: This is the accepted current state, but exposing `BeginTransactionAsync` invites buggy manual commit/rollback code (APP-004 double rollback, APP-005). Specifications that depend on the whole UoW cannot be reused by a repository.
  - **Exact Refactoring Plan**:
    1. Mark `BeginTransactionAsync` `[Obsolete]` and migrate the two in-scope callers to `ExecuteInTransactionAsync`.
    2. Introduce focused ports when these areas are next touched: `IUserRepository`, `ITenantProvisioning`, `IOtpChallengeStore`.
    3. Rewrite `ProjectSpecifications` as expressions over navigations (`p.AcceptedRules.Any()`), with no UoW parameter.
  - **Web Forms Frontend Impact**: None (Internal refactor).

### Application — Projects & Project Statuses

- [ ] **[APP-107]**: `SendRulesMessage`: mutating a shared `Result` hides failures; only the first project is used; there is no validator
  - **Priority & Layer**: MEDIUM — Application
  - **Files & Lines**: `SendRulesMessage/SendRulesMessageCommandHandler.cs` lines 30-35, 109-166
  - **Problem Analysis**: (a) `res` is one object reused across recipients. If the father's SMS fails (`res = new Result{Success=false}` is added), a later success for the mother runs `res.Success = true` on the *same* instance, so the father's failure is reported as success. (b) `ProjectIds` is an array, but only `FirstOrDefault()` is processed; the others are silently ignored. (c) There is no validator: with neither `SendToFather` nor `SendToMother`, nothing is sent and `Ok([])` is returned. (d) The second `SaveChangesAsync` result is ignored. A failed notification insert drops the recipient with no result. `GenerateUrlAsync` does its own save and *throws* on failure. (e) It returns `Ok(failures)` while the sibling `ProjectSendMessage` returns `Failed`, so callers cannot tell the two apart (drift).
  - **Exact Refactoring Plan**:
    1. Create a new `Result` per recipient, and loop over all `ProjectIds`, or change the contract to a single `ProjectId` (note it in the tracker).
    2. Add `SendRulesMessageCommandValidator`: `ProjectIds` NotEmpty, `SendToFather || SendToMother`, `Message` NotEmpty/MaxLength.
    3. Check every save result, and return a consistent `Result` shape with `ProjectSendMessageCommandHandler`.
  - **Web Forms Frontend Impact**: None (unless the contract is narrowed to one id, which would be a `Breaking Change` for the ManageProject SMS dialog).

- [ ] **[APP-108]**: `GetProject` runs synchronous per-staff DB queries (N+1) inside in-memory mapping and maps the wrong Role title
  - **Priority & Layer**: MEDIUM — Application (perf / sync I/O)
  - **Files & Lines**: `GetProjectQueryHandler.Handle` lines 74-89 (`uow.UserRoles.FirstOrDefault(y => y.Id == bn.StaffUserRoleId)` twice per staff), 21-35, 294-296
  - **Problem Analysis**: `p` is already materialized, so each `uow.UserRoles.FirstOrDefault(...)` is a **synchronous** round-trip, two per staff member per time. `bn.StaffUserRole` is already `Include`d, so the queries are redundant. `Role.Title` is set to the person's name instead of the role name. The handler also loads a 10-include entity graph instead of a projection (CLAUDE.md "Reads: AsNoTracking + explicit Select projection"). `SumAsync` for `CustomerDebitBalance` has no `CancellationToken`.
  - **Exact Refactoring Plan**:
    1. Use `bn.StaffUserRole.UserId`, `bn.StaffUserRole.RoleId` and `bn.StaffUserRole.Role.Title` (add the Include, or better a projection).
    2. Rewrite the main load as a single `Select` into `GetProjectVM` (use `AsSplitQuery` if needed).
    3. Pass `ct` to `SumAsync`.
  - **Web Forms Frontend Impact**: None (`team[].role.title` changes from person name to role name; verify that AddEditProject does not rely on it).

- [ ] **[APP-109]**: `GetLastProjectCode` orders codes as strings, so the suggested "next code" is wrong after 999 → 1000
  - **Priority & Layer**: MEDIUM — Application
  - **Files & Lines**: `Queries/GetLastProjectCode/GetLastProjectCodeQueryHandler.cs` lines 10-27
  - **Problem Analysis**: `OrderByDescending(x => x.Code)` on an `nvarchar` puts "999" before "1000". It suggests 1000 again, which then fails the unique index `IX_Project_Code_TenantId`. `int.TryParse` returns "unknown" for codes larger than int.MaxValue, although the validator allows up to `long`. The suggestion is not a reservation, but the DB index protects uniqueness, so this is a correctness and UX bug, not a race.
  - **Exact Refactoring Plan**:
    1. Query `Where(Code != null && Code.Length <= 18).OrderByDescending(x => x.Code.Length).ThenByDescending(x => x.Code)`, or `Max` over `CAST` via a Dapper query with `TenantId = @TenantId`.
    2. Parse with `long`; remove the commented code.
  - **Web Forms Frontend Impact**: None.

- [ ] **[APP-110]**: Validators are missing or too weak, so null or invalid input becomes 500s instead of 400s
  - **Priority & Layer**: MEDIUM — Application (validation)
  - **Files & Lines**: `Commands/Shared/ProjectUpsertValidator.cs`; `Commands/Shared/ProjectTimeBuilder.cs` line 83 (`userRoles.Single(...)`), 43-44, 66, 125; `CreateProjectCommandHandler` line 36 and `UpdateProjectCommandHandler` line 53 (`request.ProjectTimes.GroupBy`), lines 78/85/121; `SendMessage/ProjectSendMessageCommandValidator.cs`; `CheckListDone/CheckListDoneCommandHandler.cs` line 22; `SaveCustomerReactionsCommandValidator.cs`; `ProjectStatuses/.../CreateProjectStatusCommandValidator.cs`, `UpdateProjectStatusCommandValidator.cs`; no validators for ChangeProjectStatus, FailedProject, CheckListDone, CreateProjectLog, DeleteProject, CreateProjectsForDaySchedules.
  - **Problem Analysis**: Null `ProjectTimes` or `ProjectTypeIds` reaches `GroupBy`/`Contains` and throws. Empty `ProjectTypeIds` creates a project with no type. Nested items are not validated (`Team[].Beneficiary/Role`, `Equipments[].Equipment`, `Videos[].Editor`): they throw an NRE in the builder, and an unknown user/role pair makes `Single` throw. `ProjectSendMessage` does not require `ProjectIds` or `Message`, and duplicate ids trip the count check. `CheckListDone` uses `request.Items.Single` (throws when an item is missing) and has no null check. `SaveCustomerReactions` allows duplicates and overlap between Approved and Rejected. `ProjectStatus.Step` is not `IsInEnum`, and `Create` then `throw new Exception("Invalid request.Step value")` → 500. `CreateProjectLog.Text` has no length or empty check. CLAUDE.md: "validation failures surface as 400 ValidationProblemDetails"; "Do not throw for control flow".
  - **Exact Refactoring Plan**:
    1. `ProjectUpsertValidator`: `ProjectTimes` NotNull, `ProjectTypeIds` NotEmpty plus each > 0; child rules for Team, Equipments, Videos and Albums (ids > 0, dates valid).
    2. In `ProjectTimeBuilder`, return a `Result` (or pre-validate in the handler) when a user/role pair is not found, instead of `Single`.
    3. Add validators for the commands listed above, including `Step` `Must(BeDefinedStep)` and Color format.
    4. Replace `throw new Exception` in `CreateProjectStatusCommandHandler` with `Result.Invalid`.
  - **Web Forms Frontend Impact**: None (bad requests return 400 ValidationProblemDetails instead of 500; the pages already handle validation failures).

- [ ] **[APP-111]**: Project domain-event handlers save once per row, merge reminders wrongly, and throw after the command already committed
  - **Priority & Layer**: MEDIUM — Application (events; related to MAJ-02)
  - **Files & Lines**: `Events/CreateOrUpdateProjectEventHandler.cs` lines 15-65; `Events/FailedProjectEventHandler.cs` lines 26-36; `Studio.Application/DomainEventDispatcher.cs`
  - **Problem Analysis**: (a) `SaveChangesAsync` runs inside the reminder loop, once per reminder. (b) On update, each reminder looks up `FirstOrDefault` by EntityName, EntityId and TemplateId. With several start dates they all overwrite the *same* row, so only the last date gets a reminder. Reminders for removed or moved dates are never canceled. On create, one reminder is added per date, which is inconsistent with the update path. (c) `FailedProjectEventHandler` uses `SingleAsync` and dereferences `NotificationTemplate` without a null check. An Item without a template, or an unknown reason id, throws. (d) `DomainEventDispatcher` lets those exceptions propagate *after* the command committed. The client gets a 500 for a saved change and may retry (duplicates). Known MAJ-02 (no outbox); this is a concrete instance.
  - **Exact Refactoring Plan**:
    1. Build every reminder change, then call `SaveChangesAsync` once.
    2. On update, cancel the unsent reminders for the project and template, then add one per current future date.
    3. Use `SingleOrDefaultAsync` with null guards in `FailedProjectEventHandler`.
    4. Until the outbox exists (MAJ-02), catch and log handler failures in the dispatcher, or per handler, with `ILogger` and named placeholders, so a committed command is not reported as failed.
  - **Web Forms Frontend Impact**: None.

- [ ] **[APP-112]**: `DeleteProject` soft-deletes the project but leaves schedules and deposits pointing at it
  - **Priority & Layer**: MEDIUM — Application (data consistency)
  - **Files & Lines**: `DeleteProject/DeleteProjectCommandHandler.cs` lines 13-62; `Persistence/Interceptors/SoftDeleteInterceptor.cs`
  - **Problem Analysis**: `Remove(project)` turns into a soft delete of the root only. `Schedule.ProjectId` still references the deleted project. `CreateProjectsForDaySchedules` filters `ProjectId == null`, so those schedules can never get a new project, and `CreateProject` silently overwrites them (APP-104). The transaction check blocks deposits, but schedules are not checked. ProjectTimes, staff and children stay non-deleted, and they still count in `ProjectTimeConfig`'s unique index, which is filtered on the child's `Deleted` flag. Not found returns `Result.Failed`, and forbidden returns `Result<long>.Failed` from a `Result` handler.
  - **Exact Refactoring Plan**:
    1. In one transaction, clear `ProjectId` on the project's schedules, soft-delete the ProjectTimes and their children (load them with Include), then save once.
    2. Return `Result.NotFound` and `Result.Forbidden`.
  - **Web Forms Frontend Impact**: None.

- [ ] **[APP-113]**: ProjectStatus invariants (one status per StepKey, unique Priority) differ between Create and Update and are not enforced by the database
  - **Priority & Layer**: MEDIUM — Application / Persistence
  - **Files & Lines**: `ProjectStatuses/Commands/CreateProjectStatus/CreateProjectStatusCommandHandler.cs` lines 9-64; `UpdateProjectStatus/UpdateProjectStatusCommandHandler.cs` lines 7-111; `DeleteProjectStatus/DeleteProjectStatusCommandHandler.cs`; `Persistence/Configuration/Projects/ProjectStatusConfig.cs` (no indexes)
  - **Problem Analysis**: Create checks uniqueness for all four step keys. Update checks SuccessFinished, FailedFinished and ReadyForWorking but **not ReadyForAlbum**, so a second ReadyForAlbum status can be saved. An unknown `Step` is silently stored as Undefined on Update but throws on Create (drift). Update can also re-key or deactivate the only FailedFinished status, and Delete can remove it. `FailedProject` then hits `SingleAsync` and returns a 500. Uniqueness is check-then-insert only (CLAUDE.md: invariants must be enforced by the database). Update contains two identical "has projects with this status" checks (lines 76-83 and 92-102). Delete returns `Result<long>.Failed` from a `Result` handler.
  - **Exact Refactoring Plan**:
    1. Extract one `ProjectStatusRules` (domain service or entity method) used by both Create and Update for step uniqueness and priority ordering.
    2. Add filtered unique indexes: (TenantId, StepKey) WHERE StepKey <> Undefined AND Deleted = 0, and (TenantId, Priority) WHERE Deleted = 0 (migration). Map violations to `Result.Conflict`.
    3. Block deleting or re-keying the FailedFinished/SuccessFinished statuses while projects use them, or block it entirely.
    4. Remove the duplicated check and the redundant `Update` call.
  - **Web Forms Frontend Impact**: None.

- [ ] **[APP-114]**: `CheckListDone` stamps DoneBy and DoneTime on every item, including ones the user did not touch
  - **Priority & Layer**: MEDIUM — Application (business bug)
  - **Files & Lines**: `CheckListDone/CheckListDoneCommandHandler.cs` lines 19-28
  - **Problem Analysis**: Every checklist item gets `DoneById = currentUser` and `DoneTime = now`, even when `IsDone` did not change or is false. The "done by / at" audit shown by `GetCheckList` is overwritten by the last saver. `Single` throws (500) if the request omits an item. It uses `DateTime.Now` (MAJ-08). There is no access check (SEC-P04).
  - **Exact Refactoring Plan**:
    1. Match items with a dictionary. Update only items whose `IsDone` changed; set DoneBy and DoneTime when one becomes done, and clear them when it is un-done.
    2. Ignore or reject unknown ids with `Result.Invalid`.
    3. Remove `Update(project)`.
  - **Web Forms Frontend Impact**: None.

- [ ] **[APP-115]**: Read handlers load entities or graphs instead of projections, or load data they never use
  - **Priority & Layer**: MEDIUM — Application (data access guardrail)
  - **Files & Lines**: `GetProjectQueryHandler` (10-Include graph, see APP-108); `GetCustomerProjectsQueryHandler` lines 16-20 (`Include(Transactions)` summed in memory), 68-71 (tracked `CustomerFileReactions` list loaded and never used), `Pictures` always null; `GetProjectStatusQueryHandler` (tracked entity, then mapped); `GetAllProjectsQueryHandler` (`Include`s ignored by the `Select`); `ProjectRulesAcceptanceCreateCommandHandler` (tracked `ShortUrl` only read); `GetFilesQueryHandler` (`baseUrl` fetched and unused; Video branch is `if` instead of `else if`; empty list returned as `Failed`); `GetAllProjectsWithDetailQueryHandler` (no limit when `Take` is missing); `GetProjectLogs`/`GetProjectStatuses` (`PageSize` has no upper bound); `GetProjectStatusesQueryHandler` (does not fill `Failed`/`IsSuccess`, unlike `GetAllProjectStatuses`).
  - **Problem Analysis**: These handlers break "Reads: AsNoTracking() + explicit Select projection". `GetCustomerProjects` pulls every family transaction row into memory to compute a sum, and runs an extra query whose result is thrown away. List endpoints can return unbounded result sets. It also matches a family with `FirstOrDefault`, so a parent in two families sees only one.
  - **Exact Refactoring Plan**:
    1. Use `SumAsync` in SQL for the debit. Delete the unused feedback query, or wire it into `Pictures`.
    2. Project `GetProjectStatus` directly to the DTO with `AsNoTracking`.
    3. Drop the redundant `Include`s.
    4. Clamp `Take` and `PageSize` (for example to 200) in a shared request validator.
    5. Return `Ok(empty list)` from `GetFiles` instead of `Failed`.
  - **Web Forms Frontend Impact**: `GetFiles` returning success with an empty list instead of a failure is a `Breaking Change` for the photo/video dialogs if they show `message` on failure. Check the ManageProject worker-file dialogs. Everything else: None.

- [ ] **[APP-116]**: Failure types are inconsistent: `Result.Failed` is used for not-found, forbidden and conflict across the Projects feature
  - **Priority & Layer**: MEDIUM — Application (Result/error pattern drift, MAJ-09 follow-up)
  - **Files & Lines**: Not found returned as `Failed`: `ChangeProjectStatusCommandHandler`, `CheckListDoneCommandHandler`, `CreateProjectLogCommandHandler`, `DeleteProjectCommandHandler`, `FailedProjectCommandHandler`, `SaveCustomerReactionsCommandHandler`, `UpdateProjectCommandHandler`, `GetProjectQueryHandler`, `SendRulesMessageCommandHandler`, `GetProjectStatusQueryHandler`, `DeleteProjectStatusCommandHandler`, `UpdateProjectStatusCommandHandler`, `ProjectRulesAcceptanceCreateCommandHandler`. Forbidden returned as `Failed`: `UpdateProjectCommandHandler` line 91, `DeleteProjectCommandHandler` line 54, `CreateProjectsForDaySchedulesHandler` line 151. Conflict returned as `Failed`: duplicate code (Create line 33 / Update line 50), "already failed", "already accepted", duplicate priority/step. `Result<long>.Failed` returned from `Result` handlers: `DeleteProjectCommandHandler`, `DeleteProjectStatusCommandHandler`.
  - **Problem Analysis**: CLAUDE.md says to use `Result.NotFound/Conflict/Forbidden/Unauthorized/Invalid` so that `ResultHttpStatusFilter` maps them to HTTP status codes once `ApiResponses:MapFailuresToHttpStatusCodes = true`. Only `CreateProject` (Forbidden, NotFound) follows it, so turning the flag on would produce inconsistent status codes for the same kinds of failure.
  - **Exact Refactoring Plan**:
    1. Replace each `Failed` with the matching typed factory.
    2. Return non-generic `Result` from `Result` handlers.
    3. Add a unit test per handler for the error type.
  - **Web Forms Frontend Impact**: None while the flag is false. With the flag on, 404/403/409 codes appear; the brief says the frontend is ready.

### Application — Schedules, Shifts, Holidays, Families

- [ ] **[APP-207]**: DeleteSchedule ignores the save result and leaves dependents pointing at a deleted schedule
  - **Priority & Layer**: MEDIUM — Application
  - **Files & Lines**: `Schedules/Commands/DeleteSchedule/DeleteScheduleCommandHandler.cs` L9-77
  - **Problem Analysis**: `var result = await uow.SaveChangesAsync(ct);` is never checked — always returns `Ok`. Soft delete (`SoftDeleteInterceptor`) keeps deposit `Transactions`, `ProjectTime`, accepted rules and short URLs referencing a deleted schedule (deposits disappear from the schedule list but stay in the ledger). No check for paid deposits before delete. Not-found returns `Failed` instead of `NotFound`. ~40 lines of commented-out code, unused `IsConfirmedSendNotif`/`sendSmsCancel` (MIN-01 leftover). `SingleOrDefaultAsync` on reminders throws if two exist.
  - **Exact Refactoring Plan**: 1. Return the save result. 2. Reject (`Result.Conflict`) when a `ScheduleDeposit` transaction exists, or cancel instead of delete. 3. Remove/deactivate linked `ProjectTime` and active deposit short URLs in the same save. 4. `Result.NotFound`; delete dead code; remove all reminders with `Where(...).ExecuteDelete`/`RemoveRange`.
  - **Web Forms Frontend Impact**: None (Internal refactor) — `DeleteCommandDto` shape unchanged.

- [ ] **[APP-208]**: Shift/holiday changes are not serialized with bookings and holidays are never enforced
  - **Priority & Layer**: MEDIUM — Application
  - **Files & Lines**: `ShiftSchedules/Commands/SaveMonthScheduleCommandHandler.cs` L18-79; `Holidays/Commands/CreateHoliday/CreateHolidayCommand.cs`; booking handlers (no `uow.Holidays` usage anywhere outside Holidays feature)
  - **Problem Analysis**: `SaveMonthSchedule` deletes and re-inserts a whole month of `StudioWorkDay` rows without `ScheduleBookingLock` and without checking existing bookings, so a day can be turned off / shifts shrunk while schedules exist or while a concurrent booking validates against the old shifts. It has no validator: `TimeSpan.Parse` on bad strings (500), `Start < End` and shift non-overlap unchecked, invalid `Day` gives a default `MiladiDate`, null `Staff` → NRE. Holidays are stored but no booking path (Create/Update/CreateApointment/GetAppointments) consults them; `CreateHoliday` has no date validation/normalization and a check-then-insert duplicate guard with no unique index. Needs confirmation whether holidays are meant to block bookings.
  - **Exact Refactoring Plan**: 1. Add `SaveMonthScheduleCommandValidator` (time format, start<end, shifts disjoint, valid day). 2. Run the save in a transaction, take `ScheduleBookingLock` for affected days (or a per-hall-month lock that booking also takes), and return `Result.Conflict` listing schedules outside new shifts/off days. 3. Validate `Holiday.Date` with `PersianDate`, store normalized, add unique `(TenantId, Date)` filtered index. 4. Check holidays in the shared working-time validation (APP-201).
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[APP-209]**: Read handlers load tracked entities / evaluate in memory instead of AsNoTracking projections; missing navigations give wrong data
  - **Priority & Layer**: MEDIUM — Application
  - **Files & Lines**: `Schedules/Queries/GetAllSchedules/GetAllSchedulesQueryHandler.cs` L11-63 (Include Family/PhotoTopic/Transactions, map in memory; `x.Location`/`x.Project` never included and no lazy loading → `LocationTitle`/`ProjectTitle` always `""`; `x.MiladiDate.Date == today` non-sargable; `request.Date.Value` NRE when neither Id nor Date given; returns `List` not `Result`); `Families/Queries/GetFamilyInfoForTrackingModal/...Handler.cs` (tracked Include graph); `Families/Queries/GetFamily/GetFamilyQueryHandler.cs` (useless Includes, returns `Ok(null)` when not found); `Schedules/Queries/GetScheduleDepositState/...Handler.cs` and `CancelScheduleDepositNotif` (no not-found handling); `Families/Queries/GetFamilyNotification/...Handler.cs` (3-4 `SingleAsync` round trips that throw for unknown key/id); `Families/Queries/GetFamilyFinancialInfoForTrackingModal/...Handler.cs` (5 sequential aggregates); `Families/Queries/GetFamilies/GetFamiliesQueryHandler.cs` (`CreationTime.Date` non-sargable, unbounded `PageSize`)
  - **Problem Analysis**: Violates "Reads: AsNoTracking + explicit Select projection" and Result pattern; produces a real data bug (location/project titles empty) and 500s on missing parameters/rows.
  - **Exact Refactoring Plan**: 1. Rewrite `GetAllSchedules` as one `Select` projection (`Location.Title`, `Project.Title`, `Transactions.Sum`, deposit-notif `Any` subquery) with a range filter `MiladiDate >= day && < day+1`; validator requiring Id or Date. 2. Project tracking-modal/notification queries into DTOs in one query; `FirstOrDefault` + `Result.NotFound`. 3. Combine financial sums in one grouped query. 4. Use range predicates for date filters; clamp `PageSize` (1..100) in a validator.
  - **Web Forms Frontend Impact**: None (Internal refactor) — `locationTitle`/`projectTitle` start returning real values (used on `AddEditProject_Old.aspx`).

- [ ] **[APP-210]**: Multiple SaveChangesAsync per command and wrong notification factory in schedule event handler
  - **Priority & Layer**: MEDIUM — Application
  - **Files & Lines**: `Schedules/Commands/CreateApointment/CreateApointmentHandler.cs` (up to 5 saves, one extra save just to add an event, L103-116); `Families/Commands/CreateFamilyWithDetails/...Handler.cs` (3-4 saves to obtain ids); `UpdateFamilyWithDetails/...Handler.cs`; `Schedules/Events/CreateScheduleEventHandler.cs` L160 and `CancelScheduleEventHandler.cs` (each SMS = 2 saves); `Families/Services/SendNotificationService.cs` L90-164 (2 saves + synchronous SMS per recipient, unbounded `familyIds`, mutates shared `shortUrlPaymentInfo.PersonId`, `SendAsync` throws `NotImplementedException`)
  - **Problem Analysis**: CLAUDE.md: "one command = one transaction = one SaveChangesAsync where possible". Ids are only needed because navigations aren't used. `CreateScheduleEventHandler.SendSmsAsync` uses `Notification.ForCancelSchedule` for booking/time-change SMS — notifications are mis-typed as cancellations in reports. Bulk send runs N×(2 saves + HTTP) inside one request.
  - **Exact Refactoring Plan**: 1. Build `Family { Father = new Person{...}, Mother = ..., Children = ... }` graphs and save once. 2. Add a proper `Notification.ForSchedule(...)` factory. 3. Bulk SMS: create all notifications in one save, send via background worker/queue, cap `familyIds`, copy `ShortUrlPaymentInfo` per recipient; remove or implement `SendAsync`.
  - **Web Forms Frontend Impact**: None (Internal refactor).

### Application — Invoices, Transactions, Costs, Products, Project Workers

- [ ] **[APP-307]**: Money math has no rounding policy, uses different column precision for invoices and the ledger, and is duplicated between Create and Update invoice
  - **Priority & Layer**: MEDIUM — Domain / Application (Invoices) / Persistence
  - **Files & Lines**: `Invoices/Commands/CreateInvoice/CreateInvoiceCommandHandler.cs` L103-134, L148-180; `Invoices/Commands/UpdateInvoice/UpdateInvoiceCommandHandler.cs` L120-155, L167-201; `Studio.Infrastructure.Persistence/Configuration/TransactionConfig.cs` (`BedPrice`/`BesPrice` `decimal(18,0)`); Invoice money columns `decimal(18,2)` (model snapshot)
  - **Problem Analysis**:
    - `SumDiscount = SumPrice * pct / 100` and `TaxPrice = (SumPrice - SumDiscount) * tax / 100` are never rounded explicitly.
    - The invoice stores them as `decimal(18,2)`, but the matching ledger rows (`BedPrice = SumPriceWithTax`, `BesPrice = SumDiscount`) are `decimal(18,0)`, so SQL Server rounds them silently. `Invoice.FinalPrice` and the family balance (`Sum(Bed-Bes)`) then drift by up to 1 unit per invoice.
    - The same ~90 lines (permission, totals, tax, ledger rows) are copied into Create and Update, and they have already drifted: different discount descriptions, Update has no validator, and Update ignores `ProjectId`.
    - Tax uses `byte.Parse(setting ?? "0")`.
    - This is business logic in handlers instead of a Domain aggregate (CLAUDE.md "Business rules live in Domain entities/domain services").
  - **Exact Refactoring Plan**:
    1. Add `Invoice.Reprice(lines, discountSpec, taxPercent)` in Domain. It computes totals with `Math.Round(x, 0, MidpointRounding.AwayFromZero)` and syncs its `InvoicePrice`/`InvoiceDiscount` ledger rows.
    2. Align the precision: make both sides the same scale (migration after checking existing fractional values). Add a unit test that `FinalPrice == Sum(ledger rows of invoice)`.
    3. Read `TaxPercent` through a typed settings port with `TryParse` → `Result.Invalid`.
    4. Make both handlers call the domain method, so no math remains in Application.
  - **Web Forms Frontend Impact**: None (Internal refactor) — amounts may differ by ≤1 unit where fractional values existed.

- [ ] **[APP-308]**: Weak or missing validators on money and worker commands
  - **Priority & Layer**: MEDIUM — Application
  - **Files & Lines**:
    - `CreateInvoice/CreateInvoiceCommandValidator.cs`: no `DiscountPercent <= 100`; no `DiscountPrice <= sum`; `Price >= 0` while the handler rejects 0 (handler L76-79, drift); no `BuyPrice >= 0`; no `Desc`/detail `Desc` `MaximumLength(4000)`; `DetailCount` is client-supplied and never derived.
    - `Products/Commands/Shared/ProductUpsertValidator.cs`: negative `SalePrice`/`BuyPrice`/`InventoryCount` pass (`SalePrice=-5, BuyPrice=null` → `CheckPrice` true); no `Desc` max length.
    - `CreatePayment/CreatePaymentCommandValidator.cs`: `Time` only `NotEmpty` (then `TimeOnly.Parse`).
    - `CreateWorkerDesc/CreateWorkerDescCommandValidator.cs`: no `MaximumLength`, no `ProjectId > 0`.
    - No validator for `OnlinePaymentSetResultCommand` (Guid), `CreateOnlinePaymentCommand` (Token), `ChangeProjectWorkerStepCommand`, `WorkerCheckListDoneCommand`.
  - **Problem Analysis**: Bad input reaches handlers and either corrupts money values (negative product prices pre-fill invoice lines; >100% discounts) or throws → 500 instead of `400 ValidationProblemDetails` (CLAUDE.md validation rule).
  - **Exact Refactoring Plan**:
    1. Add the rules above, using `Must(TryParse…)` for Time and Guid.
    2. Derive `DetailCount = InvoiceDetails.Count` in the domain and ignore the client value.
    3. Align the handler and validator on `Price > 0` and remove the duplicate handler checks.
  - **Web Forms Frontend Impact**: Breaking Change (minor) — previously accepted invalid inputs now return 400.

- [ ] **[APP-309]**: Exceptions used for expected failures produce 500s in finance and worker handlers
  - **Priority & Layer**: MEDIUM — Application
  - **Files & Lines**:
    - `OnlinePaymentSetResultCommandHandler.cs` L21 `Guid.Parse`, L68-71 `SingleAsync` setting, L84-88 empty `catch { }`.
    - `CreatePaymentCommandHandler.cs` L29-39, L47-57, L86-90 `SingleAsync`; L59 `TimeOnly.Parse`.
    - `CreateInvoiceCommandHandler.cs` L24-29, L81-91 `SingleAsync`; L119 `byte.Parse`.
    - `UpdateInvoiceCommandHandler.cs` L41-51 `SingleAsync` followed by a dead `== null` check; L167 `Payments.Single`.
    - `CustomerCreateOnlinePaymentCommandHandler.cs` L38 `families.Single()`: throws for 0 families (anonymous/staff caller) or >1 families (a parent in two families); the null check at L40 is dead.
    - `CreateOnlinePaymentCommandHandler.cs` L49 (deserialized json may be null), L122-145 `SingleAsync`.
    - `ChangeProjectWorkerStepCommandHandler.cs` L49, L87, L100, L112, L146: `steps.Single` throws when the target or current step is not in the user's visible step list.
    - `GetAllProjectsWithDetailForDesignerQueryHandler.cs` L162 `Category.Value`.
    - `GetWorkerStepsQueryHandler.cs` L10-12 `SingleAsync`, L83 `throw new Exception` (unreachable).
  - **Problem Analysis**: CLAUDE.md: "Expected failures … return Result<T>. Do not throw for control flow." Invalid ids or cross-tenant ids, a missing setting, or a malformed time give generic 500s.
  - **Exact Refactoring Plan**:
    1. Replace these lookups with `FirstOrDefaultAsync` + `Result.NotFound`.
    2. Use `TryParse` or the validators from APP-308; remove the empty `catch`.
    3. Customer payment: 0 families → NotFound; more than one → require a `FamilyId` that is checked against the caller.
    4. ChangeStep: `FirstOrDefault` → `Result.Forbidden`.
  - **Web Forms Frontend Impact**: None (Internal refactor) — 500 becomes a `Result` failure.

- [ ] **[APP-310]**: The family, invoice, project and schedule a payment or invoice points to are never checked against each other
  - **Priority & Layer**: MEDIUM — Application (Transactions, Invoices)
  - **Files & Lines**: `CreatePaymentCommandHandler.cs` L25-75; `CreateInvoiceCommandHandler.cs` L81-101
  - **Problem Analysis**: When `FamilyId` is supplied, `InvoiceId`/`ProjectId`/`ScheduleId` are stored without checking that they belong to that family. This produces a credit on family A linked to family B's invoice or project, and per-project payment views (`GetAllPaymentsOfProject`) disagree with family balances. `CreateInvoice` does not check that `ProjectId` belongs to `FamilyId`. FK ids are not tenant-checked (`TenantIntegrityInterceptor` validates only the row's own `TenantId`). The handler mutates `request.FamilyId` (L29-39).
  - **Exact Refactoring Plan**:
    1. Load the referenced invoice/project/schedule with one tenant-filtered projection and verify the `FamilyId` matches. Return `Result.Invalid` otherwise.
    2. Derive `FamilyId` from the invoice/project when both are given.
    3. Use a local variable instead of mutating the request.
  - **Web Forms Frontend Impact**: None (Internal refactor); inconsistent requests now return 400.

- [ ] **[APP-311]**: `Invoice.DateMiladi` is never set (stored as 0001-01-01)
  - **Priority & Layer**: MEDIUM — Application (Invoices)
  - **Files & Lines**: `CreateInvoice/CreateInvoiceCommand.cs` `ToDomain` L19-35; `UpdateInvoiceCommandHandler.cs` L104; `InvoiceConfig.cs` (`DateMiladi datetime2(0)` required)
  - **Problem Analysis**: Only the Shamsi `Date` string is assigned, so every invoice stores `DateMiladi = default(DateTime)`. Any reporting or sorting on this column (and the MAJ-08 UTC work) is wrong.
  - **Exact Refactoring Plan**:
    1. Set `DateMiladi = new PersianDate(Date).MiladiDate!.Value` in Create and Update.
    2. Backfill with a data migration from `Date`.
    3. Optionally switch the `GetInvoices` range filter to `DateMiladi`.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[APP-312]**: Invoices have no optimistic concurrency and can be edited freely after customer payments
  - **Priority & Layer**: MEDIUM — Domain / Persistence / Application (Invoices)
  - **Files & Lines**: `UpdateInvoiceCommandHandler.cs`; `Studio.Domain/Entities/Invoices/Invoice.cs` (no `RowVersion`)
  - **Problem Analysis**: Concurrent edits are last-writer-wins, and each edit rewrites the details and ledger rows. Totals can be lowered after money was received against the invoice, and only an `InvoiceChange` text row records it.
  - **Exact Refactoring Plan**:
    1. Add `RowVersion` (`IsRowVersion()`) with a migration. Carry it in `GetInvoiceDto`/`UpdateInvoiceCommand` and map `DbUpdateConcurrencyException` → `Result.Conflict`.
    2. Define a domain rule for invoices that have payments (e.g. the total cannot go below the paid amount unless the user is Admin).
  - **Web Forms Frontend Impact**: Breaking Change — `Invoice/Get` gains `rowVersion` and `Invoice/Update` must send it back (invoice edit page); stale edits return 409.
  - **Related**: APP-301

- [ ] **[APP-313]**: Domain-event handlers can fail after commit (→ 500 and retries that create duplicates), send SMS during the request, and report a stale balance
  - **Priority & Layer**: MEDIUM — Application (events) — relates to MAJ-02
  - **Files & Lines**: `Invoices/Events/CreateOrUpdateInvoiceEventHandler.cs` L22-24 (`SingleAsync` template), L70-98; `Transactions/Events/CreateTransactionEventHandler.cs` L131-172; `CreateInvoiceCommandHandler.cs` L90/L216 and `UpdateInvoiceCommandHandler.cs` L99/L216 (`ModPrice` from a balance read before save)
  - **Problem Analysis**:
    - Events dispatch after commit but inside the request. A missing `InvoiceUrl` template throws, so the client gets 500 for a saved invoice and a retry creates a duplicate. `CreateTransactionEventHandler` uses `SingleOrDefaultAsync` for the same lookup (drift).
    - SMS gateway calls plus 2 saves per recipient run synchronously.
    - The SMS "remaining balance" excludes the invoice the SMS is about.
  - **Exact Refactoring Plan**:
    1. Use `FirstOrDefaultAsync` + log and return when the template is missing. Catch and log notification failures in dispatch so they never fail a committed command.
    2. Compute `ModPrice` after save.
    3. Track the move to the outbox under MAJ-02.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[APP-314]**: The worker project list breaks search by project code, is unbounded, and uses `First()` without ordering
  - **Priority & Layer**: MEDIUM — Application (ProjectWorker)
  - **Files & Lines**: `ProjectWorker/Queries/GetAllProjectsWithDetailForWorker/GetAllProjectsWithDetailForDesignerQueryHandler.cs` L145-158, L176-199
  - **Problem Analysis**: The `SearchText` filter is applied twice. The second `Where` (L153-157) ANDs only Family/Title, so searching by project `Code` never matches. `ProjectTimes.First().Date` has no `OrderBy` (nondeterministic). The list is unpaged and grows without limit.
  - **Exact Refactoring Plan**:
    1. Delete the duplicate `Where`.
    2. Use `ProjectTimes.OrderBy(t => t.Id).Select(t => t.Date).FirstOrDefault()`.
    3. Add paging or a hard cap, coordinated with the board pages.
  - **Web Forms Frontend Impact**: None for 1-2; Breaking Change if 3 changes the response to `PaginatedResultDto` (designer/editor/album board pages).

- [ ] **[APP-315]**: Not-found, forbidden and conflict cases use untyped `Result.Failed`, so the `ErrorType` → HTTP mapping cannot work
  - **Priority & Layer**: MEDIUM — Application
  - **Files & Lines**: `DeleteInvoiceCommandHandler.cs` L10, L18; `UpdateInvoiceCommandHandler.cs` L50, L78, L83; `CreateInvoiceCommandHandler.cs` L57, L62; `GetInvoiceQueryHandler.cs` L33; `GetInvoiceForPrintQueryHandler.cs` L42; `DeletePaymentCommandHandler.cs` L11; `OnlinePaymentSetResultCommandHandler.cs` L30; `CreateOnlinePaymentCommandHandler.cs` L26-58; `DeleteCostCommandHandler.cs` L11; `UpdateCostCommandHandler.cs` L12; `GetCostQueryHandler.cs` L27; `DeleteProductCommandHandler.cs` L10, L17; `UpdateProductCommandHandler.cs` L24; `GetProductQueryHandler.cs` L15; `ChangeProjectWorkerStepCommandHandler.cs` L30, L95, L223, L240; `CreateWorkerDescCommandHandler.cs` L25-42; `GetAllWorkerDescQueryHandler.cs` L42; `GetWorkerStepsQueryHandler.cs` L54
  - **Problem Analysis**: The architecture state table says to use `Result.NotFound/Conflict/Forbidden`. With `MapFailuresToHttpStatusCodes=true` all of these become 400. Messages mix English and Persian ("Invoice not found.", "Pay not found.").
  - **Exact Refactoring Plan**:
    1. Switch to the typed factories.
    2. Localize the English messages.
  - **Web Forms Frontend Impact**: None (Internal refactor) while the flag is false.

### Application — Notifications, Templates, ShortUrl, Tags, Tracks, BasicInfo, Dashboard

- [ ] **[APP-404]**: `RetrySendNotification` can send duplicates (no concurrency guard, sends before the state change is saved, no validator) and also resends stale OTPs
  - **Status**: 🟡 **Partly 2026-12-14**: OTP rows are no longer re-sent (SEC-N05). The duplicate-send claim, the validator and the error text are still open.
  - **Priority & Layer**: MEDIUM — Application (Notification)
  - **Files & Lines**: `Features/Notification/Commands/RetrySendNotification/RetrySendNotificationCommandHandler.cs:15-49`
  - **Problem Analysis**: Two clicks or two staff members retrying the same ids each load `FailedTime != null` rows and each send. Nothing claims the row first (no rowversion, no lock). The SMS goes out before the save. There is no validator, so `Ids` can be null (EF throws, 500) or unbounded. OTP notifications (`OTPCode != null`) are retried as well, which delivers an expired code. The error text contains the mobile number under the label "خانواده".
  - **Exact Refactoring Plan**:
    1. Add a `RetrySendNotificationCommandValidator` (`Ids` not empty, at most 100 entries).
    2. Claim the rows atomically before sending (`ExecuteUpdateAsync(set FailedTime = null, RetryingAt = now) where Id in ids and FailedTime != null`), send only the rows that were claimed, and exclude `OTPCode != null`.
    3. Return the per-item results with the family title rather than the raw mobile number.
  - **Web Forms Frontend Impact**: None (Internal refactor). `SentSms.aspx:285` reads the same envelope.

- [ ] **[APP-405]**: The `UrlClick` flow can skip the required rules acceptance, throws a 500 when the customer record is missing, and checks the payment gateway inconsistently
  - **Priority & Layer**: MEDIUM — Application (ShortUrl)
  - **Files & Lines**: `Features/ShortUrl/Commands/UrlClickCommandHandler.cs:49-60`, `:100-121`, `:184-212`
  - **Problem Analysis**:
    1. When `AcceptRulesBeforePay` is true and `RulesAcceptanceAsync` fails (project or schedule not found), the `if (ruleRes.Success)` block is skipped and the handler returns `res`, the payment page. The customer can pay without accepting the rules.
    2. When `customer` is null (person deleted), `customerName` is null and line 194 reads `customer.Gender`, which throws `NullReferenceException` on an anonymous endpoint.
    3. The gateway-configured check only runs for `ShortUrlTypes.Payment`, not `ScheduleDeposit`.
    4. `JsonData` is deserialized twice.
    5. The message "درخوست عیجیبیست!!!" is unprofessional.
    6. `UsedAt` and `LastClickJsonInfo` are saved before the type and payment checks, using `DateTime.Now`.
  - **Exact Refactoring Plan**:
    1. If `AcceptRulesBeforePay` is set and `ruleRes` failed, return `ruleRes` (or `Result.Invalid`) and never the payment result.
    2. Guard the null customer: `customer is null → Result.NotFound(...)`.
    3. Apply the gateway check to both payment types.
    4. Deserialize `ShortUrlPaymentInfo` once and pass it down.
    5. Replace the message with a generic one.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[APP-406]**: `CreateItem` catches all exceptions and returns `ex.Message`, and its template lookup uses `SingleAsync`
  - **Priority & Layer**: MEDIUM — Application (BasicInfo)
  - **Files & Lines**: `Features/BasicInfo/Commands/CreateItem/CreateItemCommandHandler.cs:49-91` (`catch (Exception ex) … Result<long>.Failed(ex.Message)`), `:99-178` (`SingleAsync` for base templates; second SaveChanges inside `InsertNotificationTemplateIfNeed`)
  - **Problem Analysis**: This breaks CLAUDE.md "Never return exception.Message … to clients outside Development" and "single global IExceptionHandler". A missing or duplicate base template (`SingleAsync`) or a SQL error is returned verbatim. The handler opens its own transaction with `BeginTransactionAsync` instead of using `uow.ExecuteInTransactionAsync`, and the six template-clone branches are copy-paste.
  - **Exact Refactoring Plan**:
    1. Remove the try/catch and wrap the work in `uow.ExecuteInTransactionAsync`.
    2. Replace `SingleAsync` with `FirstOrDefaultAsync`, and return `Result.Failed("قالب پایه یافت نشد")` when it is missing.
    3. Add the cloned template and the item to the context and save once: set `item.NotificationTemplate = clone` (a navigation) so EF orders the inserts.
    4. Replace the if-chain with a `Dictionary<Categories, (string key, bool appendTitle, bool activate)>`.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[APP-407]**: Validators are missing or weak, and several inputs throw (500) instead of returning 400
  - **Priority & Layer**: MEDIUM — Application (all scope areas)
  - **Files & Lines**:
    - No validator: `RetrySendNotificationCommand`, `UpdateTemplateCommand`, `UpdateTemplateTextCommand`, `DeleteNotificationScheduleCommand`, `CreateSubItemsCommand`, `UpdateItemDescCommand`, `DeleteItemCommand`, `AssignTagToFamily/ProjectCommand`, `UnassignTag*Command`, `DeleteTag/DeleteTagGroupCommand`, `UrlClickCommand` (Token), `GetDaySchedulesQuery` (Date), `GetDayCountsQuery`, `GetScheduleFamilyInfoQuery` (unbounded `ScheduleIds`).
    - `CreatePaymentNotificationValidator`: no rule requiring one of FamilyId/ProjectId/InvoiceId, `ScheduleId` required for `ScheduleDeposit`, `RemindDate`/`RemindTime`/`ExpireDate`/`ExpireTime` format and future-ness, `Text.MaximumLength`, or `IsInEnum`. The handler duplicates the date checks (lines 56-70 vs 176-201), and line 67 reports the expire-date error with the reminder message "تاریخ یادآوری". `TimeOnly.Parse(remindTime)` (lines 185, 195, 298, 450) throws on bad or null input, and `uow.Invoices…SingleAsync` (line 91) throws for an unknown invoice. There is no check that the schedule, project or invoice belongs to `FamilyId`.
    - `CreateNotificationCommandValidator`: no cap on `FamilyIds` and no text max length.
    - `SaveProjectTypeTemplatesCommandValidator:13-16`: `.Must(t => t.Select…)` runs even when `Templates` is null (no `Cascade(Stop)`), which throws `NullReferenceException` for JSON `"templates": null`.
    - `CreateTagGroup/UpdateTagGroup` validators: no `IsInEnum()` on `TagGroupType`. `AssignTagToFamily/Project` handlers do not check that the tag's group type matches (`TagGroupTypes.Family` vs `Project`).
    - `ItemUpsertValidator`: no `Color` length or format rule, no `ParentId != Id`, and no existence or category check for `ParentId`/`DefaultProjectTypeId`.
    - `CreateSubItemsCommandHandler:29`: `item.SubItems.Single(x => x.Id == reqSubItem.Id)` throws when the id belongs to another parent, and `request.SubItems` null throws as well.
    - `GetDaySchedulesQueryHandler:110`: `shiftRes.Data.SingleOrDefault()` throws when there are several shifts. An invalid `Date` silently queries `Date == null`.
  - **Problem Analysis**: This breaks CLAUDE.md "Validation: FluentValidation … failures surface as 400" and "Do not throw for control flow". Bad input currently becomes a 500 ProblemDetails, or a silently wrong result.
  - **Exact Refactoring Plan**:
    1. Add the missing validators, using `Cascade(CascadeMode.Stop)` on collection rules.
    2. Move all `CreatePaymentNotification` date and time parsing into the validator (`TimeOnly.TryParse`, remind before expire, remind after now). Remove the duplicated handler block and fix the expire message.
    3. Replace `SingleAsync`/`Single` with `FirstOrDefault` plus `Result.NotFound/Invalid`.
    4. In the Assign-tag handlers, check `tag.Group.TagGroupType == Family/Project`.
    5. Add item parent and default-project-type existence checks to `ItemUpsertValidator` (async `MustAsync` through a port, or in the handler).
  - **Web Forms Frontend Impact**: None (Internal refactor). Invalid input moves from 500 to 400 `ValidationProblemDetails`, which `ajaxAuthCall` already displays.

- [ ] **[APP-408]**: Most handlers in scope return untyped `Result.Failed` for not-found, conflict and forbidden cases, and some messages lack string interpolation
  - **Priority & Layer**: MEDIUM — Application
  - **Files & Lines**: Tags (every command and `GetTagGroup`), Tracks (every handler, for example `DeleteTrackDetailCommandHandler:18` "not allowed" returned as `Failed`), `BasicInfo` (`DeleteItem`, `UpdateItem`, `UpdateItemDesc`, `CreateSubItems`, `GetItem`), `NotificationTemplates` (`UpdateTemplate:14`, `UpdateTemplateText:13`, `GetTemplate:27`), `DeleteNotificationScheduleCommandHandler:12`, `UrlClickCommandHandler`; `GetTemplateQueryHandler:27` `"Notification with ID {request.Id} not found."` and `GetItemQueryHandler:14` `"Record with ID {request.Id} not found."` (no `$`, and English among Persian messages)
  - **Problem Analysis**: CLAUDE.md requires `Result.NotFound/Conflict/Forbidden/Invalid`, so `ApiResponses:MapFailuresToHttpStatusCodes=true` can produce 404/409/403. MAJ-09 is marked Done, but these handlers were never migrated, so once the flag is enabled they will all map to the generic failure status. Only `SaveProjectTypeTemplates` and `GetProjectTypeTemplates` use the typed results.
  - **Exact Refactoring Plan**:
    1. Replace with `Result.NotFound` for missing rows, `Result.Conflict` for duplicate title, already assigned and in-use, `Result.Forbidden` for the ownership checks in `Edit/DeleteTrackDetail`, and `Result.Invalid` for a closed case.
    2. Fix the two un-interpolated messages and use Persian text.
  - **Web Forms Frontend Impact**: None while the flag is false. With the flag true, status codes change from 200/400 to 404/409/403 carrying the Result envelope, which `ajaxAuthCall` already handles. Raw `.fail()` handlers such as `tracking-modals.js` will show their generic text.

- [ ] **[APP-409]**: Authorization decisions are coded in handlers as `Role != Admin` comparisons, and `DeleteTrack` has no ownership or closed-case rule
  - **Priority & Layer**: MEDIUM — Application (Tracks, BasicInfo)
  - **Files & Lines**: `Features/Tracks/Commands/DeleteTrackDetail/DeleteTrackDetailCommandHandler.cs:18`, `EditTrackDetail/EditTrackDetailCommandHandler.cs:20`, `BasicInfo/Queries/GetAllItems/GetAllItemsQueryHandler.cs:27` (role checks); `Tracks/Commands/DeleteTrack/DeleteTrackCommandHandler.cs:7-17`
  - **Problem Analysis**: CLAUDE.md asks for "policy-based authZ instead of comparing user IDs/magic constants". MIN-07 only removed the `AdminId` checks. The rules are inconsistent: a detail can only be deleted by its creator or an Admin, yet **any** staff member can delete the whole track, closed tracks included. Deleting a track soft-deletes it and its details stay behind as orphans, still matching `Deleted == false`. `CreateTrackDetail` ignores its own `trackDetailId`/`detailId` parameters.
  - **Exact Refactoring Plan**:
    1. Add a `TrackOwnerOrAdmin` resource-based authorization requirement in Api, or an `ICurrentUserService.IsInRole(Roles.Admin)` helper that the handlers call. Return `Result.Forbidden`.
    2. Apply the same rule to `DeleteTrack`, and reject it when `IsCaseClosed` (or only allow Admin). Soft-delete the details in the same SaveChanges.
    3. Replace the `ProjectType` permission filter in `GetAllItems` with a reusable `IDataPermissionService` and do the filtering in SQL (join `DataPermissions`) instead of in memory.
  - **Web Forms Frontend Impact**: None (Internal refactor). `Follow.aspx` or `tracking-modals.js` will show the forbidden message when the delete is refused.

- [ ] **[APP-410]**: The `GetNotificationSchedules` "to date" filter drops the last day, and the queue DTO and labels are inconsistent
  - **Priority & Layer**: MEDIUM — Application (NotificationSchedules)
  - **Files & Lines**: `Features/NotificationSchedules/Queries/GetNotificationSchedules/GetNotificationSchedulesQueryHandler.cs:36-41` (`x.SendAt <= miladi`, where `miladi` is midnight), `:59-82`; `GetNotificationSchedulesDto.SendAtTime` (never set); `DeleteNotificationScheduleCommandHandler.cs:9-16`
  - **Problem Analysis**: `SendAt` holds a time of day, so every message scheduled after 00:00 on the selected to-date is excluded. `GetNotifications` does it correctly with `SendAt.Date <= miladi`. `SendAtTime` is never populated because the time is concatenated into `SendAtDate`. The title suffix resolves only `"Project"` (a magic string). Deposit reminders are stored with `nameof(Schedule)`, so they show a raw English "(Schedule)". `Delete` lets a user remove a schedule that has already been sent.
  - **Exact Refactoring Plan**:
    1. Use `x.SendAt < miladi.AddDays(1)` (sargable). Apply the same change to `GetNotifications` (`SendAt.Date` is non-sargable).
    2. Populate `SendAtTime` or remove the property (check `QueueSMS.aspx` first).
    3. Replace the entity-name strings with constants and resolve Schedule labels (family title plus date) in the same batch query.
    4. In `Delete`, reject rows where `SentAt != null` with `Result.Conflict`.
  - **Web Forms Frontend Impact**: None (Internal refactor). `QueueSMS.aspx:209` shows more rows for the last day, and the DTO shape is unchanged.

- [ ] **[APP-411]**: Uniqueness rules are check-then-insert with no DB constraint (tag titles, tag group titles, item title, priority and CustomerAgreement)
  - **Priority & Layer**: MEDIUM — Application / Persistence
  - **Files & Lines**: `Tags/TagGroups/Commands/CreateTagGroup|UpdateTagGroup/*Handler.cs`, `Tags/Tags/Commands/CreateTag|UpdateTag/*Handler.cs`, `BasicInfo/Commands/CreateItem|UpdateItem/*Handler.cs`; `Configuration/Tags/*Config.cs` (only FamilyTag and ProjectTag have unique indexes)
  - **Problem Analysis**: This breaks CLAUDE.md "Concurrency-sensitive invariants must be enforced by the database". Two concurrent saves create duplicates, and the "only one customer-agreement step" invariant can be broken. When the unique index on `FamilyTag`/`ProjectTag` is violated by a race, the user gets the generic `SaveFailedMessage`. `UpdateItem` runs its duplicate checks against `request.CategoryId`, which the client controls, not the stored `item.CategoryId`, so the check can be bypassed. `UpdateItemCommand` derives from the `CreateItemCommand` record, so a behaviour or validator registered for the base type would also apply to updates.
  - **Exact Refactoring Plan**:
    1. Add filtered unique indexes with a migration: `TagGroup(TenantId, Title) WHERE Deleted=0`, `Tag(TenantId, GroupId, Title) WHERE Deleted=0`, `Item(TenantId, CategoryId, ParentId, Title) WHERE Deleted=0`, `Item(TenantId, CategoryId) WHERE CustomerAgreement=1 AND Deleted=0`. Check the existing data for duplicates first.
    2. Map unique-violation `DbUpdateException` (SQL 2601/2627) to `Result.Conflict` in `StudioUnitOfWork.SaveChangesAsync`.
    3. In `UpdateItem`, use `item.CategoryId` for the checks. Make `UpdateItemCommand` a standalone record that implements `IItemUpsert`.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[APP-412]**: `UpdateTemplate` calls synchronous EF `ToList()` (a MIN-06 regression), cannot clear users, ignores `Keywords`, and template text is not validated
  - **Priority & Layer**: MEDIUM — Application (NotificationTemplates)
  - **Files & Lines**: `Features/NotificationTemplates/Commands/UpdateTemplate/UpdateTemplateCommandHandler.cs:25-33`; `UpdateTemplateText/UpdateTemplateTextCommandHandler.cs:16`
  - **Problem Analysis**: `tmp.Users = uow.Users.Where(...).Select(x => x).ToList()` blocks a thread inside an async handler, although MIN-06 is marked Done. Sending an empty `Users` array keeps the old users, so they can never be removed. `Keywords` is accepted and ignored. `Update(tmp)` marks every column modified on an entity that is already tracked. `TemplateText` can be emptied on an active template, has no length limit, and unknown `{{…}}` tokens are sent to customers literally. `SaveProjectTypeTemplatesCommandValidator` already sets the pattern to follow.
  - **Exact Refactoring Plan**:
    1. Use `await ...ToListAsync(ct)`. Treat `Users = []` as "clear". Remove `Update()`.
    2. Keep `Keywords` accepted but document it as ignored (it is part of the request contract).
    3. Add `UpdateTemplateCommandValidator` and `UpdateTemplateTextCommandValidator` (max 4000, not empty when `Active`, unknown placeholders rejected using the regex from `GetProjectTypeTemplatesQueryHandler`).
  - **Web Forms Frontend Impact**: None (Internal refactor). Pages that send `Users: []` will now actually clear the template users, so check the template editor page.

- [ ] **[APP-413]**: Read handlers load tracked entities, or include navigations they never use
  - **Priority & Layer**: MEDIUM — Application
  - **Files & Lines**: `BasicInfo/Queries/GetItem/GetItemQueryHandler.cs:7-10`, `GetAllSubItems/GetAllSubItemsQueryHandler.cs:7-23`, `GetAllItemsDetailed/GetAllItemsQueryHandler.cs`, `Tracks/Queries/GetTrackDetailForEdit/*Handler.cs:11-13`, `GetOpenTrackListByFamilyId`, `GetMyFollowups`, `GetTrackGrid` (see APP-402), `Notification/Queries/GetNotifications/GetNotificationsQueryHandler.cs:55-57` (tracked `Family` loaded for two ids), `Dashboard/Queries/GetScheduleFamilyInfo/GetScheduleFamilyInfoQuery.cs:28-35` (four `Include`s ignored under `Select`), `GetDaySchedules/GetDaySchedulesQuery.cs:48` (`Include(Transactions)` ignored; whole `Hall`/`PhotoTopic` entities projected)
  - **Problem Analysis**: This breaks CLAUDE.md "Reads: AsNoTracking() + explicit Select projection to a DTO". The cost is change-tracker overhead and over-fetching.
  - **Exact Refactoring Plan**:
    1. Use `AsNoTracking()` and a `Select` straight to the DTO, for example `GetItem → NotificationTemplateText = x.NotificationTemplate.TemplateText`, `GetAllSubItems → uow.Items.Where(x => x.ParentId == id)`, and `GetNotifications → Select(f => new { f.FatherId, f.MotherId })`.
    2. Remove the ignored `Include`s. Project `Hall` and `PhotoTopic` as `{Id, Title}`.
  - **Web Forms Frontend Impact**: None (Internal refactor)

### Persistence

- [ ] **[PERSIST-07]**: Tenant-leading composite indexes are missing, so every tenant query filter scans
  - **Priority & Layer**: MEDIUM — Persistence (Configuration)
  - **Files & Lines**: all `Configuration/*Config.cs` for `BaseEntity` types. In the snapshot, `TenantId` appears in an index only on `ProjectTypeNotificationTemplate`, `ProjectTime` (last column) and `Project` (`Code, TenantId`, second column).
  - **Problem Analysis**: Every query gets `WHERE TenantId = @p AND Deleted = 0` from `StudioDbContext.QueryFilters.cs`, yet no table has an index that leads with `TenantId`. List and search endpoints on Family, Person, Schedule (date range), Invoice, Transaction, Notification (queue/sent, `SendAt`), Project, Cost and Track scan the whole multi-tenant table. Their cost grows with the total of all tenants, not with the current tenant's data.
  - **Exact Refactoring Plan**:
    1. Add filtered indexes (`HasFilter("[Deleted] = 0")`) such as `Schedule(TenantId, MiladiDate) INCLUDE(Time, Duration, HallId)`, `Invoice(TenantId, DateMiladi)`, `Transaction(TenantId, MiladiDate)`, `Notification(TenantId, SendAt)` plus `(TenantId, SentTime, FailedTime)` for the SMS worker, `Family(TenantId)`, `Person(TenantId, Mobile)`, `Project(TenantId, StatusId)` and `Cost(TenantId, Date)`.
    2. Validate each index against real execution plans or Query Store before shipping. Add one migration per group.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[PERSIST-08]**: `StudioUnitOfWork` gaps in transactions and error mapping (tracker not reset, unique violations reported as generic failures, lock timeouts returned as 500)
  - **Priority & Layer**: MEDIUM — Persistence (UnitOfWork)
  - **Files & Lines**: `Studio.Infrastructure.Persistence/UnitOfWork/StudioUnitOfWork.cs` `SaveChangesAsync` L19-37, `ExecuteInTransactionAsync` L39-63, `AcquireExclusiveLockAsync` L65-85, `BeginTransactionAsync` L99-102, `Dispose`/`DisposeAsync` L87-97
  - **Problem Analysis**:
    - (a) When a failed `Result` or an exception triggers a rollback, the `ChangeTracker` keeps entities that were already saved (now `Unchanged`, with identities that no longer exist) and entities that failed to save. Any later `SaveChangesAsync` in the same scope, such as post-commit domain-event handlers or a nested join, works on phantom state.
    - (b) If `RollbackAsync` throws because the connection is broken, it hides the original exception.
    - (c) `DbUpdateException` from unique or filtered-index violations (`IX_Project_Code_TenantId`, the `ProjectTime` unique index, the booking indexes, `DataPermission`) becomes a generic `Result.Failed` instead of `Result.Conflict` (409). CLAUDE.md says to use `Result.Conflict` for conflicts.
    - (d) `AcquireExclusiveLockAsync` throws `TimeoutException`. Nothing in `Studio.Api` maps it, so lock contention returns a 500 ProblemDetails, and the message includes the resource name.
    - (e) Handlers still call the raw `BeginTransactionAsync` (CreateItem, CreateFamilyWithDetails, UpdateFamilyWithDetails, CreateProjectsForDaySchedules, CreateApointment, CreateSchedule, UpdateSchedule, TenantCreatedSeedData, CreateUser). That exposes EF's `IDbContextTransaction` to Application (MAJ-01) and bypasses the commit-on-success rule.
    - (f) There is no `IExecutionStrategy` wrapper. Today that is fine because `EnableRetryOnFailure` is off, but enabling retry later will make every user-initiated transaction throw.
    - (g) The UoW disposes a DbContext that the DI container owns.
  - **Exact Refactoring Plan**:
    1. On rollback, call `_context.ChangeTracker.Clear()`. Wrap the rollback in `try/catch` and log, so the original exception is preserved.
    2. In `SaveChangesAsync`, check `e.InnerException is SqlException { Number: 2601 or 2627 }` and return `Result.Conflict(...)`.
    3. Return a typed `Result` from the lock (`Task<Result>`, Conflict on timeout), or add a `LockTimeoutException` that the global `IExceptionHandler` maps to 409/503 with a generic message.
    4. Migrate the listed handlers to `ExecuteInTransactionAsync`, then remove `BeginTransactionAsync` from `IStudioUnitOfWork`.
    5. Wrap `ExecuteInTransactionAsync` in `_context.Database.CreateExecutionStrategy().ExecuteAsync(...)`, so it already works if retry is enabled later.
    6. Remove `_context.Dispose()` from the UoW's `Dispose`/`DisposeAsync`.
  - **Web Forms Frontend Impact**: `Breaking Change` (only when `ApiResponses:MapFailuresToHttpStatusCodes=true`): unique-constraint failures become 409 instead of 400/200-with-failure, and lock timeouts become 409/503 instead of 500. The frontend is reported ready for status mapping.

- [ ] **[PERSIST-09]**: Financial and audit records are cascade-deleted, and soft delete interacts badly with EF client-side cascade and set-null
  - **Priority & Layer**: MEDIUM — Persistence (Configuration)
  - **Files & Lines**:
    - Cascades in the snapshot: Family→Invoice (convention), Invoice→InvoiceDetail (`InvoiceConfig` L40-43 and `InvoiceDetailConfig` L29-33 define the relation twice), Invoice→InvoiceChange, Family→Transaction (convention), Family→Schedule (`ScheduleConfig` L43-47), Family→Track→TrackDetail, Project→ProjectLog, UserRole→ProjectStaff (staff fees), UserRole→DataPermission, User→UserRole.
    - `User`→`StudioWorkDay` via `CreatedById`: `StudioWorkDayConfiguration` never calls `SetCreatableEntityConfig`, so the convention gives Cascade and `CreationTime` gets no default.
    - Category→Item (`ItemConfig` L34-38), Item(Group)→Product (`ProductConfig` L33-37; `InvoiceDetail→Product` is NoAction, so deleting a group fails or orphans).
  - **Problem Analysis**:
    - A hard delete of a Family (raw SQL, an admin script, or the tenant purge in `ExportData`/tenant offboarding) silently deletes all of its invoices, payments and schedules.
    - Deleting a UserRole deletes project staff fees. Deleting a user deletes work days.
    - Inside EF, the `SoftDeleteInterceptor` turns tracked cascades into soft deletes. But for optional relationships (convention `ClientSetNull`: `Transaction.ScheduleId/InvoiceId/ProjectId`, `Notification.*Id`, `Schedule.InvoiceId`), `Remove(principal)` makes EF **null the FK of tracked dependents** while the principal itself is only soft-deleted. The link between payment and schedule or invoice is then lost. Needs confirmation: check handlers that `Remove` a Schedule or Invoice with `Include(Transactions)` loaded.
  - **Exact Refactoring Plan**:
    1. Change financial FKs (Invoice.FamilyId, Transaction.FamilyId, Schedule.FamilyId, InvoiceChange.InvoiceId, ProjectStaff.StaffUserRoleId, StudioWorkDay.CreatedById) to `DeleteBehavior.Restrict`/`NoAction`. Keep Cascade only for true compositions (InvoiceDetail, ProjectTime children) and map each relation once.
    2. Make `StudioWorkDayConfiguration` call `entity.SetCreatableEntityConfig()`. TenantId config is also needed.
    3. In `SoftDeleteInterceptor`, ensure dependents keep their FK values. Either set `OnDelete(DeleteBehavior.Restrict)` for optional FKs on soft-deletable principals, or soft-delete the principal through a domain method instead of `Remove`.
    4. Write one migration that only alters the FK constraints.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [x] **[PERSIST-11]**: The `DataPermission` unique index ignores `Category` and soft delete
  - **Priority & Layer**: MEDIUM — Persistence (Configuration)
  - **Files & Lines**: `Configuration/Permissions/DataPermissionConfig.cs` L14-15 (`(UserRoleId, RowId)` unique, no filter); writer `Studio.Application/Features/DataPermission/Commands/AssignDataPermission/AssignDataPermissionCommandHandler.cs` L13-45
  - **Problem Analysis**: `RowId` points at different tables depending on `Category` (ProjectType, ProjectStatus, DesignerSteps, EditorSteps, AlbumSteps are all `Item`/`ProjectStatus` ids). A role can legitimately hold row 5 in two categories, but the index rejects it and the save returns a generic failure. Removing a permission soft-deletes it (`SoftDeleteInterceptor`), and the soft-deleted row keeps blocking a later re-grant of the same row. Separately, the handler at L36-38 calls `uow.DataPermissions.Remove(permission)` inside `if (permission == null)`. That throws `ArgumentNullException` (500) and the intended removal never happens (Application bug, found while following the reference).
  - **Exact Refactoring Plan**:
    1. Replace the index with `HasIndex(x => new { x.TenantId, x.UserRoleId, x.Category, x.RowId }).IsUnique().HasFilter("[Deleted] = 0")`, via a migration.
    2. Fix the inverted null check in `AssignDataPermissionCommandHandler`.
  - **Web Forms Frontend Impact**: None (Internal refactor)
  - **Related**: APP-002
  - **Status**: ✅ **Resolved 2026-11-12** (with APP-002/APP-003): index `UX_DataPermission_TenantId_UserRoleId_Category_RowId` filtered `[Deleted] = 0` (migration `DataPermissionCategoryUnique`), and the `Remove(null)` branch replaced by an upsert.

- [ ] **[PERSIST-12]**: `Child` has a duplicate shadow FK `FamilyId1`, so the `Child.Family` navigation is broken
  - **Priority & Layer**: MEDIUM — Persistence (Configuration)
  - **Files & Lines**: `Configuration/FamilyConfig.cs` L17-21 (`HasMany(f => f.Children).WithOne()`); `Studio.Domain/Entities/Child.cs` L11-12; snapshot `FamilyId1` (L268, L297, L4028)
  - **Problem Analysis**: `WithOne()` without the navigation means `Child.Family` is mapped by convention as a **second** relationship, with a nullable shadow column `FamilyId1` that is never populated. `Include(c => c.Family)` or projections through `c.Family` silently return null. The table also carries a dead column and index. No current code uses `Child.Family`, but it is a trap.
  - **Exact Refactoring Plan**:
    1. Change to `.WithOne(c => c.Family)` and generate a migration that drops `FamilyId1` and its index. Verify first that the column is all NULL.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[PERSIST-13]**: `ShortUrlRepo` commits the caller's whole unit of work, throws for control flow, and dereferences the request tenant
  - **Priority & Layer**: MEDIUM — Persistence (Repositories)
  - **Files & Lines**: `Repositories/ShortUrlRepo.cs` L17-41; `Repositories/SettingRepo.cs` L113; port location `Studio.Domain/Repositories` (`ISettingRepo`, `IShortUrlRepo`)
  - **Problem Analysis**:
    - `GenerateUrlAsync` calls `uow.SaveChangesAsync` on the shared scoped context. Every pending change the calling handler has tracked so far is flushed at that moment, outside any transaction unless the caller opened one. This breaks "one command = one SaveChanges".
    - On failure it throws `GenerateShortUrlException`, which breaks "Do not throw for control flow".
    - It reads `currentTenantService.CurrentTenant.TenantId`, which is null outside HTTP requests (background SMS workers call short-URL generation), and should use the context scope tenant.
    - It uses `DateTime.Now.AddMonths(6)` (MAJ-08).
    - The ports live in `Studio.Domain/Repositories`, but CLAUDE.md places ports in `Application/Common/Interfaces`. `SettingRepo` also depends on `Studio.Application.Dtos.ShortUrl` (unused using).
  - **Exact Refactoring Plan**:
    1. Have `GenerateUrlAsync` only `Add` the entity and return the URL (the token is client-generated, so no save is needed), leaving the save to the handler. Alternatively return `Result<string>`.
    2. Take the tenant from the `UseTenant` or context scope.
    3. Move the interfaces to `Studio.Application/Common/Interfaces` (MAJ-01 slice).
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[PERSIST-14]**: Interceptor edge cases: async-only overrides, local time, tenant scope fixed at `OnConfiguring`, and the system scope trusting explicit tenants
  - **Priority & Layer**: MEDIUM — Persistence (Interceptors / DbContext)
  - **Files & Lines**: `Interceptors/SoftDeleteInterceptor.cs`, `CreationInfoInterceptor.cs`, `ModifyInfoInterceptor.cs`, `InvoiceNumberInterceptor.cs` (only `SavingChangesAsync` overridden); `StudioDbContext.cs` L33-43; `Interceptors/TenantIntegrityInterceptor.cs` L62-72
  - **Problem Analysis**:
    - (a) A synchronous `SaveChanges()`, which nothing calls today (verified with grep), would **hard-delete** soft-delete rows and skip audit stamping. Only `TenantIntegrityInterceptor` overrides the sync path.
    - (b) `DateTime.Now` in every interceptor is MAJ-08, deferred by the owner. These are the per-file instances for that task.
    - (c) `CurrentTenantId` is copied from `ICurrentTenantService` once, in `OnConfiguring`, which runs at the context's first use. If any middleware or service touches the scoped `StudioDbContext` before tenant resolution, the request stays at tenant 0 (system scope) for its whole lifetime. Reads then return empty, and writes trust any explicit `TenantId`. Needs confirmation of middleware order versus first DbContext use.
    - (d) `CreatedById` falls back to `SeedConstants.AdminId`, the deleted seed admin of tenant 1, for anonymous or background writes. Rows of tenant N then reference a tenant-1 user.
  - **Exact Refactoring Plan**:
    1. Override `SavingChanges` (sync) in all interceptors and delegate to a shared method.
    2. Resolve the tenant lazily: make `CurrentTenantId` a getter that returns the explicit value if one was set, else `tenantService.CurrentTenant?.TenantId ?? 0`. EF evaluates the getter per query.
    3. Introduce a dedicated system user per tenant, or keep `CreatedById` nullable for system writes.
    4. Track (b) under MAJ-08.
  - **Web Forms Frontend Impact**: None (Internal refactor)

### Infrastructure

- [ ] **[INFRA-07]**: Production config is not committed and not validated: payment gateway URLs and Serilog sinks
  - **Priority & Layer**: MEDIUM — Infrastructure / Api config
  - **Files & Lines**: `Studio.Infrastructure/ConfigureServices.cs` L39-45 (`services.Configure<NovinOptions/ZarinpalOptions>` with no validation); `NovinOptions.cs`, `ZarinpalOptions.cs`; `Studio.Api/appsettings.json` (no `Novin`, `Zarinpal` or `Serilog` sections)
  - **Problem Analysis**: The gateway base URLs used to be hard-coded constants (OldNovin/OldZarrinpal). They now exist only in `appsettings.Development.json`. Without them on the server, `$"{null}/mhipg/..."` is a relative URI, `HttpClient` throws `InvalidOperationException`, and that is swallowed as "خطای سیستمی", so all payments fail. `Program.cs` reads Serilog only from configuration, and the base file has no `WriteTo`, so production may log nothing. Needs confirmation of the server's `appsettings.Production.json` / env vars. This breaks CLAUDE.md "AddOptions().Bind().ValidateDataAnnotations().ValidateOnStart()".
  - **Exact Refactoring Plan**:
    1. Add `[Required, Url]` to the gateway options and register them with `AddOptions<T>().BindConfiguration(...).ValidateDataAnnotations().ValidateOnStart()`.
    2. Commit the non-secret public gateway URLs in `appsettings.json`.
    3. Add a baseline Serilog section (File sink, `System.Net.Http: Warning` override) to `appsettings.json`.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[INFRA-08]**: Domain rules and orchestration live in Infrastructure hosted services
  - **Priority & Layer**: MEDIUM — Infrastructure → Application
  - **Files & Lines**: `MinutelySmsSenderWorker.cs` (whole file: cancel-on-unpaid-deposit, reminder targeting, `IgnoreQueryFilters` everywhere); `BirthdaySmsSenderWorker.cs`; L28-30 / L23-26 (scoped services stored in singleton fields); `MinutelySmsSenderWorker` ctor (`ILogger<BirthdaySmsSenderWorker>`, wrong category); L636 (`text = _renderer.Render(text, ...)` overwrites the template inside the per-person loop)
  - **Problem Analysis**: This breaks CLAUDE.md "Business rules live in Domain/Application handlers — never in … infrastructure". Writing tenant data with `IgnoreQueryFilters` in system scope bypasses the `UseTenant` model. The fields keep disposed scoped instances alive between ticks. When more than one person is passed, the second recipient gets the first recipient's rendered text.
  - **Exact Refactoring Plan**:
    1. Make the workers thin schedulers: per tick, per tenant, create a scope, call `uow.UseTenant(id)`, and send `ProcessDueNotificationsCommand` / `QueueBirthdayGreetingsCommand` (the latter already sketched in `BirthdayScheduler`).
    2. Use local variables instead of fields.
    3. Use `ILogger<MinutelySmsSenderWorker>`.
    4. Render into a per-person local.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[INFRA-09]**: HttpClient and Polly misuse in payment and SMS adapters
  - **Priority & Layer**: MEDIUM — Infrastructure
  - **Files & Lines**: `Studio.Infrastructure/ConfigureServices.cs` L40-45 (`AddHttpClient<T>()` followed by `AddScoped<T>()`); `KavenegarSmsSender.cs` L16, L26-35
  - **Problem Analysis**: The later `AddScoped<NovinPaymentGateway>()` / `AddScoped<ZarinpalPaymentGateway>()` overrides the typed-client registration. The gateways then get the default unnamed `HttpClient`, so per-client configuration (timeout, base address, handlers) is impossible and the 100 s default timeout applies to bank calls. In Kavenegar, a `static` circuit breaker is reassigned in every scoped constructor. State resets on each instance, so the breaker never trips, and concurrent requests race on the static field. The retry and fallback policies are built but never used.
  - **Exact Refactoring Plan**:
    1. Remove the `AddScoped` lines and keep `AddHttpClient<IPaymentGateway-impl>(c => { c.BaseAddress = opts.ApiBaseUrl; c.Timeout = 15s; })`, adding `.AddStandardResilienceHandler()` (Microsoft.Extensions.Http.Resilience 8.x).
    2. Make `KavenegarSmsSender` a typed client and delete the hand-rolled Polly code.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[INFRA-10]**: Payment gateway adapters: string-concatenated logs, exceptions for control flow, generic `Exception` from the selector
  - **Priority & Layer**: MEDIUM — Infrastructure (Payments)
  - **Files & Lines**: `NovinPaymentGateway.cs` L61, L70, L123, L137 (`_logger.LogError(content + response.StatusCode)`); `NovinPaymentGatewayConfigService.cs` (throws `PaymentGatewayException`; the file name does not match the `PaymentGatewayConfigService` class; `SingleOrDefaultAsync` throws on a duplicate setting); `PaymentGatewaySelector.cs` L26 (`throw new Exception(...)` gives 500); `NovinPaymentGateway` L48 (`long.Parse(OrderId)`)
  - **Problem Analysis**: The response body is used as the message template (CLAUDE.md: named placeholders, no interpolation or concatenation), which allows template injection and breaks structured logging. A missing configuration is an expected failure but is thrown as an exception. In the selector the exception escapes the handler and becomes a 500 with the generic message, so the customer sees no "gateway not configured" message. Mixed `Result.Failed` vs `Ok(FinalSuccess=false)` semantics between Novin and Zarinpal make the handler logic fragile.
  - **Exact Refactoring Plan**:
    1. `_logger.LogError("Novin {Operation} failed {StatusCode} {Body}", ...)`, with the body truncated.
    2. Config service returns `Result<string>` (`Result.Invalid`); selector returns `Result<IPaymentGateway>`, or uses keyed services `AddKeyedScoped<IPaymentGateway, ...>("Novin")`.
    3. Define a single contract: transport errors are `Failed`, bank declines are `Ok(FinalSuccess=false)`.
    4. Rename the file to match the class.
  - **Web Forms Frontend Impact**: None (Internal refactor). The r.aspx / CustomerPanel.aspx error text improves.

- [ ] **[INFRA-11]**: Excel export loads the whole tenant into the change tracker and exports soft-deleted children; EPPlus licensed as non-commercial personal
  - **Priority & Layer**: MEDIUM — Infrastructure (Export)
  - **Files & Lines**: `ExcelExportService.cs` ctor L17; `AddFamilySheetAsync` L60-67; `AddProjectsSheetAsync` L171-183; `AddInvoicesSheetAsync` L331-339 (`IgnoreQueryFilters` + `Include`)
  - **Problem Analysis**: Every sheet runs tracked `Include` queries over the entire tenant (CLAUDE.md: `AsNoTracking` + `Select` projection). `IgnoreQueryFilters` also disables the soft-delete filter on the included `Children`, `ProjectTimes` and `InvoiceDetails`, so deleted rows appear in the backup. `ExcelPackage.License.SetNonCommercialPersonal("Sajad khajeh")` is a Polyform non-commercial licence inside a commercial multi-tenant SaaS (licence-compliance risk), and it is set in every scoped constructor instead of once at startup.
  - **Exact Refactoring Plan**:
    1. Use `AsNoTracking()` plus a DTO projection per sheet, filtering `!Deleted` on the child collections explicitly. Stream rows if they are large.
    2. Buy a commercial EPPlus licence (configure the key via options at startup) or switch to an MIT library such as ClosedXML or MiniExcel.
  - **Web Forms Frontend Impact**: None (Internal refactor)

### Api

- [ ] **[API-03]**: Fat controllers: UoW, LINQ and business rules in TenantController, UploadController, SettingController (groups the tracker's open TenantController.ExportData item)
  - **Priority & Layer**: MEDIUM — Api
  - **Files & Lines**: `TenantController.cs` `GetProjectTabs` L42-47 (`ISettingRepo` in the controller), `ExportData` L51-75 (UoW, daily-limit rule, `DateTime.Now`, `BadRequest(string)`); `UploadController.cs` `CanUploadAsync` L142-160 and the UoW queries; `SettingController.cs` `WorkingHours` PUT L65-77 (three separate commands, not atomic), `DefaultDepositAmount`/`TaxPercent` (`decimal.Parse`/`byte.Parse` throw 500 on bad data)
  - **Problem Analysis**: This breaks CLAUDE.md "Controllers are thin: no DbContext/IStudioUnitOfWork, no business rules" and "one mapping point" (`BadRequest("…")` returns a bare string, not a `Result` envelope). The ExportData daily limit is check-then-act: two parallel clicks both export. WorkingHours can partially apply, for example the start time saved and the end time rejected.
  - **Exact Refactoring Plan**:
    1. Add `ExportTenantDataCommand` (returns `Result<FileDto>`, does the limit check and update in one transaction), `GetProjectTabsQuery`, and `SetWorkingHoursCommand` (one save).
    2. Use `TryParse` with defaults in the setting queries.
    3. The controller only maps `Result` to `File(...)` or a `Result` body.
  - **Web Forms Frontend Impact**: `Breaking Change` (minor) — the ExportData error body changes from a plain string to the `Result` JSON. MasPage.Master ignores the body, so it is effectively safe.

- [ ] **[API-04]**: BasicData/ProjectEquipments returns ProjectMaterial items (copy-paste bug)
  - **Priority & Layer**: MEDIUM — Api (BasicDataController)
  - **Files & Lines**: `Studio.Api/Controllers/BasicDataController.cs` L101-107; `Studio.Domain/Enums/Categories.cs` L16
  - **Problem Analysis**: `ProjectEquipments` sets `CategoryId = Categories.ProjectMaterial`, the same as `ProjectMaterials`. The enum has only `ProjectMaterial = 90 //تجهیزات پروژه`, so either the two endpoints are intended duplicates or an equipment category is missing. Needs confirmation with the owner. project-registration.js L2425 caches the result as "equipments".
  - **Exact Refactoring Plan**:
    1. Confirm the intent. If they are duplicates, keep one route and alias the other.
    2. Otherwise add a `ProjectEquipment` category with seed data and a migration, and map the endpoint to it.
  - **Web Forms Frontend Impact**: None if they are aliased; `Breaking Change` (data) if a new category is introduced.

- [ ] **[API-05]**: Upload endpoints have no size limits or content validation
  - **Priority & Layer**: MEDIUM — Api
  - **Files & Lines**: `UploadController.cs` L31-41, L91-98; `Studio.Application/Features/UploadFiles/Commands/UploadFileCommandValidator.cs` L11 (extension check only)
  - **Problem Analysis**: There is no `[RequestSizeLimit]`/`[RequestFormLimits]`, so the server defaults apply (about 28.6 MB on IIS, 30 MB on Kestrel) regardless of tenant capacity. The client-supplied extension is the only check: no magic-byte sniffing and no image re-encoding. The capacity check races with concurrent uploads.
  - **Exact Refactoring Plan**:
    1. Add `[RequestSizeLimit(N)]` from options.
    2. Validate `file.Length > 0`, the content type and the magic bytes in the validator.
    3. Reserve capacity atomically (see API-02).
  - **Web Forms Frontend Impact**: `Breaking Change` (edge) — oversized files get 413.

### Build & Tests

- [ ] **[BUILD-01]**: Build-warning regression (0 → 80) and no warnings-as-errors gate
  - **Priority & Layer**: [MEDIUM] — Solution / Build
  - **Files & Lines**: `Studio.Application/Features/Authentication/Commands/GenerateCaptcha/GenerateCaptchaCommandHandler.cs` (44 warnings: CA1416 + CS8602); `Studio.Infrastructure/BackgroundServices/MinutelySmsSenderWorker.cs` (16), `BirthdaySmsSenderWorker.cs` (10), `Studio.Infrastructure/Services/Sms/KavenegarSmsSender.cs` (16); Zarinpal/Novin request/response DTOs + `ZarinpalOptions`/`NovinOptions` (CS8618); `DeleteProjectFileCommandHandler.cs` (CS0162 unreachable code); handlers with unread primary-ctor params (CS9113: `uow`, `currentUserService`, `activityLogger`); `Migrations/20260519050730_mig` (CS8981 lowercase type name).
  - **Problem Analysis**: The tracker's final state was "0 warnings / 0 errors"; the current build reports 80. CS8602 are real potential `NullReferenceException`s in background workers (a crash there stops SMS sending — see INFRA findings); CS0162 hides dead logic in a delete handler; CS9113 shows injected-but-unused dependencies (drift). Without `TreatWarningsAsErrors` the regression went unnoticed.
  - **Exact Refactoring Plan**:
    1. Fix each CS8602 with explicit null checks / early `continue` in the workers and Kavenegar sender.
    2. Mark gateway DTO properties `required` or initialize to `string.Empty`/`null!` intentionally; mark options properties `[Required]` (already validated on start).
    3. Remove the unreachable block in `DeleteProjectFileCommandHandler` after checking intent; remove unread ctor parameters.
    4. Add `Directory.Build.props` with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` (exclude `Migrations/` via `<NoWarn>` or `#pragma` in generated files) and enforce in CI.
  - **Web Forms Frontend Impact**: `None` (Internal refactor)

- [ ] **[BUILD-02]**: `Studio.Api` retargeted to `net8.0-windows10.0.17763.0` to silence `System.Drawing.Common` in the Application layer
  - **Priority & Layer**: [MEDIUM] — Application / Build
  - **Files & Lines**: `Studio.Api/Studio.Api.csproj` (commit `f0be4bb` "set target"); `tests/Studio.UnitTests/Studio.UnitTests.csproj` (commit `43d860c`); `Studio.Application/Studio.Application.csproj:22` (`System.Drawing.Common`); `GenerateCaptchaCommandHandler.cs` (uses `Bitmap`, `Graphics`, `Pen`, `Brushes`).
  - **Problem Analysis**: Image rendering is an infrastructure concern placed in Application (CLAUDE.md: Application holds use cases and ports; external/system adapters live in Infrastructure). `System.Drawing.Common` is Windows-only since .NET 6, so the whole API is now pinned to Windows hosting and the test project had to follow. It also leaves stale `bin/…/net8.0` outputs alongside the Windows ones (risk of deploying the wrong folder).
  - **Exact Refactoring Plan**:
    1. Add port `ICaptchaImageRenderer` in `Studio.Application/Common/Interfaces` (`byte[] Render(string code)`).
    2. Implement it in `Studio.Infrastructure/Services/Captcha/` with a cross-platform library (SkiaSharp or SixLabors.ImageSharp.Drawing), registered as Singleton.
    3. Remove `System.Drawing.Common` from Application; make the handler call the port.
    4. Revert `Studio.Api` and the test project to `net8.0`; clean old `bin/` outputs and confirm the deploy workflow publishes the right TFM folder.
  - **Web Forms Frontend Impact**: `None` (Internal refactor) — captcha response shape unchanged.

- [ ] **[TEST-01]**: Opt-in integration tests report "Passed" when not configured, and the business flows with known bugs have no tests
  - **Priority & Layer**: [MEDIUM] — Tests
  - **Files & Lines**: `tests/Studio.UnitTests/Integration/BookingLockIntegrationTests.cs` (`if (string.IsNullOrWhiteSpace(ConnectionString)) return; // not configured → skipped`); whole test project (89 tests: Result mapping, password hasher, tenancy, CORS, schedule availability, SMS template validator).
  - **Problem Analysis**: The early `return` makes an unconfigured integration test show as passed (89/89 green includes them), giving false confidence that the booking lock is verified. There are no handler tests for payment verification (APP-300/301), invoice numbering/discounts, OTP verification, authorization coverage (SEC-01), project update audit columns (PERSIST-03), or checklist scoping (PERSIST-01), all of which have defects in this list.
  - **Exact Refactoring Plan**:
    1. Use `Xunit.SkippableFact` (`Skip.If(string.IsNullOrWhiteSpace(ConnectionString))`) or a custom `[IntegrationFact]` attribute that sets `Skip` when the env var is missing; add `[Trait("Category","Integration")]` and update the CLAUDE.md filter.
    2. Split into `Studio.UnitTests` and `Studio.IntegrationTests` (Testcontainers SQL Server for CI).
    3. Add regression tests with each fix in this list (one test per CRITICAL/HIGH task), starting with payment callback idempotency, OTP attempt limits, and the controller authorization reflection test (SEC-01 step 7).
  - **Web Forms Frontend Impact**: `None` (Internal refactor)

---

## [LOW]

### Security

- [ ] **[SEC-F06]**: The anonymous invoice print link exposes family PII, never expires, and changes on every edit
  - **Priority & Layer**: LOW — Application (Invoices) / Security
  - **Files & Lines**: `Studio.Api/Controllers/InvoiceController.cs` `GetForPrint` `[AllowAnonymous]`; `GetInvoiceForPrintQueryHandler.cs`; `UpdateInvoiceCommandHandler.cs` L111 (`invoice.Guid = Guid.NewGuid()`)
  - **Problem Analysis**: Anyone with the Guid link (sent by SMS) sees parents' names, mobiles, address and phone, with no expiry or rate limit. The Guid is unguessable, so the risk is low. Every edit regenerates the Guid, which breaks links sent earlier (Needs confirmation: whether this is intended as revocation). `Date = Project.ContractDate` (not the invoice date) and `ProjectStartDate` uses the latest `ProjectTime` (`OrderByDescending`). Needs confirmation of the intended semantics.
  - **Exact Refactoring Plan**:
    1. Decide the link policy: keep the Guid stable and add a revocation flag/expiry, or keep rotating it and document that.
    2. Add rate limiting on `GetForPrint`.
    3. Mask mobiles in the print DTO if they are not needed.
    4. Confirm and fix the `Date`/`ProjectStartDate` mapping.
  - **Web Forms Frontend Impact**: None (Internal refactor) unless mobile masking changes the `r.aspx` print view.

### Domain & Shared

- [ ] **[DOM-09]**: `DateTime.Now` and the magic `ModifiedById = 1` inside Domain entities (MAJ-08 instances)
  - **Priority & Layer**: LOW — Domain (tracked by MAJ-08, deferred by owner)
  - **Files & Lines**: `Studio.Domain/Entities/File.cs` `SetUploaded` L23; `Notification.cs` ctor L11 (`SendAt = DateTime.Now`), `SetFailed` L186-187, `SetSuccess` L192-194; `NotificationSchedule.cs` `SetCancel` L34
  - **Problem Analysis**: Domain methods read the system clock directly, so they cannot be tested and stay on local time (MAJ-08). `SetFailed`/`SetSuccess` hard-code `ModifiedById = 1` (the seed admin) instead of `SeedConstants.AdminId`. `ModifyInfoInterceptor` overwrites it when a user is present, so the literal only affects background workers, where it attributes every SMS update to the admin.
  - **Exact Refactoring Plan**:
    1. Add a `DateTime now` parameter to `SetUploaded`, `SetFailed`, `SetSuccess`, `SetCancel` and the `Notification` factories. Callers pass `TimeProvider.GetLocalNow().DateTime` for now (keeping MAJ-08 semantics), and switch to UTC when MAJ-08 lands.
    2. Drop `ModifiedById = 1` and let `ModifyInfoInterceptor` apply the `SeedConstants.AdminId` fallback in one place.
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[DOM-10]**: Duplicate and broken value objects: a global-namespace `IranianMoney` shadows `ValueObjects.IranianMoney`, and `Address` throws in equality
  - **Priority & Layer**: LOW — Domain
  - **Files & Lines**: `Studio.Domain/Common/IranianMoney.cs` (**no namespace declaration**, so it is in the global namespace; `public static IranianMoney Empty` is a mutable field); `Studio.Domain/ValueObjects/IranianMoney.cs` (not a `ValueObject`, allows negative amounts, unreachable by simple name); `Studio.Domain/ValueObjects/Address.cs` (`GetEqualityComponents` throws `NotImplementedException`); `Studio.Domain/Common/ValueObject.cs` `GetHashCode` (`Aggregate` throws on an empty component list)
  - **Problem Analysis**: C# name lookup resolves global-namespace members before file-level `using` imports. Files such as `ProjectTimeBuilder.cs`, `SendNotificationService.cs` and `UrlClickCommandHandler.cs` import `Studio.Domain.ValueObjects` but silently get the global type. The `ValueObjects.IranianMoney` (`CurrencyText`, `CurrencySymbol`) has zero consumers, a trap for the next developer. `Address` is unused, and any `Equals`/`GetHashCode` call on it throws. `IranianMoney.Empty` can be reassigned at runtime.
  - **Exact Refactoring Plan**:
    1. Add `namespace Studio.Domain.ValueObjects;` to `Common/IranianMoney.cs` and move the file to `ValueObjects/`. Merge `CurrencyText`/`CurrencySymbol` into it and delete the second class. Add the `using` where needed. EF `ComplexProperty` mappings are unaffected (CLR type name only).
    2. Make `Empty` `static readonly`.
    3. Delete `Address.cs`, or implement its components.
    4. Change `ValueObject.GetHashCode` to `HashCode` accumulation (`var h = new HashCode(); foreach … h.Add(x); return h.ToHashCode();`).
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[DOM-11]**: Dead and inconsistent Domain code
  - **Priority & Layer**: LOW — Domain
  - **Files & Lines**: `Studio.Domain/Enums/ScheduleSteps.cs` (fully commented out); `Enums/ProjectSubmitStatus.cs`, `Enums/NotificationModes.cs`, `Exceptions/UnSupportedPostalCodeException.cs` (no references); `Specifications/FamilySpecifications.cs` `IsIndepted` (unused, and its formula `Σ invoice final price − Σ BesPrice` double-counts discounts that are also posted as `InvoiceDiscount` transactions, unlike the ledger rule `Σ(BedPrice − BesPrice)` used by every handler); `Entities/Notification.cs` `Clone()` (only referenced from commented-out code; copies `Id`, omits `Mobile`/`TemplateId`); `NotifyHelper/Notification.cs` `CloneTemplate` (omits `SendHoursToEvent` and `Priority`. Needs confirmation whether cloned step/cancel templates should inherit them)
  - **Problem Analysis**: Dead code misleads readers. The specification is the only Domain-level debt rule, and it is wrong. MIN-01 covered other dead spots, but not these.
  - **Exact Refactoring Plan**:
    1. Delete `ScheduleSteps.cs`, `ProjectSubmitStatus.cs`, `NotificationModes.cs`, `UnSupportedPostalCodeException.cs` and `Notification.Clone()`.
    2. Replace `IsIndepted` with the `FamilySpecifications.Debt` ledger expression from DOM-03.
    3. After confirming with the owner, copy `SendHoursToEvent`/`Priority` in `CloneTemplate`.
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[DOM-12]**: `Roles` enum is marked `[Flags]` but has sequential values
  - **Priority & Layer**: LOW — Domain
  - **Files & Lines**: `Studio.Domain/Enums/Roles.cs`; `Studio.Application/Features/Roles/Commands/AssignRole/AssignRoleCommandHandler.cs` L17 (`Enum.Parse(typeof(Roles), x)` on client strings)
  - **Problem Analysis**: Values 1..11 are not powers of two, so `Admin | DesignSupervisor == Designer (3)`. With `[Flags]`, `Enum.Parse("Admin, DesignSupervisor")` succeeds and yields `Designer`. Undefined numeric strings parse too, and invalid names throw `ArgumentException` (500). No code uses flag semantics (only `==`).
  - **Exact Refactoring Plan**:
    1. Remove `[Flags]` (the values are persisted as `RoleId` bytes, so no migration is needed).
    2. In `AssignRoleCommandValidator`, require `Enum.TryParse<Roles>(x, out var r) && Enum.IsDefined(r) && r != Roles.Unknown`.
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[DOM-13]**: Duplicated template placeholder and key constants
  - **Priority & Layer**: LOW — Domain
  - **Files & Lines**: `Studio.Domain/Enums/NotificationTemplateKeyWords.cs` duplicates `NotifyHelper/Constants.Keys` (`{{عنوان خانواده}}`, `{{نام بانو}}`, `{{نام مرد}}`, `{{نام پرسنل}}`, schedule date/time); `Enums/NotificationTemplateKeys.InvoiceUrl = "InvoiceUrl"` duplicates `NotifyHelper/InvoiceUrl.InvoiceUrlKey`; `{{مرحله جاری}}`/`{{مرحله قبل}}` are re-declared in `AlbumStepChange`, `DesignerStepChange` and `EditorStepChange` (three nearly identical classes); a static-class container sits in the `Enums` namespace
  - **Problem Analysis**: The same placeholders are declared in several places. Changing one silently breaks rendering for templates that use the other.
  - **Exact Refactoring Plan**:
    1. Keep a single `NotificationPlaceholders` class (Domain/Notifications) and make the others alias it (`const string X = NotificationPlaceholders.X`), or delete them.
    2. Collapse the three StepChange classes into one `StepChangeTemplate` parameterised by category.
    3. Move `NotificationTemplateKeys`/`KeyWords` out of the `Enums` namespace.
  - **Web Forms Frontend Impact**: None (Internal refactor). The placeholder strings themselves must not change.

- [ ] **[DOM-14]**: `Nullable` is disabled in Domain, with inconsistent nullability annotations
  - **Priority & Layer**: LOW — Domain (tracker "Open gaps")
  - **Files & Lines**: `Studio.Domain/Studio.Domain.csproj` (`<Nullable>disable</Nullable>`; Shared has it enabled); `Entities/OnlinePayment.cs` L36 `= default!` and L43 `string? VerifiedRefId` (CS8632 under a disabled context); `ShiftSchedules/StudioWorkShift.cs` / `StudioWorkShiftStaff.cs` `= null!`; required navigations such as `CreateableEntity.CreatedBy` are unannotated
  - **Problem Analysis**: Mixed annotations give no protection and produce warnings. Required strings (`Notification.Mobile`, `Setting.Key`) are not distinguishable from optional ones.
  - **Exact Refactoring Plan**:
    1. Add `<Nullable>enable</Nullable>` with `<WarningsAsErrors>` off at first, and annotate file by file (start with `Common/`, `ValueObjects/`, `OnlinePayment`).
    2. Use `= null!` only on EF navigations, and use `required` or constructors for mandatory scalars.
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[SHR-02]**: Shared holds gateway DTOs and tenant rules that belong to Application
  - **Priority & Layer**: LOW — Shared
  - **Files & Lines**: `Studio.Shared/PG/PGResponseData.cs`, `PGVerifyResponseData.cs` (payment-gateway port models used by `Application/Common/Interfaces/IPaymentGateway.cs` and the Infrastructure gateways; commented-out `[JsonProperty]` leftovers; `PGVerifyResponseData.DateTime` is a `string` property named like the type); `Studio.Shared/Tenancy/TenantContext.cs` (mutable bag with business logic `IsDemo`, see SEC-D04); `Studio.Shared/Constants/ProjectTabs.cs` (JSON sample in a comment)
  - **Problem Analysis**: CLAUDE.md: Shared is for "cross-cutting primitives … no logic with side effects". Gateway contract models are Application port types (`Application/Common/Models/Payments` already exists, with `PGVerifyRequest`). Keeping them in Shared spreads one contract over two projects.
  - **Exact Refactoring Plan**:
    1. Move `PGResponseModel`/`PGResponseData`/`PGVerifyResponseData` to `Studio.Application/Common/Models/Payments` and delete the `[JsonProperty]` comments. Rename `DateTime` to `PaidAt`.
    2. Make `TenantContext` an immutable `record` (init-only), set once by the tenant resolver.
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[SHR-03]**: Fragile Shared extension methods
  - **Priority & Layer**: LOW — Shared
  - **Files & Lines**: `Studio.Shared/Extentions/DateTimeExtentions.cs` `ToTime(TimeSpan)` L27-30 (`ToString().Substring(0,5)` returns wrong output for durations ≥ 1 day, e.g. `"1.02:"`, and for negative spans), `ToTimeString` L46-63 (try/catch around integer math; unused `ex`); `NumberExtentions.ToPersianNumber` L37-53 (try/catch used as a null check); `EnumExtensions.GetDisplayName` L7-13 (`GetField` returns null for undefined values such as `(LogTypes)99`, which causes a `NullReferenceException`)
  - **Problem Analysis**: Control-flow try/catch hides bugs, and the enum helper crashes on values read from the DB that are not defined in code.
  - **Exact Refactoring Plan**:
    1. `ToTime`: `time.ToString(@"hh\:mm")` (and decide what to show for ≥ 24h).
    2. Remove the try/catch blocks and use explicit null checks.
    3. `GetDisplayName`: `field?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString()`.
    4. Add unit tests for each case.
  - **Web Forms Frontend Impact**: None (Internal refactor). Output for normal inputs is unchanged.

### Application — Core, Auth, Users, Roles, Tenants

- [ ] **[APP-010]**: MAJ-08 instances in scope: `DateTime.Now` in new auth/audit logic
  - **Priority & Layer**: LOW — Application — tracker MAJ-08 (deferred by owner)
  - **Files & Lines**: `GenerateCaptchaCommandHandler.cs` (2), `SendCustomerOTPCommandHandler.cs` (3), `ValidateCaptchaCommandHandler.cs` (2), `VerifyOTPCommandHandler.cs` (2), `CreateTenantCommandHandler.cs` (1), `TenantCreatedSeedData.cs` (1), `Services/Logging/ProjectActivityLogger.cs` (1).
  - **Problem Analysis**: CLAUDE.md: use `DateTime.UtcNow` for new time logic. The captcha, OTP and rate-limit expiry values are written and compared by the same code, so they can move to UTC without the data migration MAJ-08 is waiting on. Local time also breaks the 120 s and 2 h windows across DST changes.
  - **Exact Refactoring Plan**:
    1. Inject `TimeProvider` and use `GetUtcNow()` for `AuthKey`, `OTPRateLimit` and OTP expiry. These rows expire within minutes or hours, so no migration is needed.
    2. Leave `CreationTime` columns on the MAJ-08 plan.
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[APP-011]**: Minor read inefficiencies and filters in user/permission queries
  - **Priority & Layer**: LOW — Application
  - **Files & Lines**: `Features/Permissions/Queries/GetMenus/GetMenusQueryHandler.cs` (loads full tracked `Page` entities, maps in memory); `Include` that the projection ignores in `GetAllUsersQueryHandler`, `GetAllUsersWithRoleQueryHandler`, `GetUserQueryHandler`, `GetAllRolesQueryHandler`; `GetAllUsersWithRoleQueryHandler` (lists inactive user-roles and users); `GetUserQueryHandler` (`IsAdmin` ignores `UserRole.Active`).
  - **Problem Analysis**: CLAUDE.md: reads use `AsNoTracking()` plus `Select` projection. The lists are small, so the impact is low. A deactivated admin role still shows `IsAdmin = true`.
  - **Exact Refactoring Plan**:
    1. Project `GetMenus` server-side with `AsNoTracking()`.
    2. Remove the dead `Include` calls.
    3. Add `x.Active && x.User.Active` to `GetAllUsersWithRole` and `y.Active` to `IsAdmin`.
  - **Web Forms Frontend Impact**: None (Internal refactor) — `Personnel.aspx` stops listing deactivated role assignments (intended).

- [ ] **[APP-012]**: Tenant list returns every tenant's API key in plain text
  - **Priority & Layer**: LOW — Application (Tenants)
  - **Files & Lines**: `Features/Tenants/Queries/GetTenants/GetTenantsHandler.cs` line 30; `TenantDto.ApiKey`.
  - **Problem Analysis**: The endpoint is SystemAdmin-only, but listing every tenant's `x-api-key` credential in bulk widens the damage from one leaked SystemAdmin token or one XSS (see SEC-NEW-01).
  - **Exact Refactoring Plan**:
    1. Return a masked key (last 4 characters) in the list.
    2. Add a separate, audited `RevealTenantApiKey`/`RotateTenantApiKey` command.
  - **Web Forms Frontend Impact**: `Breaking Change` — the SystemAdmin tenant list page shows a masked key, if it displays the key.

- [ ] **[APP-013]**: `UploadFileCommandHandler` saves twice without cleanup, leaving orphan `File` rows
  - **Priority & Layer**: LOW — Application (UploadFiles)
  - **Files & Lines**: `Features/UploadFiles/Commands/UploadFileCommandHandler.cs` lines 19-31.
  - **Problem Analysis**: The `File` row is committed before the FTP upload. When the upload fails, the row stays with `Uploaded = false` and nothing removes it. The client-supplied `FileName` is stored without checks.
  - **Exact Refactoring Plan**:
    1. Upload first and insert once, or keep the pending row and add a cleanup job for stale `Uploaded = false` rows.
    2. Validate the `FileName` length and extension, and enforce a maximum file size.
  - **Web Forms Frontend Impact**: None (Internal refactor).

- [ ] **[APP-014]**: Dead code, hidden static state and naming problems in the core Application folders
  - **Priority & Layer**: LOW — Application (core)
  - **Files & Lines**: `Helpers/UploadFileHelper.cs` (a `private static Dictionary` that is not `readonly`; the keys `.IVF/.AAC/.ADT/.ADTS` can never match because the extension is lower-cased; broad `try/catch`); `Notifications/Templates/CancelScheduleTemplate.cs` (its private `Render` duplicates `NotificationTemplateRenderer` and throws an NRE on null text); `BirthdayTemplate`/`CancelScheduleTemplate.Placeholders` (new array on every get); `Common/Result.cs` (`Result(string)` silently creates a failure; public setters let handlers hand-craft results, e.g. in `SendCustomerOTP`; the `Failed<T>(defaultValue)` parameter is unused); `Common/Interfaces/INotificationAdapter.cs` declares `ISmsSender`; `Features/Settings/Queries/GetSetting/GetSettingQuery.cs` uses the namespace `Features.Products.Queries.GetSetting`; `GetAllUsersWithRoleDto.cs` declares a record `Role` that shadows the entity; `GetPermissions/HasPermission.cs` contains `PermissionsDto`; commented-out code in `AssignRoleCommandValidator` and `CreateUserCommandHandler`.
  - **Problem Analysis**: These are maintainability problems, plus the hidden static state that CLAUDE.md warns against. The extension-case bug is harmless today because only `Picture` is accepted, but it is misleading.
  - **Exact Refactoring Plan**:
    1. Use a `static readonly FrozenDictionary` with `StringComparer.OrdinalIgnoreCase` and `TryGetValue`, and drop the `try/catch`.
    2. Make `CancelScheduleTemplate` reuse `INotificationTemplateRenderer`, and cache `Placeholders`.
    3. Make the `Result` setters `init`/private, remove `Result(string)`, and add `Result<T>.Ok(T, string)`.
    4. Rename the files, namespaces and DTOs to match their types. Delete the commented-out code.
  - **Web Forms Frontend Impact**: None (Internal refactor) — JSON property names stay the same.

### Application — Projects & Project Statuses

- [ ] **[APP-117]**: `DateTime.Now` in the Projects scope (MAJ-08, grouped) and missing CancellationToken
  - **Priority & Layer**: LOW — Application
  - **Files & Lines**: `CheckListDoneCommandHandler` line 19; `SaveCustomerReactionsCommandHandler` lines 52, 55; `Events/CreateOrUpdateProjectEvent.cs` line 15; `Events/FailedProjectEvent.cs` line 14; `CreateOrUpdateProjectEventHandler` lines 83, 118; `ProjectRulesAcceptanceCreateCommandHandler` line 33. `GetProjectQueryHandler` line 296 `SumAsync` without `ct`.
  - **Problem Analysis**: These instances belong to the deferred tracker item MAJ-08 (DateTime.Now → UTC). CLAUDE.md says to use `DateTime.UtcNow` for new time logic, and to always propagate the `CancellationToken`.
  - **Exact Refactoring Plan**:
    1. When MAJ-08 is executed, inject `TimeProvider` and replace these call sites. The `ShortUrl.ExpiresAt` comparison must match how `ShortUrlRepo` stores the value.
    2. Pass `ct` to `SumAsync` now.
  - **Web Forms Frontend Impact**: None.

- [ ] **[APP-118]**: Dead or commented code, unused dependencies, redundant calls and naming drift (MIN-01 regression in this scope)
  - **Priority & Layer**: LOW — Application (maintainability)
  - **Files & Lines**: `UpdateProjectCommandHandler.cs` lines 190-195 and 249-497 (about 250 commented lines, including `LogUpdateProject`/`MergeChildren`). Its `IProjectActivityLogger` is injected but unused, so project edits are **not** written to the activity log any more, while status changes are. `Commands/Shared/ProjectUpsertValidator.cs.bak` plus the commented `CheckContract`/`ValidateFilesWorker`. Commented blocks in `GetCustomerProjectsQueryHandler`, `GetLastProjectCodeQueryHandler`, `GetProjectQueryHandler`, `GetFilesQueryHandler`, `GetProjectVM`. Redundant `Update()` on tracked entities in `CheckListDone`, `FailedProject`, `UpdateProjectStatus`. `FailedProject` runs an extra query for `familyTitle` (it could be loaded with the project). File name typo `FailedProjectComnandHandler.cs`, variable `ptojectTypesHasAccess`. `CreateProjectCommandHandler` uses `SingleOrDefaultAsync` for the duplicate-code check (`AnyAsync` is enough). `ProjectConfig` declares the same unique index twice (lines 14 and 32). Unprofessional user message "درخوست عیجیبیست!!!".
  - **Problem Analysis**: The tracker marks MIN-01 (dead code) as Done, but this scope still has large commented blocks and a `.bak` file. Missing edit logging is an audit-trail gap.
  - **Exact Refactoring Plan**:
    1. Delete the commented blocks and the `.bak` file.
    2. Restore edit logging with a small diff builder (title, code, types, force, family), or remove the dependency.
    3. Rename the file and variables. Use `AnyAsync`. Remove the duplicate `HasIndex` (verify that the model snapshot does not change).
    4. Remove redundant `Update()` calls.
  - **Web Forms Frontend Impact**: None.

### Application — Schedules, Shifts, Holidays, Families

- [ ] **[APP-211]**: Grouped open-item instances (MAJ-08 / MAJ-01 / MIN-01) and minor issues in scope
  - **Priority & Layer**: LOW — Application
  - **Files & Lines**: `DateTime.Now`/`DateTime.Today` in `CancelScheduleCommandHandler`, `CancelScheduleDepositNotifCommandHandler`, `CreateApointmentHandler` (L167-168), `GetAllSchedulesQueryHandler`, `GetScheduleDepositStateQueryHandler`, `CancelScheduleEvent`, `CreateScheduleEvent`, `FamilyRegisterEvent`, `GetFamilyEventsQueryHandler` (MAJ-08); `CreateSchedule`/`UpdateSchedule` direct `StudioWorkDays`/`ProjectTimes`/`Settings` DbSet use (MAJ-01; also duplicated ProjectTime staff-sync block ×3 → extract helper); dead `Families/Commands/CreateNotifyPayUrlForFamily` (no controller; builds `pay?k=0` via `{0}` in interpolation, discards text, sync `.Single()` without ct); folder `GetDayNotBookedSlots` contains `GetAppointments*` types returning booked slots (misnamed); `GetAppointments` returns slots across all halls with no hall filter; lock timeout throws `TimeoutException` (→ 500, message contains tenant id/date) instead of a 409/503 `Result`; `(long)transaction.Amount` truncation in deposit state; `Result.Failed` used for not-found in Cancel/Delete/Holiday/Family handlers instead of `Result.NotFound`.
  - **Problem Analysis**: Known open tracker items plus small correctness/naming issues; individually low impact.
  - **Exact Refactoring Plan**: 1. Track `DateTime.Now` instances under MAJ-08. 2. Introduce `IScheduleRepository` / work-day reader under MAJ-01 and a `ProjectTimeStaffSync` helper. 3. Delete `CreateNotifyPayUrlForFamily`. 4. Rename folder/types to `GetBookedSlots`, add optional `HallId`. 5. Map lock timeout to `Result.Conflict("busy, retry")`. 6. Use `Result.NotFound` consistently.
  - **Web Forms Frontend Impact**: None (Internal refactor).

### Application — Invoices, Transactions, Costs, Products, Project Workers

- [ ] **[APP-316]**: Small bugs and dead code in finance handlers
  - **Priority & Layer**: LOW — Application
  - **Files & Lines**:
    - `CreateInvoiceCommandHandler.cs` L162-169: `discountDescBuilder` is built but never used, and it appends `DiscountPercent` where `DiscountPrice` was meant.
    - `GetCostQueryHandler.cs` L27: the message is missing `$` (prints `{request.CostId}` literally).
    - `CreateOnlinePaymentCommandHandler.cs` L117-140 / `CustomerCreateOnlinePaymentCommandHandler.cs` L114-138: the description is built but `op.Description` is never set, so `Transaction.Description` and the result DTO description are null. The gateway setting is read twice (L73 + L142 / L62 + L140). Large commented-out blocks remain (L117-137, `OnlinePaymentSetResult` L52-55, L116-119, L218).
    - `DeleteProjectFileCommandHandler.cs`: an endpoint stub that always returns "not implemented" (routed from `ProjectController.DeleteWorkerFile`).
    - `ChangeProjectWorkerStepCommandHandler.cs` L307: `if` where `else if` was meant, plus commented-out assignments.
    - `GetAllProjectsWithDetailForDesignerViewModel.cs`: commented-out members, unused `CreationDateTime`.
  - **Problem Analysis**: Wrong or missing text in payment records and messages, dead paths, and noise. MIN-01 is marked Done, so these are new instances.
  - **Exact Refactoring Plan**:
    1. Delete the unused builder and fix the Create discount description to show `DiscountPrice`.
    2. Add the missing `$`.
    3. Assign `op.Description = sbDesc.ToString()` and read the gateway setting once.
    4. Implement or remove the `DeleteWorkerFile` route; note it in the tracker if the route is removed.
    5. Remove the commented code.
  - **Web Forms Frontend Impact**: None (Internal refactor), except `ProjectController.DeleteWorkerFile` if removed.

- [ ] **[APP-317]**: Ignored `Include`s, a tracked read, and over-fetching in queries
  - **Priority & Layer**: LOW — Application
  - **Files & Lines**: `GetProductQueryHandler.cs` L9-31 (tracked entity + `Include`, then mapped by hand); `GetProductsQueryHandler.cs` L28, `GetPaymentsQueryHandler.cs` L20-22, `GetInvoiceForPrintQueryHandler.cs` L10-13, `CustomerCreateOnlinePaymentCommandHandler.cs` L25, `CreatePaymentCommandHandler.cs` L88 (`Include` before `Select` is ignored); `GetWorkerStepsQueryHandler.cs` L85-88 (`|| isAdmin` loads every DataPermission row for admins and then ignores them); `GetInvoicesQueryHandler.cs` L53-54 (family balance subquery computed twice per row); `GetLastPriorityQueryHandler.cs` (two queries); `GetAllInvoiceChangesQueryHandler.cs` L22-28 (no `OrderBy`)
  - **Problem Analysis**: CLAUDE.md "Reads: AsNoTracking() + explicit Select projection". These are minor inefficiencies plus an unordered change log.
  - **Exact Refactoring Plan**:
    1. Project `GetProduct` directly to the DTO.
    2. Remove the ignored `Include`s.
    3. Skip the DataPermission query for admins.
    4. Compute `DebitPrice` once and format `FinanStatus` in memory.
    5. `MaxAsync(x => (int?)x.Priority) ?? 0`.
    6. `OrderBy(CreationTime)` for invoice changes.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[APP-318]**: `DateTime.Now` in finance and worker handlers (instances of tracker MAJ-08, deferred)
  - **Priority & Layer**: LOW — Application
  - **Files & Lines**: `CreateInvoiceCommandHandler.cs` L136; `UpdateInvoiceCommandHandler.cs` L156; `CreateOrUpdateInvoiceEvent.cs` L24; `CreateTransactionEvent.cs` L26; `CreateOnlinePaymentCommandHandler.cs` L36; `OnlinePaymentSetResultCommandHandler.cs` L58, L81; `ChangeProjectWorkerStepCommandHandler.cs` L320; `WorkerCheckListDoneCommandHandler.cs` L31; `GetAllProjectsWithDetailForDesignerQueryHandler.cs` L133
  - **Problem Analysis**: CLAUDE.md "Use DateTime.UtcNow for new audit/time logic". These are deferred by the owner under MAJ-08 and are listed here for the migration sweep.
  - **Exact Refactoring Plan**:
    1. Inject `TimeProvider` and use it when MAJ-08 is executed.
    2. Keep Shamsi display conversions at the edges.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[APP-319]**: Handlers call other handlers through `ISender` and use raw `DbSet` access (instances of tracker MAJ-01)
  - **Priority & Layer**: LOW — Application
  - **Files & Lines**: `CreateInvoiceCommandHandler.cs` L182 / `UpdateInvoiceCommandHandler.cs` L164 (`mediator.Send(GetSettingQuery)`; that query lives in the `Settings` folder under namespace `...Products.Queries.GetSetting`); `ChangeProjectWorkerStepCommandHandler.cs` L39 / `WorkerCheckListDoneCommandHandler.cs` L50 (`mediator.Send(GetWorkerStepsQuery)`); all handlers in scope use `uow.<DbSet>` directly
  - **Problem Analysis**: Nesting mediator calls re-runs the pipeline and hides dependencies. The misplaced namespace is confusing. The `DbSet` exposure is MAJ-01 (open).
  - **Exact Refactoring Plan**:
    1. Inject a typed `ITenantSettings` port and a `WorkerStepsProvider` service instead of `ISender`.
    2. Move the `GetSetting` namespace to `Features.Settings`.
    3. When MAJ-01 reaches Invoices/Transactions, add `IInvoiceRepository`/`ILedgerRepository`.
  - **Web Forms Frontend Impact**: None (Internal refactor)

### Application — Notifications, Templates, ShortUrl, Tags, Tracks, BasicInfo, Dashboard

- [ ] **[APP-414]**: `DateTime.Now` and `DateTime.Today` in notification, short-URL and track logic, and the SMS quiet-hours window depends on the server's time zone (MAJ-08)
  - **Priority & Layer**: LOW — Application (open item MAJ-08, deferred by owner)
  - **Files & Lines**: `Notification/NotificationConfig.cs:7` (used by `MinutelySmsSenderWorker:45`, `BirthdaySmsSenderWorker:48`); `CreatePaymentNotificationHandler.cs:159`; `GetNotificationsQueryHandler.cs:85`; `UrlClickCommandHandler.cs:37,64`; `FinishedTrackCommandHandler.cs:33`; `GetMyFollowupsForCurrentUserQueryHandler.cs:13`; `ShortUrlRepo.GenerateUrlAsync` (`DateTime.Now.AddMonths(6)`)
  - **Problem Analysis**: These are instances of MAJ-08. A separate issue is that quiet hours (`Hour > 8 && < 22`) are evaluated in server-local time, so on a UTC host SMS would go out from 12:30 to 01:30 Tehran time. Needs confirmation: the production server's time zone. The handler's deposit-URL check (`ExpiresAt == null || > now`) also disagrees with the worker's (`ExpiresAt != null && > now`).
  - **Exact Refactoring Plan**:
    1. Inject `TimeProvider` and evaluate quiet hours and date-only rules in "Iran Standard Time" (or a tenant setting).
    2. Fold the remaining uses into the MAJ-08 plan.
    3. Align the two `ExpiresAt` predicates.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[APP-415]**: Small performance issues in dashboard and template queries
  - **Priority & Layer**: LOW — Application (Dashboard, NotificationTemplates)
  - **Files & Lines**: `Dashboard/Queries/GetLocationsWithCounts/GetLocationsWithCountsQuery.cs:33-37` (correlated `uow.Schedules.Count` per location, which is one SQL statement, not N+1); `GetDayCounts/GetDayCountsQuery.cs:41` (Shamsi conversion of every off day for each date); `NotificationTemplates/Queries/GetTemplates/GetTemplatesQueryHandler.cs:37` (paging over `OrderBy(Priority)` only); `GetAllTemplatesQueryHandler.cs:13` (`request.Keys == null ||` inside the SQL)
  - **Problem Analysis**: These are minor inefficiencies, plus non-deterministic paging when priorities tie.
  - **Exact Refactoring Plan**:
    1. Group schedules by `Hall.ParentId` once, or add an index on `Schedule(TenantId, Date, HallId) INCLUDE(IsCanceled)`.
    2. Build a `HashSet<string>` of the Shamsi off dates.
    3. Add `.ThenBy(x => x.Id)` to the paged ordering. Branch on `Keys` before building the query.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[APP-416]**: Style drift and dead code across the scope
  - **Priority & Layer**: LOW — Application
  - **Files & Lines**: `Dashboard/Queries/*` (DTO, query and handler in one file; `GetScheduleFamilyInfoQuery.cs` declares namespace `…GetLocationsWithCounts` and class `GetScheduleFamilyInfoDtoHandler`); BasicInfo namespaces `Features.Items.*` under the `BasicInfo/` folder (and `GetAllItemsDetailed/GetAllItemsQuery.cs` holds `GetAllItemsDetailedQuery`); Tracks records with lower-case, typo'd parameters (`td_Desc`, `reson`, string `familyId`/`caseType`) and `GetTrackGridQuery` using `page/perPage` instead of `PaginatedRequestBase`; commented-out code and `//TODO:row(5)` (`GetAllTemplatesQueryHandler:12`, `GetTemplatesQueryHandler:11`, `DeleteItemCommandHandler:18-21`, `CreatePaymentNotificationHandler:109-110`, `UrlClickCommandHandler:153`); `GetNotificationsDto.Title` never set, and `Status` uses magic `-1/1/2/3` with UI text inside the DTO; validators inject `IStringLocalizer` but hard-code strings; `CreateNotificationCommandHandler` returns `Result<List<Result>>` from `IRequest<Result>`; `GetTemplateQuery.TemplateKey` is `string?` with Nullable disabled
  - **Problem Analysis**: The handlers do not follow one consistent shape (CLAUDE.md feature-folder layout). That makes code harder to discover and causes naming collisions.
  - **Exact Refactoring Plan**:
    1. Split the Dashboard files and fix the namespaces to match the folders.
    2. Delete the commented code and resolve or remove `TODO:row(5)`.
    3. Introduce a `NotificationStatus` enum, and fill or remove `Title`.
    4. Rename the Tracks parameters only together with `[JsonPropertyName("td_Desc")]` and similar attributes. Otherwise leave them as they are.
  - **Web Forms Frontend Impact**: None (Internal refactor) as long as JSON names are preserved. Renaming the Tracks parameters or `page/perPage` without `JsonPropertyName` would be a Breaking Change for `Follow.aspx` and `tracking-modals.js`.

### Persistence

- [ ] **[PERSIST-15]**: Decimal precision is inconsistent or unconfigured for money, and some searched or keyed columns are `nvarchar(max)`
  - **Priority & Layer**: LOW — Persistence (Configuration)
  - **Files & Lines**:
    - `ProductConfig` L19-23 `decimal(18,0)`, `TransactionConfig` L14-20 `decimal(18,0)`, versus `InvoiceDetailConfig`, `CostConfig` and `OnlinePaymentConfig` `decimal(18,2)`.
    - Unconfigured, so they fall to the EF default `decimal(18,2)` with a model warning: `Invoice.SumPrice/SumDiscount/TaxPrice/DiscountPercent/DiscountPrice`, `Schedule.Cost`, `Notification.Cost`, `OnlinePayment.Fee`, `DataPermission.DiscountPercent`.
    - `nvarchar(max)` columns in the snapshot: `OnlinePayment.VerifiedRefId`, `ProjectPhoto.Codes`, `Project.FailedDesc`, `Page.Icon`.
  - **Problem Analysis**: Money moves between columns of different scale. Rial→Toman conversion (`IranianMoney.ToToman`, `/10`) is truncated when stored in `(18,0)` columns. Unbounded strings cannot be indexed, and `VerifiedRefId` is a lookup key (see PERSIST-04).
  - **Exact Refactoring Plan**:
    1. Add a convention in `ConfigureConventions`: `configurationBuilder.Properties<decimal>().HavePrecision(18, 2)`. Explicitly keep `(18,0)` only where intended, and document it.
    2. Set `HasMaxLength` on `VerifiedRefId` (100) and `Codes`. Add one migration.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[PERSIST-16]**: Duplicate unique index on `Project(Code, TenantId)`
  - **Priority & Layer**: LOW — Persistence (Configuration)
  - **Files & Lines**: `Configuration/Projects/ProjectConfig.cs` L14-16 and L32-34; snapshot L2093-2099 (both indexes exist)
  - **Problem Analysis**: The same filtered unique index is declared twice, once named and once unnamed, so SQL Server maintains two identical indexes. Every Project write pays double, and the duplicate is confusing.
  - **Exact Refactoring Plan**:
    1. Remove the unnamed `HasIndex` at L32-34.
    2. Add a migration that drops `IX_Project_Code_TenantId1`, or whatever EF generated (check the snapshot or DB name).
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[PERSIST-17]**: Dead and mock code ships in the production persistence assembly
  - **Priority & Layer**: LOW — Persistence
  - **Files & Lines**: `Mocks/MockCurrentUserService.cs`, `Mocks/MockTenantService.cs` (public; Admin role / tenant 1); `Interceptors/AuditableEntityInterceptor.cs` (empty, still registered in `ConfigureServices.cs` L46); `Extensions/ModelBuilderExtentions.cs` `RegisterAllEntities` (unused, unused usings); `Scripts/Scripts.cs` (not a migration; a stale copy of `InitScripts` that already diverges: `ChildId/FamilyId UniqueIdentifier` versus the deployed `BIGINT`); commented code in `RoleConfig` L25, `ProjectConfig` L64-68, `CustomerFileReactionConfig` L18-19/L45-48; `Readers/FamilyEventsReader.cs` L25 `using var` (CLAUDE.md requires `await using`)
  - **Problem Analysis**: Public mock services that impersonate an Admin of tenant 1 are one DI registration away from misuse. A diverged SQL copy will mislead whoever edits the stored procedure next. MIN-01 covered other spots, but not these.
  - **Exact Refactoring Plan**:
    1. Make the mocks `internal` and nest them in `StudioDbContextFactory`, or move them to a design-time-only folder.
    2. Delete `AuditableEntityInterceptor` and its registration, `RegisterAllEntities`, `Scripts/Scripts.cs`, and the commented blocks.
    3. Change `FamilyEventsReader` to `await using`.
  - **Web Forms Frontend Impact**: None (Internal refactor)

- [ ] **[PERSIST-18]**: Minor configuration gaps: missing `TenantId` config, missing defaults, unqualified uniqueness
  - **Priority & Layer**: LOW — Persistence (Configuration)
  - **Files & Lines**:
    - `StudioWorkDays/*Configuration.cs`: no `SetCreatableEntityConfig`, so there is no `GETDATE()` default and the CreatedBy FK uses convention Cascade (also PERSIST-09).
    - `StudioWorkDayConfiguration` L13: unique `(HallId, Year, Month, Day)` has no `TenantId`. This is safe only because Hall ids are tenant-owned.
    - `ProjectTimeConfig` L39-41: the unique index contains nullable `Time/LocationId/HallId`, which SQL Server treats as equal NULLs.
    - `OTPRateLimitConfig` and `AuthKeyConfig`: indexes on `MobileNumber` and `Authenticated/ExpirationTime` only, with no index on `TenantId` or `Key`.
    - `ModifyInfoInterceptor` does not stamp `ModifiedById` for non-`BaseEntity` types such as `OTPRateLimit.ModifiedTime`.
  - **Problem Analysis**: These are small inconsistencies that make the model rely on convention and could produce surprising constraint violations. One example: two ProjectTimes on the same date for the same project, both with no time or hall, collide.
  - **Exact Refactoring Plan**:
    1. Apply `SetCreatableEntityConfig` to `StudioWorkDay`.
    2. Review the `ProjectTime` unique index semantics with the owner, and either add `HasFilter("[Deleted]=0 AND [Time] IS NOT NULL")` or drop it.
    3. Change the OTP index to `(TenantId, MobileNumber)`.
  - **Web Forms Frontend Impact**: None (Internal refactor)

### Api

- [ ] **[API-06]**: Hand-written rate-limit rejection body and ad-hoc response shapes
  - **Priority & Layer**: LOW — Api
  - **Files & Lines**: `Extentions/RateLimitingExtensions.cs` L13-17 (`{"error":...}`); `SettingController.cs` (raw `bool`/`decimal`/`string`/`byte` bodies); `ShiftScheduleController.cs` (returns `Result` without `ActionResult<>`); `UseHealthCheck` (plain-text error)
  - **Problem Analysis**: CLAUDE.md says to never hand-write error bodies. Clients see three error shapes: Result, ProblemDetails and `{error}`. The primitive bodies are an existing contract and are documented only.
  - **Exact Refactoring Plan**:
    1. In `OnRejected`, write via `IProblemDetailsService` (429 plus `Retry-After`).
    2. Leave the primitives until a coordinated frontend change.
  - **Web Forms Frontend Impact**: `Breaking Change` (minor) — the 429 body becomes ProblemDetails.

- [ ] **[API-07]**: Route and verb conventions, dead code, stale files
  - **Priority & Layer**: LOW — Api / Infrastructure
  - **Files & Lines**:
    - `TrackController.cs`: all reads are `POST`, with snake_case action names.
    - `AuthenticationController` (`commnand` typo).
    - `HealthCheckController` duplicates `/live`.
    - `Studio.Api.http` targets `/weatherforecast`.
    - Dead commented code: `PG/NovinArian/OldNovin.cs`, `PG/ZarrinpalPG/OldZarrinpal.cs` (which contain `new HttpClient()`), `BackgroundServices/Scheduling/BirthdayScheduler.cs`, `Tenancy/TenantResolver.cs` L50-60.
    - `Infrastructure/ConfigureServices.cs` L25-30: bare `AddHttpClient()`, and `AddMediatR` over an assembly with no handlers.
    - `KavenegarSmsSender` uses Serilog `ILogger` instead of `ILogger<T>`.
    - `TenantResolver` L25-36: the substring `"localhost"` match also accepts `localhost.evil.com`. A tenant row is still required, but the check is fragile.
    - `ShortUrlFactory` (file `PaymentUrlFactory.cs`) NREs without a request tenant and builds relative URLs when `Domain` is empty.
  - **Problem Analysis**: These are maintainability and consistency issues. Only the localhost match has a (minor) correctness edge.
  - **Exact Refactoring Plan**:
    1. Delete the dead files and blocks.
    2. Add GET aliases for the Track reads.
    3. Fix the `.http` file.
    4. Remove the redundant registrations.
    5. Use an exact `Uri.Host == "localhost"` check.
    6. Rename the file and guard against an empty `Domain`.
  - **Web Forms Frontend Impact**: None (Internal refactor)

---

## Appendix A — Duplicate reports merged

| Reported as | Merged into |
|---|---|
| APP-305 | PERSIST-02 |
| INFRA-04 | APP-301 |
| PERSIST-01 | SEC-D02 |
| PERSIST-04 | APP-301 |
| PERSIST-10 | DOM-01 |
| SEC-A01 | SEC-01 |
| SEC-A09 | SEC-D04 |
| SEC-D01 | SEC-DB01 |
| SEC-I01 | SEC-A02 |
| SEC-I02 | SEC-A03 |
| SEC-N01 | SEC-01 |
| SEC-N02 | SEC-DB01 |
| SEC-N03 | SEC-01 |
| SEC-N04 | SEC-I03 |
| SEC-P01 | SEC-01 |

## Appendix B — Audit coverage

Every `.cs` file outside `bin/`, `obj/` and `Migrations/` was read (the EF model snapshot was consulted for indexes, precision and cascades). Scope per area:

- `00-lead`: scope: cross-cutting (authorization matrix across all controllers, build/warnings, test project, target framework); verified by lead
- `01-domain-shared`: scope: Studio.Domain/**/*.cs + Studio.Shared/**/*.cs (excl. bin/obj) ; files read: 127 (Domain 110, Shared 17) + out-of-scope references followed for verification (QueryFilters, TenantIntegrityInterceptor, ModifyInfo/CreationInfo/SoftDelete interceptors, StudioUnitOfWork, SettingRepo, Setting/OnlinePayment configs, and the handlers cited below)
- `02-app-core-auth`: scope: Studio.Application (all non-Features: Common, Constants, Dtos, Helpers, Mappers, Notifications, Services, Specifications, DomainEventDispatcher, ConfigureServices, GlobalUsing, SharedResource) + Features/{Authentication,Users,Roles,Permissions,DataPermission,Settings,Tenants,UploadFiles} ; files read: 128 (49 core + 79 feature)
- `03-app-projects`: scope: Studio.Application/Features/Projects, Features/ProjectStatuses, Features/ProjectRulesAcceptance (+ callers in Studio.Api/Controllers/ProjectController.cs, ProjectRulesController.cs, ProjectStatusController.cs) ; files read: 79 (.cs) + 1 (.cs.bak)
- `04-app-schedules-families`: scope: Studio.Application/Features/{Schedules,ShiftSchedules,Holidays,Families} ; files read: 83
- `05-app-finance-workers`: scope: Studio.Application/Features/{Invoices,InvoiceChanges,Transactions,Costs,Products,ProjectWorker}/ ; files read: 99 (plus refs: PaymentGatewayController, InvoiceController, PayController, ProjectWorkerController, ZarinpalPaymentGateway, NovinPaymentGateway.VerifyAsync, OnlinePayment, Invoice, InvoiceNumberInterceptor, InvoiceConfig, TransactionConfig, model snapshot, Application ConfigureServices)
- `06-app-notify-misc`: scope: Studio.Application/Features/{Notification,NotificationSchedules,NotificationTemplates,ShortUrl,Tags,Tracks,BasicInfo,Dashboard}/ (+ followed: SendNotificationService, KavenegarSmsSender, ShortUrlRepo, MinutelySmsSenderWorker, StudioDbContext.QueryFilters, TenantIntegrityInterceptor, Dashboard/BasicData/Tag/TagGroup/ShortUrl/Notification controllers) ; files read: 149
- `07-persistence`: scope: Studio.Infrastructure.Persistence (excluding Migrations/; model snapshot consulted for indexes/precision/cascades) ; files read: 87
- `08-infra-api`: scope: Studio.Infrastructure/** + Studio.Api/** (all .cs) + Studio.Api appsettings*.json, Studio.Api.http, Studio.Api.csproj, Studio.Infrastructure.csproj, Directory.Packages.props ; files read: 91 .cs + 6 config. Cross-controller authorization gap (no fallback policy, anonymous Dashboard/BasicData/etc., bare [Authorize] admitting customer tokens, InvoiceController L27 positional Policy) is covered by lead SEC-01 and is not repeated here.
- Build/test/package baseline: lead (BUILD-01/02, TEST-01).

---

## [FEATURE] Customer Loyalty Club — backend for `Loyalty*.aspx` (2026-11-20)

Scope agreed with the owner: **pages only** (no reward engine, no invoice/payment redemption, no SMS/expiry jobs). Ledger model = immutable ledger + cached balance; every family is a member (account row created lazily); reads Admin + Secretary, writes Admin only.

- [x] **[LOY-01]** Domain/EF: `LoyaltyAccount`, `LoyaltyLedgerEntry` (append-only), `LoyaltyReferral`, `LoyaltyCampaign`, `LoyaltySettings`; enums in `LoyaltyEnums.cs`; configs in `Configuration/LoyaltyConfig.cs` (unique account per family, unique referral per referred family, `CHECK` balances ≥ 0); tenant/soft-delete query filters; `IStudioUnitOfWork` DbSets; migration `20261120064759_AddLoyaltyClub` (**new tables only — apply it**).
- [x] **[LOY-02]** `LoyaltyController` (`/Loyalty/…`): `Dashboard`, `Members`, `Member`, `Transactions`, `Referrals`, `EligibleReferrers`, `Campaigns` (GET) · `CreateCampaign`, `SetCampaignActive`, `AdjustBalance`, `Settings` (PUT) — Admin policy; MediatR use cases under `Features/Loyalty/{Queries,Commands}`, FluentValidation validators, `Result<T>` everywhere, server-side paging (1-based `pageIndex`, `pageSize` ≤ 100), parent mobiles masked.
- [x] **[LOY-03]** Balance adjustments run under `AcquireExclusiveLockAsync` in one transaction with their ledger entry; negative balances rejected (and by DB check constraint).
- [x] **[LOY-04]** Club switch: `SettingKeys.LoyaltyClubEnabled`; `/Setting/StudioSettings` now returns/saves `settings.loyaltyClubEnabled` (`null` on save = unchanged); new `GET /Setting/LoyaltyClubEnabled` readable by any staff role. All Loyalty writes and `referredByFamilyId` return Forbidden while the club is off.
- [x] **[LOY-05]** `CreateFamilyWithDetails` accepts optional `referredByFamilyId` → validates referrer, writes a `Pending` `LoyaltyReferral` in the same transaction. **API contract addition (non-breaking).**
- [x] Tests: `tests/Studio.UnitTests/Loyalty/LoyaltyTests.cs`; `dotnet build` 0 errors, 348/348 tests pass.
- [ ] **[LOY-06] Deferred (needs business rules):** reward engine (referral settled → status `Eligible/Rewarded`, award by campaign, `UsedCount`, budget/min-amount enforcement), invoice/payment credit redemption, coupon issuing, SMS sending + expiry job, loyalty settings consumption (point ratio/value). Until then referrals stay `Pending` and coupons stay empty.
- [ ] **[LOY-07]** Integration test for `AdjustBalance` concurrency against real SQL Server (`STUDIO_INTEGRATION_DB`).

## [FEATURE] Customer Survey — backend for `Survey*.aspx` (started 2026-11-20)

Scope agreed with the owner: **phased delivery**. Decisions: project events hook into `ProjectStatus` changes (SVY-P2); survey SMS reuse the existing notification queue / `INotificationAdapter` (no separate SMS table); follow-up assignee and receivers are real references (`User` id; Family mother/father mobiles), not text labels. Survey JSON enums are numeric (the API has no string-enum converter).

### Phase 1 — configuration side (Settings, Templates + versions, Rules) — DONE

- [x] **[SVY-01]** Domain/EF: `SurveyTemplate` (draft + `PublishedVersionId`), `SurveyTemplateVersion` (immutable snapshot, unique `(TenantId, TemplateId, Number)`), `SurveyRule`, `SurveySetting` (one row per tenant, unique `TenantId`); enums in `Studio.Domain/Enums/SurveyEnums.cs`; configs in `Configuration/Surveys/SurveyConfig.cs`; tenant + soft-delete query filters; DbSets on `IStudioUnitOfWork`. Questions are stored as JSON (`DraftQuestionsJson` / `QuestionsJson`) so a published version is a true snapshot. Migration `AddSurveyConfiguration` (only the 4 new tables).
- [x] **[SVY-02]** `SurveySettingController` (`/SurveySetting/Get`, `PUT /SurveySetting/Save` — Save is **Admin only**, Get is Admin+Secretary). Returns defaults when no row exists; validator enforces ranges and that both SMS texts contain `{SurveyLink}`; assignee must be an existing user.
- [x] **[SVY-03]** `SurveyTemplateController` (`GetAll`, `GetVersions?id=`, `POST SaveDraft`, `POST Publish?id=`, `PUT SetActive?id=&isActive=`; Admin+Secretary). Editing only touches the draft; `Publish` runs in one transaction under `AcquireExclusiveLockAsync("survey-publish-{id}")`, rejects an unchanged draft (409-style `Conflict`), and activates the template. Server-side questionnaire rules: ≥1 and ≤50 questions, unique ids, kinds `stars|text|choice`, choice needs ≥2 distinct options, ≤1 `isOverall` (stars only).
- [x] **[SVY-04]** `SurveyRuleController` (`GetAll`, `POST Save` create/update; Admin+Secretary). An **active** rule must reference a published + active template. No delete endpoint (the UI has no delete action).
- [x] **[SVY-05]** Menu: `PageSeed` pages 30–36 (`SurveyDashboard/Templates/Rules/Responses/Reports/Settings/Guide.aspx`, priorities 120–126), migration `AddSurveyPages`. **Ops note:** admins must grant these pages to roles via the permissions screen before they appear in the menu.
- [x] Tests: `tests/Studio.UnitTests/Surveys/SurveyValidatorTests.cs`; `dotnet build` 0 errors, 361/361 tests pass.

### V6 handoff (2026-12-11, `new-feature/Mahya_Survey_V6_Claude_EN.md`) — trigger = real project status

- [x] **[SVY-V6-01]** Templates/versions/rules reference `ProjectStatusId` (migration `SurveyV6_StatusTrigger`); rules take `ProjectTypeIds` (`SurveyRuleProjectType`, empty = all); event 6 only; overlapping active rules per status/type rejected under a per-tenant lock; published template's status immutable; `FailedFinished` not selectable; legacy rules set inactive. New studios: survey off, policy per-rule.
- [x] **[SVY-V6-02]** One switch: `surveyEnabled` in `/Setting/StudioSettings` = `SurveySetting.Enabled` (in the settings version; both saves share lock `studio-settings:{tenant}`). Off cancels unsent invitations and suppresses reminders; on records `EnabledAtUtc` (no backlog).
- [x] **[SVY-V6-03]** Runtime tables (migration `SurveyV6_Runtime`): `SurveyInvitation` (unique `(TenantId, ProjectId, ProjectStatusId)`, frozen snapshot, token hash/protected columns), `SurveyAnswer` (unique per invitation), `SurveyFollowup` (unique per answer). Cursor `SurveySetting.LastTransitionId`, backfilled to the current max so nothing is replayed.
- [x] **[SVY-V6-04]** Trigger source = `ProductionTransition` (written by `ProductionTransitionInterceptor` in the same save as the status change, so every path — handlers, fail/reopen, bulk, workers — is covered and rollbacks leave nothing). `SurveyInvitationBuilder` (`SurveyWorker`, every 30 s, instance lock) creates invitations; creation of a project is not a transition; failed projects, rule conflicts (>1 match) and statuses reached while off are skipped and logged.
- [x] **[SVY-V6-05]** `GET /SurveyWorkspace/Get?page=dashboard|responses|reports` (Admin+Secretary): capped at 1000 newest invitations with `hasMore`; dates epoch ms; statuses mapped to the UI strings.
- [x] **[SVY-V6-06]** `SurveyDispatchService` (in `SurveyWorker`): due `Scheduled` invitations are re-validated (project not failed, chosen parent's number valid, opt-out `Person.SurveyOptOut`, no fallback to the other parent), claimed with `RowVersion`, then sent through the existing `ISmsSender`; accepted → `Sent` (expiry starts), definite refusal → 5/30-min retries then `Failed`, unknown outcome (exception / lost claim) → never resent. One reminder with the same link (token kept as AES-GCM ciphertext, key from `Survey:TokenKey` or derived from the JWT secret; lookup by SHA-256). Link origin = `Survey:PublicBaseUrl` or `https://{Tenant.DomainName}`, https only; no key/origin = deferred with a warning, never a crash. `POST /SurveyInvitation/Approve?id=` (idempotent, validates the number) and `GET /SurveyInvitation/GetLink?id=` (sent + unexpired only). Migration `SurveyV6_Dispatch` (`Person.SurveyOptOut`, `SurveySetting.TrackingTypeId`).
- [x] **[SVY-V6-07]** `POST /SurveyPublic/Get|Submit` (anonymous, IP rate limit `SurveyPublicPolicy`, size limits, no-store): GET never consumes; only `Sent` + unexpired exposes the questionnaire (queued/unknown/failed look invalid); Submit validates every question server-side, one answer per invitation (unique index + per-token lock), same payload again = 200, different = 409, expired/cancelled = 410. Low overall score (designated question, else average of rated ones; none = no score) vs the threshold at submission is stored; a low answer writes a `SurveyFollowup` in the same transaction and `SurveyFollowupService` opens the real `Track` + `TrackDetail` (idempotent by answer, bounded retries) — answers are recorded even when the survey switch is off.
- [x] **[SVY-V6-T1]** Stage run 2026-12-11 (real API + stage DB, fake SMS token so nothing was sent): shared switch both directions + stale-version conflict; template/rule save with the UI's exact payloads (found + fixed: V6 drafts carry no `type`; Approve body `recipient` optional); overlapping rules rejected; creation ≠ transition; same status twice / status re-entered → one invitation; dispatch → provider refusal → `Scheduled` with retry and no token, never `Sent`; seeded `Sent` tokens: valid/invalid/expired/cancelled/answered, GET does not consume, bad rating/missing/unknown key = 400, same payload twice = 200, different = 409, 5 concurrent submits = 1 answer + 1 follow-up, low score opened real `Track` 4 with the assignee. Found + fixed: `SurveySetting/Save` bypassed the shared enabled helper (disable did not cancel unsent invitations).
- [ ] **[SVY-V6-T2]** Not tested yet: real SMS delivery (needs a live provider token), reminders, opt-out UI (`Person.SurveyOptOut` has no screen), browser run of the Web Forms pages, export.
- [ ] **[SVY-V6-08]** Reports/export; workspace `photographer`/`location` are placeholders (`—` / first time's location) until then.

### Phase 2 — original plan (superseded by the V6 items above)

- [ ] **[SVY-P2-01]** `SurveyInvitation` (random, expiring token; `TemplateVersionId` + frozen question snapshot; status queued/manual/sent/answered/expired), `SurveyAnswer`, `SurveyFollowup`; unique `(ProjectId, RuleId)` to prevent duplicate invitations.
- [ ] **[SVY-P2-02]** Event hook on `ProjectStatus` changes → matching active rules → invitations (delay, auto/manual-approval, `Combined|Separate|PerRule` delivery policy). **Needs owner input:** which `ProjectStatus` values mean «شروع/پایان عکاسی» and «تحویل کامل» per tenant, and where photo/film/album delivery state lives (the UI assumes per-item flags that `Project` does not have today).
- [ ] **[SVY-P2-03]** SMS dispatch through `INotificationAdapter`/notification queue (`{SurveyLink}` substitution, consent check, reminders after `ReminderHours` for unanswered, expiry after `ExpiryDays`); receiver = Family mother/father mobile.
- [ ] **[SVY-P2-04]** Public anonymous token endpoints under `api/public/...` (rate-limited): get questionnaire snapshot, submit answer (single use, expiry-checked, required-question validation); low overall score (≤ `LowThreshold`) + `AutoFollowup` → create `SurveyFollowup` for `FollowupAssigneeUserId`, due in `FollowupWithinHours`.
- [ ] **[SVY-P2-05]** Staff endpoints: dashboard stats, invitations list + approve + show link, responses list/detail, follow-up status update.

### Phase 3 — reporting (NOT STARTED)

- [ ] **[SVY-P3-01]** Report queries (filter by version/stage/branch/score/text; breakdown by stage, photographer, version; response rate) + CSV export; server-side paging.

## [FRONTEND COUNTERPART] FE-LOW-02 — menu rows for deleted frontend pages (2026-11-20)

- [x] **[FE-LOW-02-BE]** `base.Page` rows 20 (`AdminDashboard.aspx`) and 12 (`Reports.aspx`) pointed at pages deleted from `../frontend`, so roles with those permissions saw 404 menu entries. Migration `HideDeletedFrontendPages` sets `ShowOnMenu = false` for both (rows and existing `Permission` rows are kept, so it is reversible); `PageSeed.cs` updated to match. **Gotcha:** `PageConfig` maps `ShowOnMenu` with `HasDefaultValue(true)`, and EF Core silently drops a seeded `false` from a model-diff migration — the two `UpdateData` calls in this migration are hand-written. Any future "hide a page" change needs the same. The migration also normalizes the Survey page icons (CRLF) so the snapshot matches the seed; no visual change. Build 0 errors, tests pass.

## [FEATURE] Login Audit Log — sign-in log + GET reporting APIs (2026-11-21)

Scope agreed with the owner: **backend only, GET endpoints only** (no UI, no POST/PUT/PATCH/DELETE; `../frontend` and its TaskList untouched). Both sign-in paths are logged — staff `Authentication/Login` (user name + password) and customer `Authentication/VerifyOTP` (mobile + one-time code) — with **every outcome**. Stored per attempt: time (UTC), method, outcome, user/customer id, the user name / mobile as typed, role, IP address, User-Agent. Reports readable by Admin + Secretary of the current tenant. Passwords, OTP codes and tokens are never stored.

- [x] **[LAL-01]** Domain/EF: `LoginAuditLog : ITenantOwned` (append-only; **no `CreatedById`/FKs on purpose** — an unknown-user failure has no user, and an audit row must never block deleting a person; same idea as `OTPRateLimit`), enums `LoginMethods` (`Password`, `Otp`) and `LoginOutcomes` (`Succeeded`, `RoleSelectionRequired`, `UnknownUser`, `WrongPassword`, `AccountInactive`, `NoActiveRole`, `InvalidRole`, `InvalidOtp`; persisted as `tinyint` — never renumber) in `Domain/Enums/LoginAudit.cs`; `Configuration/LoginAuditLogConfig.cs` (column sizes shared via constants on the entity, 4 report indexes led by `TenantId`: time, user+time, outcome+time, ip+time); tenant query filter; `IStudioUnitOfWork.LoginAuditLogs` (same accepted DbSet exposure as Loyalty, MAJ-01 still open); migration `20261121155906_AddLoginAuditLog` (**new table only, no data change**).
- [x] **[LAL-02]** Recording: port `ILoginAuditLogger` (`Common/Interfaces/Logging`) → `Services/Logging/LoginAuditLogger`, modelled on `ProjectActivityLogger` (APP-001): writes in its **own scope/unit of work**, so failed attempts persist although the sign-in fails and the handler's change tracker is never touched; a failed write is logged and **never thrown** (cancellation excepted). Caller-controlled text is truncated to the column sizes; the timestamp is **truncated to the second** (`datetime2(0)` rounds *up*, which put rows "in the future" and dropped them from an "up to now" report — found by the integration test). New port `IClientInfoAccessor` → `Infrastructure/Services/ClientInfoAccessor` (connection `RemoteIpAddress`, never a client-supplied header; raw `User-Agent`).
- [x] **[LAL-03]** Hooks: `AuthenticationQueryHandler` (every exit: invalid role, unknown user, wrong password, inactive account, no role, role-selection step, token issued) and `VerifyOTPCommandHandler` (unknown number, any invalid/expired/exhausted code, success). Client-visible messages and HTTP behaviour are **unchanged** (SEC-A05 generic OTP answer and the equal-time password check are preserved — the precise reason lives only in the log). `RoleSelectionRequired` is a separate outcome so a multi-role user's two calls are not counted as two sign-ins.
- [x] **[LAL-04]** `LoginAuditController` (`[Authorize(Roles = CoreStaffs)]`, GET only): `GET /LoginAudit/Logs` — paged (0-based `pageIndex`, `pageSize` ≤ 100), newest first, filters `from`/`to` (ISO with offset; from inclusive, to exclusive), `method`, `outcome`, `succeeded` (true = token issued, false = refused), `userId`, `ipAddress`, `searchText` (typed identifier / IP); display name resolved for the page only. `GET /LoginAudit/Summary?from&to&method` — totals (succeeded / failed / role-selection), unique users, by-outcome, by-method, gap-free **UTC** daily series, top-10 failing IPs and identifiers; defaults to the last 30 days, max 366. Use cases under `Features/LoginAudit/Queries`, FluentValidation validators (inverted/oversized period, unknown enum values), `Result<T>` DTOs (`LoginAuditLogDto`, `LoginAuditSummaryDto`). **API contract addition (non-breaking); `Authentication/*` contracts unchanged.**
- [x] Tests: `tests/Studio.UnitTests/LoginAudit/LoginAuditTests.cs` (row mapping/truncation, failure isolation, cancellation, tenant filter, outcome classification, summary folding, period defaults, validators) and opt-in `Integration/LoginAuditIntegrationTests.cs` (real SQL Server: writer + tenant isolation, every filter, paging, summary; **real handlers** with a freshly created tenant/admin → success, wrong password, unknown user, invalid role and unknown-customer OTP each leave the right row with IP/User-Agent). Ran 30× against a freshly migrated scratch database: 0 failures, rows cleaned up. `dotnet build` 0 errors, 378/378 tests pass (existing `ControllerAuthorizationInventoryTests` unchanged and green).
- [ ] **[LAL-05] Deferred / decisions for the owner:** ~~retention~~ (done 2026-12-15, AUTH 5: `Authentication:Cleanup`, off by default); the attempted user name is stored as typed, so a user who types their password into the user-name box leaves it in the log (truncated to 100 chars) — consider masking identifiers that do not look like a user name / mobile; day buckets are UTC (Iran is UTC+3:30, so the UI may want a tz parameter); brute-force alerting/lockout is out of scope (the log only supplies the data); behind a reverse proxy `RemoteIpAddress` is the proxy unless forwarded-headers middleware is configured (same limitation as the OTP rate limit).

## [FEATURE] Management Reports API — data for `ManagementReports.aspx` (2026-11-21)

Scope agreed with the owner: **read-only GET API for the 7 «گزارش‌های تکمیلی»** (invoices, payments, expenses, appointments, production, cheques, tracking); the 9 Excel-rule reports (overview, photographers, halls, hall bookings, project trends, wages, filming/journal commission, above-minimum) are **not connected** and the page says so. Admin + Secretary may read; **expenses and cheques are Admin only** (the page's `restricted` flag). No entity / migration change — every figure is computed from existing tables.

- [x] **[RPT-01]** `ReportController` (`/Report/Invoices|Payments|Expenses|Appointments|Production|Cheques|Tracking|Lookups`, `[Authorize(Roles = CoreStaffs)]`, Admin policy on Expenses/Cheques) → one MediatR query + handler per report under `Features/Reports/Queries/*`. Every report answers `Result<ReportPayloadDto>`: **keyed KPIs** (the page reads them by key), a **trend over the whole period** (12 months, or one point per day when a month is chosen), a **category breakdown** (top 6 + «سایر»), **one page of typed rows** (property names = the page's column keys) and `total`. Request: Jalali `year`, optional `month`, 0-based `pageIndex`, `pageSize` ≤ 500 (one export page), `searchText`, plus per-report filters (ids for tenant items/users, the page's option texts for fixed lists).
- [x] **[RPT-02]** Shared plumbing: `ReportPeriod` (Jalali year/month → Jalali `yyyy/MM/dd` strings, which compare lexicographically in SQL, **and** a half-open Gregorian range, on the same `PersianCalendar` as `ToShamsi/ToMiladi`), `ReportAggregates` (server-side GROUP BY for trend/breakdown over "fact" projections — never one page), `ReportRules` (filter literals incl. U+200C, restricted-report list), shared FluentValidation base (year 1300–1500, month 1–12, page size, known option texts). `GET /Report/Lookups?reportId=` returns the tenant's items/users/banks for the dynamic filters (restricted reports → Forbidden for non-Admin).
- [x] **[RPT-03] Definitions chosen where the data allows more than one reading (please confirm):**
  - **Invoices** — period = invoice date; amount = items + tax, final = amount − discount; *debt / «بدهکار»* = the customer's **current ledger balance** (Σ debit − credit), the same rule as the invoice list; the debt KPI counts each indebted customer **once**.
  - **Payments** — receipts = `CustomerPay` + `ScheduleDeposit` with a credit amount, by payment date; «آنلاین» = linked to an online-gateway record; method = tenant PayType item.
  - **Appointments** — table lists all (cancelled marked); KPIs/trend/hall split count only **non-cancelled** unless the status filter is «کنسل‌شده».
  - **Cheques** — period = due date; pending + past due ⇒ «سررسید گذشته» (same rule as the cheque page).
  - **Tracking** — period = date the case was **opened**; result only for closed cases; «پیگیری‌کننده» = who logged the last entry (else who closed it).
  - **Production** — one row per (project, photo/video/album) for projects with an active part; period = project creation date; failed projects excluded; stage: finished-successfully ⇒ «تحویل شده», no step ⇒ «در انتظار», step needing customer agreement ⇒ «آماده نمایش», other step ⇒ «در حال انجام»; due = earliest delivery date; overdue = past due and not delivered.
  - Trend legends carry **no currency** (the tenant unit is the page's business: `IsToman`).
- [x] Tests: `tests/Studio.UnitTests/Reports/ReportsTests.cs` (period incl. leap Esfand, trend/breakdown folding, validators, stage/status labels, **filter literals compared with the page script**, JSON property names the page reads, authorization: staff-only / Admin-only expenses+cheques / no write endpoints) and opt-in `Integration/ReportsIntegrationTests.cs` — on a real SQL Server it creates a tenant, seeds a hand-computable data set in a rolled-back transaction and asserts **every report's SQL translation and figures** (totals, KPIs, trend, breakdown, rows, paging, each filter, month → daily series, empty periods, role-restricted lookups, tenant isolation). Ran 3× on a fresh migrated database: 3/3 each; nothing left behind. `dotnet build` 0 errors, no warnings in the new code, 398/398 tests.
- [x] **Superseded 2026-12-30** by the section «گزارش‌های مدیریتی، بازنویسی» at the end of this file: RPT-01…04 and their endpoints are gone.
- [x] **[RPT-04] Closed (was deferred):** the 9 Excel-rule reports need the **owner's definitions first** (photographer / hall attribution of an invoice, «selected photos», conversion ratio, wage and commission tiers) — none exist in the data model; export is assembled in the browser from API pages (cap 20 000 rows) — a server-side XLSX endpoint is the follow-up if tenants exceed that; a `base.Page` seed for `ManagementReports.aspx` would replace the client-side menu shortcut.

## [BUGFIX] Cheque payment is recorded at receipt (2026-11-23)

- [x] **[CHEQUE-PAY-01]** `CreateChequeBatch` now creates each cheque's customer payment with the shared `PaymentBuilder` in the same transaction, so it appears in payment lists/totals and reduces debt immediately. Clearing only updates cheque status. Bounced / returned cheques receive one negative-credit counter-entry; re-presenting a bounced cheque creates a new payment. Cheque/payment links and application locks prevent duplicate reversals and concurrent repeated writes. Added schema migration for payment and reversal transaction links; no data backfill was added (the owner confirmed the local database is empty and no production data exists). Payment deletion is blocked for linked payment/reversal ledger rows. **Tests:** `dotnet test Studio.sln --no-restore` — 404 passed. No browser/database integration run.

## [FEATURE] Tracking — backend for `ManageTracking.aspx` (2026-11-28)

- [x] **[TRK-MGR-01]** Global case list and role-restricted whole-case delete for the ManageTracking page (the page had no real routes). **Additive, no breaking change** — `Track/ForGrid` and `Track/TrackDelete` (used by `Follow.aspx`) are untouched.
  - `GET /Track/ManageGrid` → `Result<PaginatedResultDto<TrackManageRowDto>>` (`Features/Tracks/Queries/GetTrackManageGrid/`; staff roles like the rest of `TrackController`). Query: `SearchText` (customer title / type / case number / last description), `FamilyId`, `TypeId`, `CreatorId` (case creator), `FailureReasonId`, `PendingOnly`, `NextFrom`/`NextTo` (Shamsi, **next follow-up date** of the latest entry, inclusive), `PageIndex` (0-based), `PageSize` (1–200). Validator rejects bad paging, invalid or reversed dates (400 `ValidationProblemDetails`). Filters, count and paging run in SQL on an `AsNoTracking` projection (latest entry via one correlated subquery, no per-row queries), newest case first. Row adds what `ForGrid` lacks: `familyId`, `typeId`, `success` (null while open), `failureReasonId/Title`, split last date/time, `nextDate/nextTime`, `causerId`, `canDelete`.
  - `POST /Track/ManageDelete {trackId}` → `Result` (`[Authorize(Roles = CoreStaffs)]`: Admin + Secretary only), reuses `DeleteTrackCommand`. `canDelete` in the list = `ICurrentUserService.IsStaffTeam`. `TrackDelete` stays open to all staff for `Follow.aspx` — **owner may want to restrict it too** (would be a breaking change for Designer/Editor on that page).
  - Lookups the page uses already existed: `BasicData/TrackTypes`, `BasicData/TrackFailureReasons`, `User/GetAllUsers`, `Family/GetAllFamilies`.
  - Tests: `tests/Studio.UnitTests/Validation/TrackManageGridQueryValidatorTests.cs`. `dotnet build` 0 errors (Api built to a temp OutDir — a running IIS Express locked `Studio.Api/bin`), `dotnet test` 451/451. **Not done:** SQL-translation check on a real database (`STUDIO_INTEGRATION_DB` not run) — first call of `Track/ManageGrid` against SQL Server should be exercised once.

## [FEATURE] Families — customer-list filters for `SendSms.aspx` (2026-11-28)

- [x] **[SMS-FLT-01]** `GET /Family/GetFamilies` gains four **optional** query parameters (additive; existing callers such as `Family.aspx` unaffected): `OnlyDebtors` (ledger balance Σ(BedPrice − BesPrice) > 0 — same rule as the invoice list/reports), `MinInvoiceTotal` / `MaxInvoiceTotal` (inclusive range on the customer's non-archived invoices: `SumPrice + TaxPrice − SumDiscount`, i.e. the payable total), `TagId` (customer carries the tag, `FamilyTags`). All run in SQL via correlated subqueries before count/paging, so totals and pages stay correct. New `GetFamiliesQueryValidator` (non-negative, min ≤ max → 400). Tag list for the dropdown reuses `GET /Tag/GetAllForFamily`. Tests: `Validation/GetFamiliesQueryValidatorTests.cs`; `dotnet test` 455/455 (API/tests built to a temp OutDir — IIS Express locks `Studio.Api/bin`). **Not done:** SQL-translation check on a real database; invoice-total range is net of discount (owner may prefer gross).

## [FEATURE] Dashboard — projects from appointments (2026-12-08)

- [x] **[DASH-PRJ-01]** Contract of `frontend/Claude_EN.md` and `Dashboard.aspx`: `GET /Project/GetAppointmentProjectOptions?scheduleId=` (the customer's non-failed, accessible projects of that day; `linkedProjectId` 0 = none), `POST /Project/AttachScheduleToProject {scheduleId, projectId}` (adds a project time with shift staff and the appointment's type, moves its deposit; repeating is harmless), `POST /Project/CreateGroupedProjectsForDaySchedules {date, locationId, groups:[{familyId, scheduleIds}]}` (one project per group, all or nothing) and `GET /Dashboard/DaySchedules?includeCanceled=true` (`canceledSchedules`). Linking runs under `ScheduleProjectLock`. The old `CreateProjectsForDaySchedules` route is unchanged and no longer called by the dashboard. Test: `Integration/DashboardProjectIntegrationTests` (opt-in, passed on LocalDB). **Not done:** browser check.

## [PERF] Photo / video / album preparation boards (2026-12-09)

- [x] **[PERF-BRD-01]** Per-step server paging for the three worker board queries (see `CRITICAL_FIXES_TRACKER.md`). Output compared with the previous query on seeded data for all three boards, admin and non-staff: identical apart from the deleted-creator project. Test: `Integration/WorkerBoardIntegrationTests` (opt-in, passed on LocalDB).

## [FEATURE] Finance V3 — per invoice / project / customer status (2026-12-09)

- [x] **[FIN-V3-01]** Contract of `finan-dev-doc/BACKEND-API-FOR-CLAUDE-CODE.md` (frontend `studio-finance-v3.js` unchanged).
  - **Model** (migration `FinanceV3_PaymentAllocations`, additive only): `base.PaymentAllocation` (payment → invoice or refund, `Kind`, check constraints), `base.FinancialAuditLog`, and on `base.Transaction`: `RemainderToCredit`, `IsVoided`, `VoidReason`, `VoidedById`, `VoidedTime`, `VoidOfTransactionId` (unique, self FK). `PayRegards.CreditRefund = 4` (Bed row: the money left the studio).
  - **Rule:** the customer total Σ(BedPrice − BesPrice) is unchanged everywhere (the 20+ debt queries were not touched). Invoice balance = price − discount − allocations; a payment's unallocated part is that project's prepayment (payment with a project and `RemainderToCredit = 0`), otherwise free credit; free credit is the residual, so `ProjectsDebt − PrepaymentAndCredit == Net` always. Logic: `Features/Finance/Ledger/FamilyLedger.cs` (pure), all writes through `FinanceSession` under the per-customer lock `finance:{tenant}:{family}` (taken last).
  - **New routes:** `GET /Finance/{PaymentContext, InvoiceStatus, AvailableCredit, ProjectSummary, CustomerStatement}`, `POST /Finance/ApplyCredit` (CoreStaffs), `POST /Finance/RefundCredit` and `POST /Pay/Void` (Admin only, checked in the handler).
  - **Changed paths:** `allocation` on Pay/Create (strict excess rule), CreateChequeBatch (checked on the batch total), Notification/Create (stored in the link JSON, applied without refusal when the gateway confirms); cheque reversal = voided pair and releases the payment's allocations, re-present re-allocates; Pay/Delete and DeleteSchedule (deposits) release allocations; Invoice/Create `applyCredits`; Invoice/Update in one transaction, releases the surplus (project's oldest unpaid invoices → free credit) and refuses a family change once paid; Invoice/Delete in a transaction, releases like a zero amount; PaymentBuilder checks the project/invoice/appointment belong to the customer. Read additions: kanban `projectBalance` / `customerDebt` (one batched load per page), InvoicesOfProject `paidAmount` / `balance`, PaymentsOfProject `allocations` / `isVoided` / `voidReason` (same rows as before, counter-entries of a void hidden).
  - **Data:** migration `FinanceV3_BackfillAllocations` (SQL only, set-based, idempotent, `Down` reverses): marks cheque payment/reversal pairs and other matching negative receipts as voided pairs, then allocates in three passes decided with the product owner — invoice of the payment → invoices of its project → the customer's remaining invoices, oldest first (`Kind = 3`). Invoice order everywhere = Jalali `Date` then id (`DateMiladi` is not maintained).
  - **Breaking:** none in routes or existing fields; Invoice/Update now returns Conflict for a family change of a paid invoice.
  - Gateway confirm: if the customer lock is busy the payment is still credited, unallocated (logged warning); staff can use ApplyCredit. Startup migrations now run with a 10-minute command timeout (`DatabaseMigrationExtensions`) for the backfill.
  - Tests: `Payments/FamilyLedgerTests` (18). Release note: `ReleaseNotes_20261209_FinanceV3`.
  - **Not done:** the backfill has not run on any database (no DB was used); run it on a copy of stage first and check with the query below (every result must be empty). No integration test, no browser check against Studio.Api.

```sql
-- 1. Payment allocated more than it received / invoice allocated more than its payable
SELECT a.PaymentId, SUM(a.Amount) s, MAX(t.BesPrice) bes FROM base.PaymentAllocation a JOIN base.[Transaction] t ON t.Id = a.PaymentId
WHERE a.Deleted = 0 GROUP BY a.PaymentId HAVING SUM(a.Amount) > MAX(t.BesPrice);
SELECT a.InvoiceId, SUM(a.Amount) s, MAX(p.Payable) payable FROM base.PaymentAllocation a
JOIN (SELECT InvoiceId, SUM(BedPrice - BesPrice) Payable FROM base.[Transaction] WHERE Deleted = 0 AND PayRegard IN (1, 2) GROUP BY InvoiceId) p ON p.InvoiceId = a.InvoiceId
WHERE a.Deleted = 0 GROUP BY a.InvoiceId HAVING SUM(a.Amount) > MAX(p.Payable);
-- 2. Allocation across customers or tenants
SELECT a.Id FROM base.PaymentAllocation a JOIN base.[Transaction] t ON t.Id = a.PaymentId JOIN base.Invoice i ON i.Id = a.InvoiceId
WHERE a.Deleted = 0 AND (t.FamilyId <> i.FamilyId OR t.TenantId <> i.TenantId OR a.TenantId <> t.TenantId);
-- 3. Voided pairs that do not net to zero
SELECT o.Id FROM base.[Transaction] r JOIN base.[Transaction] o ON o.Id = r.VoidOfTransactionId
WHERE r.Deleted = 0 AND (o.BesPrice + r.BesPrice <> 0 OR o.BedPrice + r.BedPrice <> 0 OR o.IsVoided = 0);
-- 4. Customer totals unchanged: compare this result before and after the migration
SELECT TenantId, FamilyId, SUM(BedPrice - BesPrice) Net FROM base.[Transaction] WHERE Deleted = 0 GROUP BY TenantId, FamilyId;
```

## [FEATURE] Customer debtors and creditors — `CustomerBalances.aspx` (2026-12-11)

- **Status:** backend done; verified against a real SQL Server (LocalDB) by `Integration/CustomerBalanceIntegrationTests` (opt-in via `STUDIO_INTEGRATION_DB`). **Not done:** browser check of the page against Studio.Api on Stage, real payment/SMS provider run, query plan on a large tenant.
- **Semantics:** one row per family with `Σ(BedPrice − BesPrice) ≠ 0` (`FamilyLedger.Net`): > 0 debtor, < 0 creditor. `refundableAmount` = `FamilyLedger.UsableFreeCredit` (capped by the credit), `0` for debtors. Last payment = latest receipt (`CustomerPay`/`ScheduleDeposit`, not voided) by `MiladiDate`, then id; amount and date come from that same row. Last appointment = latest non-cancelled `Schedule.Date` ≤ today. Last project = latest `ProjectTime.Date` ≤ today.
- **New routes** (`CustomerBalanceController`, CoreStaffs): `POST /CustomerBalance/{Search, Select, Refund, PreviewDebtSms, SendDebtSms}`, `GET /CustomerBalance/{Get, Customers}`. Refund is open to everyone with the page (product decision; `/Finance/RefundCredit` stays Admin only).
- **Refund:** `RefundCustomerBalanceCommand` = canonical `FinanceSession.Refund` + request key (`CustomerBalanceOperation`, unique per tenant/kind/key, actor-scoped) + `balanceVersion` (hash of the ledger state) checked under the customer lock. Definitive rejections set `noSideEffects:true` (new optional property on `Result`).
- **Debt SMS:** preview pins recipients/texts/amounts (`DebtSmsSnapshot`, token valid 15 min, actor-bound); send re-plans and rejects the whole preview if anything changed; replay by token returns the stored batch. Delivery path = existing bulk SMS (`Notification` row + `ISmsSender`), failures keep the row failed so `/Notification/RetrySend` applies. A single ticked parent falls back to the other parent (`ParentRecipientResolver`); a number shared by several families, a missing token value or no valid number leaves the debtor out and is listed in the preview (`issues`) for staff to fix.
- **Data:** migration `CustomerBalances` (table `base.CustomerBalanceOperation`, page 37 `CustomerBalances.aspx` in `PageSeed`), release note `ReleaseNotes_20261211_CustomerBalances`. Page permission rows are granted per role in the permission screen as for any page.
- **Breaking:** none. `Result` gained the optional `noSideEffects` property (omitted unless true).
- **Open:** SMS credit/entitlement and opt-out are not checked (the system has no opt-out concept); expired preview rows are not purged.

---

## PP-V1 — Personnel profile, read-only (2026-12-13)

Spec `../new-feature/Mahya_PersonnelProfile_V1_Claude_EN.md`; decisions `..._Questions.md` (all proposals approved).

**Implemented**
- `GET PersonnelProfile/Get` and `/Section` (`Features/PersonnelProfile`). personnelId = user id; role ids `legacy_<UserRoleId>`.
  Access: self always; Admin anyone; Secretary anyone except active Admins; other roles only themselves.
- Sections: overview, tasks, shifts, projects, production, followups (tracking roles), alerts (Alert Center access), personal, timeline.
- Hidden because no data source exists: completed, performance (actual performer / completion not recorded), finance (the
  `ExecutionRole` / `Commission` backend the frontend calls is **not in this repo**), feedback, attendance. No branches.
- **Contract change (additive):** `User/GetUsers` items now carry `personnelId` and `canViewPersonnelProfile`.
- Frontend: name links in `Personnel.aspx`; «میز کار من» menu entry for every staff role (client-side, no `Page`/`Permission` rows);
  Secretary/Videographer/Helishot/Crane now land on it after login; release note migration `ReleaseNotes_20261213_PersonnelProfile`.

**Verified:** build 0 errors; unit tests; integration test on SQL Server (LocalDB); `aspnet_compiler`; headless Edge walk of the
admin view and a photographer's own view (every tab, date picker, detail dialog, forbidden id, 390px width).

**Not verified:** secretary / videographer login redirect in a browser; real tenant data and volume (query plans); alerts with rows.

**Also fixed:** roles outside `AllStaffs` got «عدم دسترسی» toasts from the shared shell; `MasPage.Master` and
`tracking-modals.js` no longer ask for menus, follow-ups or staff lookups on their behalf.

**Known limit:** shifts, projects and production load the person's full history on each request.

**Rollout:** deploy backend first (only schema-free release-note migration), then frontend. Rollback: revert both; the release-note
draft row stays unpublished and can be archived from the admin panel.

## [FEATURE] Execution team V2, phase 1 (2026-12-13, TEAM-ROLES-V2)

- [x] **[TR-V2-01]** Dynamic execution roles per project time, personnel eligibility, status mapping, reservation performer on appointments,
  performer confirmation on status change, performance report / correction / Excel export. Notes:
  `../new-feature/Mahya_TeamRoles_V2_ClaudeCode_Notes.md`; assumptions awaiting review: `../new-feature/Mahya_TeamRoles_V2_Questions.md`.
- [ ] **[TR-V2-02]** Phase 2: commission rules, calculation, approval, settlement (needs the financial policy). The endpoints answer closed
  workspaces today.
- [ ] **[TR-V2-03]** Alert center `personnel` category.
- [ ] **[TR-V2-04]** Browser check (desktop, phone) and migration on a copy of real data before release.

API changes are additive: `executionTeamV1` in `Setting/FormDefaults`, two fields in `StudioSettings`, `executionAssignments` per project
time, `reservationPersonnelId` on schedules, optional `transitionToken`/`activityConfirmations` on `Project/ChangeStatus`. With the feature
on, a status that requires confirmation refuses a change without them.

## قالب قرارداد مشتری و چاپ خودکار – 2026-12-15
- [x] فرانت (کامیت `5f293e4` در ریپوی frontend): Settings.aspx، ContractTemplateEditor.aspx، دکمه «چاپ قرارداد» در ManageProject و AddEditProject
- [x] بک‌اند: `ContractTemplate/*` و `Contract/*` (Studio.Api)، Features/Contracts (Application)، OpenXmlContractEngine + LibreOfficePdfConverter (Infrastructure)، ۷ جدول + صفحه ۴۵ در PageSeed (migration `ContractTemplates`)، یادداشت انتشار، تست‌های واحد (`Contracts/ContractEngineTests`)
- [x] استقرار LibreOffice دیگر لازم نیست (خروجی PDF در ۲۰۲۶-۱۲-۱۷ حذف شد). قلم‌ها روی سیستمی لازم‌اند که فایل Word در آن باز می‌شود.
- [ ] تست با ۳ قالب واقعی آتلیه‌ها و بررسی فایل Word در Word؛ تست روی IIS و API واقعی
- حدس‌ها و تصمیم‌های پیاده‌سازی: `قالب قرارداد/GUESSES.md`

## فاکتورهای پروژه در قرارداد – 2026-12-16
- [x] بک‌اند بخش 2b: تشخیص جدول خدمات (`table:{n}`)، ذخیره نگاشت ستون‌ها و `invoicePlacement`، چاپ یک جدول برای هر فاکتور (یا جدول ساده قبل از امضاها). migration `ContractInvoiceTables` (سه ستون افزایشی) + یادداشت انتشار. تست: `Contracts/ContractInvoiceTableTests` و `Integration/ContractInvoiceIntegrationTests` (روی LocalDB پاس شد).
- تغییر API (افزایشی): `ContractTemplate/Analyze` و `Get` جای `kind=table` با `columns` و `tableSlotId` برمی‌گردانند؛ `Get` در `analysis.invoicePlacement`؛ `Save` فیلدهای `invoicePlacement` و در نگاشت `kind/columns/showTotals` و `mode=invoices`.
- [ ] آزمایش با مرورگر و یک قرارداد واقعی (خروجی Word)
- [ ] تصمیم مدیر محصول درباره حدس‌ها: `../اضافه شدن فاکتور به قرارداد/GUESSES.md` (به‌ویژه پیش‌فرض قالب‌های قبلی)
- استقرار: بک‌اند و فرانت با هم؛ فرانتِ `b45c7cd` بدون این بک‌اند، ذخیره قالبِ دارای جدول خدمات را رد می‌کند.


## عودت وجه در مدیریت پرداختی‌ها – 2026-12-17
- [x] `GET /Pay/GetPayments`: پارامتر اختیاری `type` = `All|Received|Refund` (بدون آن، مثل قبل فقط دریافت‌ها). ردیف‌ها: `kind`، `signedAmount` (ورودی مثبت، خروجی منفی)، `isVoided`، `isReversal`. پاسخ: `totalReceived`، `totalRefunded`، `totalNet` روی همه نتایج فیلترشده (نه فقط صفحه). تغییر افزایشی؛ `price` بدون تغییر. مرتب‌سازی با `Id` پایدار شد.
- [x] `GET /Pay/GetPaymentBreakdown` ردیف عودت وجه را هم می‌پذیرد (`isRefund`، `sources`). حذف و ابطال و مجوزها بدون تغییر.
- [x] بدون تغییر schema. تنها migration: یادداشت انتشار `ReleaseNotes_20261217_RefundsInPayments` (فقط INSERT). `ReleaseNoteDrafts.AddKeyed` حالا هر item را با `IF NOT EXISTS` روی `Key` درج می‌کند؛ بلوک SQL آن دو بار پشت سر هم روی LocalDB اجرا شد و همان یک ردیف ماند.
- جمع‌ها: ردیف باطل‌شده و سند برگشت آن یکدیگر را صفر می‌کنند (مثل گزارش پرداخت‌ها).
- آزمایش: `dotnet build` بدون خطا؛ `dotnet test` بدون دیتابیس 895 پاس؛ `PaymentListIntegrationTests` روی LocalDB (ثبت عودت، فیلترها، جمع‌ها، صفحه‌بندی، جزئیات، ابطال، حذف) پاس؛ migration روی دیتابیس موقت اعمال شد و `ReleaseNotes*`/`ReportsIntegration` پاس شدند.
- [ ] `CustomerPanelPaymentIntegrationTests` (۴ تست) اجرا نشد: دیتابیسی با خانواده و درگاه پرداخت لازم دارد.
- استقرار: اول بک‌اند، بعد فرانت. migration هنگام اجرای برنامه اعمال می‌شود.

## خروجی قرارداد فقط Word – 2026-12-17
- [x] **[CTR-DOCX-01]** `POST /Contract/Render` فقط `docx` می‌سازد (پیش‌فرض). **تغییر API (ناسازگار):** `format=pdf` دیگر پذیرفته نمی‌شود و پیام «صفحه را دوباره بارگذاری کنید» برمی‌گردد. مسیرها و دسترسی‌ها بدون تغییر؛ `GET /Contract/File` فایل‌های PDF قدیمی را همچنان می‌دهد.
- [x] `IContractPdfConverter`، `LibreOfficePdfConverter` و تنظیم `ContractPdf` حذف شدند.
- [x] نام فایل: `قرارداد_{شماره قرارداد یا کد پروژه}_{نام مشتری}_{تاریخ}.docx`، بدون نویسه‌های غیرمجاز ویندوز (`ContractFileName`).
- [x] خطای ساخت فایل (یا خروجی خالی) پیام فارسی می‌دهد و چیزی ذخیره نمی‌شود.
- [x] فایل خروجی قفل ویرایش قالب (Document protection، Mark as Final، کنترل‌های قفل) را ندارد.
- [x] تاریخ‌هایی که سامانه می‌نویسد در Word وارونه (روز اول) دیده می‌شدند؛ حالا در run جدا با `w:cs` به‌جای `w:rtl` نوشته می‌شوند. متن خود قالب دست نمی‌خورد.
- [x] یادداشت انتشار: migration `ReleaseNotes_20261217_ContractWord` (فقط داده؛ تکرارپذیر).
- تست: `dotnet build` بدون خطا؛ `dotnet test` ۹۰۴ مورد پاس؛ `ContractInvoiceIntegrationTests` و تست‌های ReleaseNote روی LocalDB موقت پاس شد؛ دو خروجی نمونه در Microsoft Word بدون پیام تعمیر باز شدند و جدول‌ها و راست‌به‌چپ بررسی شد.
- [ ] تست با قالب‌های واقعی آتلیه‌ها و API واقعی (استقرار stage).

## قالب فاکتور از روی تصویر (یک قالب برای هر آتلیه) – 2026-12-17
- [x] **[INV-TPL-01]** جدول `base.InvoiceTemplates` (ایندکس یکتا روی `TenantId`، فیلتر tenant) و صفحه `InvoiceTemplateEditor.aspx` (`Page` شماره ۴۶، خارج از منو). migrationها: `InvoiceTemplates` و `ReleaseNotes_20261217_InvoiceTemplate` (فقط افزودنی).
- [x] API: `GET /InvoiceTemplate/Get`، `GET /InvoiceTemplate/Image`، `GET /InvoiceTemplate/PrintData?invoiceId=` (Admin و Secretary، مثل فاکتور)؛ `GET /InvoiceTemplate/Fields` و `POST /InvoiceTemplate/Save` فقط Admin. تصویر فقط JPG/PNG (تشخیص از محتوای فایل)، حداکثر ۸ مگابایت.
- [x] `DELETE /InvoiceTemplate/Delete` (فقط Admin): حذف نرم قالب؛ چاپ به حالت معمول برمی‌گردد. ذخیره بعدی همان سطر را زنده می‌کند (ایندکس یکتا). یادداشت انتشار: `ReleaseNotes_20261217_InvoiceTemplateRemove`. تست Integration و ۹۲۲ تست پاس.
- [x] **تغییر API (سازگار):** `GET /Invoice/InvoicesOfProject` فیلد `guid` هم دارد (برای چاپ پیش‌فرض از صفحه پروژه).
- [x] «نوع فاکتور» در فهرست فیلدها نیست: موجودیت `Invoice` چنین فیلدی ندارد.
- تست: `dotnet build` بدون خطا؛ `dotnet test` بدون دیتابیس ۹۲۲ پاس؛ `InvoiceTemplateIntegrationTests` روی LocalDB موقت پاس. با همان دیتابیس خالی ۷ تست Integration دیگر به‌خاطر نبود داده نمونه رد شدند.
- استقرار: اول بک‌اند، بعد فرانت (بدون API جدید، دکمه چاپ فاکتور خطا نشان می‌دهد).


## [FEATURE] In-app help system — tutorial storage and admin API (planned 2026-12-19)

Counterpart of the frontend `[FEATURE] In-app help system` section. Plan and open questions: `../frontend/docs/help/HELP-INVENTORY.md` (sections 4.1 and 7). Nothing below is started.

- [x] **[BE-HELP-01]** Decide editor scope (Q3): platform `SystemAdmin` (platform-wide content, like `ReleaseNote`, no tenant filter) or tenant `Admin` (`Pages` enum value + `PageSeed.cs` row, tenant-owned content). — DECIDED: platform SystemAdmin only, content shared by all studios; audience Staff/Platform/Customer.
- [x] **[BE-HELP-02]** Additive EF migration (CreateTable only; unique PageKey; no UPDATE/DELETE/DROP/TRUNCATE) for `HelpPage`, `HelpPageVersion` (append-only, Draft/Published), `HelpTourStep`, `HelpImage`; also commit the generated idempotent SQL script. Check the model snapshot diff. — DONE: migrations Help_20261219_Tutorials + Help_20261219_Audience; idempotent script docs/help/Help_20261219_Tutorials.idempotent.sql.
- [x] **[BE-HELP-03]** Features/Help: read queries (TOC, page by key, search) for staff roles — published only; admin commands (save draft, publish, restore = new version, reorder, upload image JPG/PNG with content sniffing and size cap, export, import with validation). Thin `HelpController`. — DONE: HelpController (readers + PlatformAdmin writes), versioning, restore, import/export.
- [x] **[BE-HELP-04]** HTML sanitizer allow-list on save (client sanitizes again on render); import rejects scripts/inline handlers/foreign URLs. — DONE: HelpSanitizer allow-list + tests.
- [x] **[BE-HELP-05]** Seed the initial tutorials from the frontend seed JSON (insert-if-not-exists only). **Done 2026-12-19:** seeding is done by importing `assets/help/_seed-import.json` through HelpAdmin (import, insert-if-not-exists semantics, publish option); no seed migration. `HelpSanitizer` also accepts `Guide/<name>.html` links.
- [x] **[BE-HELP-06]** Unit tests (sanitizer, versioning/restore, import) and a release-note migration `ReleaseNotes_<date>_Help`. — DONE: tests (988+ pass) and migration ReleaseNotes_20261219_HelpDrawer.

- [ ] **[BE-DEAD-REFUND]** Review/remove legacy `Finance/RefundCredit` (and its command/handler/tests) — owner says unused; do not document in tutorials; delete only after a separate review.

## نقش‌های کاربری به‌جای نقش‌های اجرایی، مرحله ۱ – 2026-12-28 (انجام شد، منتظر stage)
- [x] **تغییر API (سازگار):** `ProjectTimes[].removedTeamIds` در `Project/Update`. اگر بیاید فقط همان ردیف‌های تیم حذف می‌شوند؛ اگر نیاید (صفحه قدیمی) ردیف فرد غیرفعال، حذف‌شده یا نقشِ بدون ستون حفظ می‌شود (`ProjectTeamRetention`).
- [x] `LoginScope` (Full/Limited/None) در کد؛ `LoginRoles.Offered` در ورود، انتخاب نقش، ورود دومرحله‌ای، refresh، تعویض نقش و `Session/Roles`. کسی که فقط نقش None دارد هنوز رد نمی‌شود (مرحله ۴).
- [x] تغییر نقش پرسنل توسط منشی، صفحه «مدیریت پرسنل» (`Pages.Personnel`) را لازم دارد؛ بررسی در `StaffManagementGuard`.
- [x] پیامک عوامل پروژه: یک پیام برای هر فرد در هر تایم، حتی با دو نقش.
- تست: `dotnet test` بدون دیتابیس 1246 پاس؛ تست‌های Integration مربوط (34 مورد) روی SQL Server 2022 پاس.
- [x] نقش‌های `Reservation`، `Reception`، `PhotoSelection` با `Role.IsTeamColumn` و `RequiresActivation`؛ فعال‌سازی هر آتلیه با `TenantFeatureCatalog` (`role.<name>`). مهاجرت `StaffRolesV2` هر نقشِ در حال استفاده را فعال می‌کند و سرپرست‌ها را به طراح/تدوینگر تبدیل می‌کند (ردیف‌ها غیرفعال می‌شوند، حذف نمی‌شوند).
- [x] بازنشستگی ExecutionRole: مهاجرت `ExecutionRolesToStaffRoles` (دستمزد ۰، بدون پیامک). مسئول رزرواسیونِ نوبت از نقش `Reservation` می‌آید (`ReservationPerformer`). نقش‌های سفارشی، سابقه و گزارش عملکرد فقط‌خواندنی مانده‌اند.
- [x] دسترسی محدود: `LimitedAccess` + `LimitedAccessFilter` (همه‌چیز بسته مگر فهرست مجاز) و `MyDesk/Week|Followups|CompleteFollowup`. هیچ مبلغ، شماره تماس، یادداشت دفتر یا عنوان آزاد پروژه برگردانده نمی‌شود (`MyDeskText`، تست `MyDeskTextTests`). `Week` در هر شیفت سالنِ فرد، نوبت‌های کنسل‌نشده همان سالن و ساعت را هم برمی‌گرداند (`shifts[].appointments`).
- [x] ویرایش نوبت تیم تایم را فقط وقتی از شیفت بازسازی می‌کند که تاریخ، ساعت، سالن یا مدت عوض شده باشد (قبلا با هر ویرایش تیم و دستمزد پاک می‌شد).
- **تغییر API (ناسازگار، با فرانت هم‌زمان منتشر شود):** حذف `ExecutionRole/*`، `ExecutionPerformance/Correct` و فیلدهای `executionAssignments` و `executionAssignmentSuggestions`. `User/GetAllDesignSupervisors` و `GetAllEditorSupervisors` یک نسخه لیست خالی می‌دهند و `Project/PrepareStatusTransition` برای صفحه‌های از قبل باز، پاسخ خالی می‌دهد؛ نسخه بعد حذف شوند. جدید: `User/GetByRole?role=`، `isTeamColumn` و `available` در `Role/GetAllRoles`.
- تست نهایی: 1266 تست واحد پاس؛ تست‌های Integration مربوط روی SQL Server 2022 پاس؛ همه مهاجرت‌ها از صفر اجرا شدند.
- [ ] مرحله ۴ (رد ورود کسی که فقط نقش None دارد) و پورسانت: عمدا انجام نشده.

## حقوق و پورسانت پرسنل، مرحله ۱ و ۲ – 2026-12-28 (منتظر stage)
- [x] مبلغ حق‌الزحمهٔ تیم در `Project/Get` فقط برای مدیر و منشی برمی‌گردد و ذخیرهٔ دیگران آن را عوض نمی‌کند. `noPay` اضافه شد (صفر عمدی). شناسهٔ آلبوم با ذخیره ثابت می‌ماند.
- [x] امکان `staff-pay` برای هر آتلیه، صفحه‌های ۴۲ و ۴۳، `StaffPayController` (فقط مدیر): تاریخ شروع، مرحلهٔ پایان، نرخ نقش/شخص/نوع پروژه با تاریخ، پله، درصد، حقوق ثابت، حساب زندهٔ ماه، فهرست کارهای ناقص، خروجی اکسل.
- [x] کنترلرها و کدهای قبلی Commission حذف شد (پوسته‌های وابسته به نقش‌های اجرایی). جدول‌ها دست نخورده‌اند.
- **تغییر API:** `fee` برای نقش‌های غیر از مدیر و منشی `null` است؛ `Commission*` حذف شد. فرانت هم‌زمان منتشر شود، اول بک‌اند.
- [ ] مرحله ۳: تأیید و قفل ماه، اصلاحیه، مساعده، ثبت پرداخت در هزینه‌ها، «حساب من» (میز کار من و MyDesk).
- [ ] مرحله ۴ (فقط اگر مدیر محصول بخواهد): کسر بابت کار برگشتی.

## نقش‌های قابل افزودن توسط مدیر سامانه – 2026-12-29 (منتظر stage)
- [x] ستون `Role.RequiresActivation` (مهاجرت `PlatformRoles`)؛ فهرست نقش‌ها، ستون تیم و فعال‌سازی از جدول خوانده می‌شود، نه از enum.
- [x] `PlatformRole/List|Save|Delete|OfTenant|SetForTenant` (فقط مدیر سامانه): ساخت نقش، همه یا مشتری‌های انتخابی، کنار گذاشتن. نقش استفاده‌شده حذف نمی‌شود.
- [x] نقش افزوده‌شده ورود ندارد (`LoginRoles.CanOpen`) و در ورود پشتیبانی هم نمی‌آید؛ حقوق آن کارت `Time` با واحد «هر کار» یا درصد است.
- **تغییر API:** `Tenant/GetFeatures` و `SetFeature` دیگر نقش‌ها (`role.*`) را ندارند؛ `User/GetByRole?role=` نام نقش را می‌گیرد (نام‌های قبلی همان‌اند)؛ `Role/GetAllRoles` فیلد `isCustom` دارد. اول بک‌اند منتشر شود.

## حذف «ابطال پرداخت» – 2026-12-29 (منتظر stage)
- [x] تصمیم مدیر محصول: پرداخت فقط «عودت» یا «حذف» دارد. `VoidPaymentCommand`، `VoidRules` و `Transaction.BuildVoid` حذف شد. دکمهٔ آن از 2026-12-11 در فرانت نبود.
- **تغییر API (ناسازگار):** `POST /Pay/Void` حذف شد؛ هیچ صفحه‌ای آن را صدا نمی‌زد.
- ستون‌های `IsVoided`، `VoidReason` و `VoidOfTransactionId` می‌مانند: برگشت چک همچنان با آن‌ها ثبت می‌شود و ردیف‌هایی که قبلا دستی باطل شده‌اند با همان وضعیت دیده می‌شوند.

## گزارش‌های مدیریتی، بازنویسی – 2026-12-30 (منتظر stage)
تصمیم مالک: یک صفحه با خلاصه، مالی، پروژه‌ها، نوبت‌ها و پرسنل؛ دسترسی فقط با تیک صفحه در «دسترسی منوها»؛ هر کس صفحه را دارد همه‌چیز را می‌بیند.
- [x] مسیرهای قبلی `/Report/{Invoices|Payments|Expenses|Appointments|Production|Cheques|Tracking|Lookups}` حذف شدند (**تغییر ناسازگار API**؛ فقط همین صفحه از آن‌ها استفاده می‌کرد). مسیرهای تازه: `Options, Summary, Finance, Projects, Appointments, Staff, Rows, ProjectProfit, Export`.
- [x] `Cost.ProjectId` (اختیاری) با migration `CostProjectAndReportsPage`؛ `GET /Cost/Projects?search=`. پروژه‌ای که هزینه دارد تا خالی شدن پروژهٔ آن هزینه پاک نمی‌شود.
- [x] صفحهٔ 49 `ManagementReports.aspx` در `base.Page`؛ به هیچ منشی از پیش داده نمی‌شود.
- [x] سود پروژه: فاکتورها منهای دستمزد (نرخ‌های حقوق، وگرنه مبلغ تیم پروژه)، تجهیزات و هزینه‌های وصل‌شده. کمبودها با متن گفته می‌شود.
- بررسی: تست واحد، تست یکپارچه روی SQL Server واقعی (همهٔ عددها و فهرست‌ها، جدایی مجموعه‌ها) و صفحهٔ واقعی با API واقعی در مرورگر.
- [ ] گزارش مشترک همهٔ مجموعه‌ها برای مالک سامانه (بعد از تأیید این مرحله).
- [ ] سرعت روی دادهٔ بزرگ یک مجموعهٔ واقعی سنجیده نشده است.
