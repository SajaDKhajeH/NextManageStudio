# Studio Backend — Architectural Constitution

ASP.NET Core 8 Web API · Clean Architecture + CQRS (MediatR 12) · EF Core (SQL Server) + Dapper · multi-tenant · Serilog.
Remediation work is tracked in `CRITICAL_FIXES_TRACKER.md` (source: `ARCHITECTURE_AND_CODE_AUDIT.md`).

## CLI Commands

```bash
dotnet build Studio.sln -nologo -v q            # must stay at 0 errors
dotnet test  Studio.sln                         # tests/Studio.UnitTests (xUnit); no DB needed
STUDIO_INTEGRATION_DB="<conn>" dotnet test Studio.sln --filter "FullyQualifiedName~Integration"   # opt-in, real SQL Server
dotnet list Studio.sln package --vulnerable --include-transitive   # must stay clean
dotnet run --project Studio.Api                 # Development: Database:MigrateOnStartup=true
# EF tool is a local tool pinned in Studio.Api/.config (8.0.33) → run from Studio.Api:
cd Studio.Api && dotnet tool restore && dotnet tool run dotnet-ef migrations add <Name> -p ../Studio.Infrastructure.Persistence -s .
```
Package versions live ONLY in `Directory.Packages.props` (Central Package Management, .NET 8 LTS line).

## Solution & Layer Map

| Project | Responsibility | May reference |
|---|---|---|
| `Studio.Shared` | Cross-cutting primitives: constants, attributes, tenancy context, request/setting DTOs, extensions. No logic with side effects. | — |
| `Studio.Domain` | Entities, value objects, enums, domain events, domain exceptions, specifications. Pure C#. | Shared |
| `Studio.Application` | Use cases as MediatR Commands/Queries under `Features/<Area>/{Commands,Queries}/<UseCase>/`, validators, pipeline behaviours, `Result<T>`, ports (`Common/Interfaces`). | Domain, Shared |
| `Studio.Infrastructure` | Adapters for external systems: payment gateways, SMS, FTP, Excel, tenancy resolution, current user, background workers. | Application, Shared |
| `Studio.Infrastructure.Persistence` | `StudioDbContext`, EF configurations, interceptors, migrations, `StudioUnitOfWork`, Dapper readers/repos, seed. | Application, Domain |
| `Studio.Api` | Composition root + HTTP: controllers, auth/JWT, CORS, rate limiting, exception → HTTP mapping. | Application, Infrastructure, Persistence |

Dependency flow: `Api → Infrastructure/Persistence → Application → Domain → Shared`. Never the reverse.
Only `Studio.Api` (composition root: `Program.cs`, `ConfigureServices.cs`) may know concrete Infrastructure/Persistence types.

## Architectural Guardrails (Non-Negotiable)

### Separation of concerns
- Controllers are thin: bind → `mediator.Send(...)` → map `Result<T>` to HTTP via `ResultExtensions`. No LINQ, no `DbContext`, no `IStudioUnitOfWork`, no business rules, no credential checks in controllers.
- Business rules live in Domain entities/domain services or Application handlers — never in middleware, filters, or interceptors (those are safety nets only).
- Domain has no EF Core, ASP.NET, Dapper, or HTTP references. Do not add DTOs to `Studio.Domain/Dtos` — new DTOs go in Application (`Dtos/` or the feature folder).
- Infrastructure implements Application ports (`Common/Interfaces`). Application never references Infrastructure.
- **Accepted current state:** Application talks to EF via `IStudioUnitOfWork` (exposes `DbSet<T>`). Do not add new DbSets casually; for an aggregate you are refactoring, prefer a focused repository port (`IScheduleRepository`, …) — see tracker MAJ-01.

### Result / error pattern
- Expected failures (validation, not found, conflict, forbidden, business rule) → return `Result<T>` from `Studio.Application/Common/Result.cs`. Do not throw for control flow.
- Exceptions are for truly exceptional/infrastructure failures only; they are converted to RFC 7807 `ProblemDetails` by a single global `IExceptionHandler`.
- Never return `exception.Message`, stack traces, SQL, or tenant/resolution details to clients outside Development.
- One mapping point from failure type → HTTP status (no ad-hoc `StatusCode(500, ...)` in controllers).

### Dependency injection
- Lifetimes: `DbContext`, UoW, repositories, handlers' collaborators touching request state → **Scoped**. Stateless, thread-safe services → **Singleton**. Never inject a Scoped service into a Singleton or a hosted service; hosted services create a scope per unit of work via `IServiceScopeFactory`.
- Singletons that need request state must read it through `IHttpContextAccessor` at call time (as `TenantService` does) — never cache it in a field.
- Never call `services.BuildServiceProvider()` during registration, and never do I/O (DB, HTTP) while registering services.
- Configuration via Options pattern: `services.AddOptions<T>().Bind(section).ValidateDataAnnotations().ValidateOnStart()`, consumed as `IOptions<T>`/`IOptionsMonitor<T>`. No `configuration["X:Y"]` string lookups inside services, no hardcoded values, no `?? ""` fallbacks for required settings — fail fast at startup.
- Secrets (JWT key, connection strings, gateway keys) come from user-secrets / environment / secret store, never from committed `appsettings*.json` for non-dev environments.
- Register via each layer's `ConfigureServices.Register*Services()` extension; `Program.cs` only composes.

### Data access (EF Core / Dapper)
- Reads: `AsNoTracking()` + explicit `Select` projection to a DTO. Never return entities from handlers to the API.
- Avoid N+1: no per-row queries inside `Select`/loops/sort keys; use joins, grouped subqueries, or a pre-aggregated column.
- One command = one transaction = one `SaveChangesAsync` where possible. If multiple saves are unavoidable, wrap in an explicit transaction owned by the UoW. Dispatch domain events only after commit.
- Concurrency-sensitive invariants (e.g., no double booking) must be enforced by the database (unique/filtered index, `rowversion`, or locking) — not by check-then-insert alone.
- Dapper connections: `await using var conn = await factory.CreateOpenConnectionAsync(ct);`. Never `.Result`/`.GetAwaiter().GetResult()`/`.Wait()`.
- Always propagate `CancellationToken`. Use `DateTime.UtcNow` for new audit/time logic.

### Multi-tenancy (security-critical)
- Every tenant-owned entity derives from `BaseTenantEntity`; tenant filters must evaluate the **current request's** tenant at query time (DbContext instance member), not a value captured at model build.
- Persistence interceptors must reject (not silently fix) cross-tenant writes.
- Tenant identity for authorization comes from validated credentials (JWT claim / API key), never from client-controlled `Origin`/`Host` headers alone.
- Raw Dapper SQL against tenant tables must include an explicit `TenantId = @TenantId` predicate.

### Cross-cutting
- Global exception handling: `IExceptionHandler` + `AddProblemDetails()`; the MVC `CatchExceptionFilterAttribute` must not duplicate that responsibility.
- Validation: FluentValidation validators auto-registered from the Application assembly, executed by `ValidationBehaviour<,>`; validation failures surface as `400 ValidationProblemDetails`.
- Logging: inject `ILogger<T>`, message templates with named placeholders (`"Tenant {TenantId} ..."`), no string interpolation, no `Console.WriteLine`, never log passwords/tokens/OTPs.
- Security: HTTPS redirection + HSTS outside Development, security headers (`X-Content-Type-Options`, `X-Frame-Options`/CSP `frame-ancestors`, `Referrer-Policy`), rate limiting on auth/OTP endpoints, `[Authorize]` by default with explicit `[AllowAnonymous]`, policy-based authZ (`[Authorize(Policy = ...)]`) instead of comparing user IDs/magic constants.
- Auth: passwords hashed with `IPasswordHasher<T>` (PBKDF2) or Argon2id; JWT lifetime from options, UTC, short-lived.

## Architecture State (after 2026-11-05 remediation — build on these, do not re-invent)

| Concern | Where it lives | Rule |
|---|---|---|
| Errors | `Api/ExceptionHandling/*` (`IExceptionHandler` → ProblemDetails) | Never write error bodies by hand; never leak exception text outside Development |
| Result → HTTP | `Application/Common/ErrorType` + `Api/Extentions/ResultExtensions.ToStatusCode` + `Filter/ResultHttpStatusFilter` | Use `Result.NotFound/Conflict/Forbidden/Unauthorized/Invalid`; HTTP mapping gated by `ApiResponses:MapFailuresToHttpStatusCodes` (frontend is ready for `true`) |
| Config | `*Options` classes (`Api/Options`, `Persistence/Options`) with `ValidateOnStart` | New settings = new options class; no `configuration["…"]` |
| Tenant reads | `StudioDbContext.QueryFilters.cs` (instance-member filters, one shared model) | Never capture a tenant id in a local/argument inside a filter |
| Tenant writes | `Persistence/Interceptors/TenantIntegrityInterceptor` | Cross-tenant work only via `uow.UseTenant(id)` |
| Tenant lookup / CORS | `ITenantDirectory` (cached Dapper) + `Api/Cors/TenantCorsPolicyProvider` | No I/O during service registration |
| Auth tokens | `Api/Helpers/JwtTokenHelper` (claims in `Shared/Constants/StudioClaimTypes`, incl. `TenantId`) + `Api/Middlewares/UserValidationMiddleware` | Tokens are tenant-bound; session validity via `ValidateUserSessionQuery` |
| Staff roles and login scope | `Domain/Enums/LoginScope`, `Application` `LoginRoles`, `RoleActivation`; `Api/Authorization/LimitedAccess` + `Filter/LimitedAccessFilter`; `MyDeskController` | Photographer and Videographer sign in to `MyDesk.aspx` only: every endpoint is refused unless `LimitedAccess` lists it (a unit test guards the list). Roles with `RequiresActivation` need the studio feature `role.<name>`; only adding is refused, stored rows stay. Which roles exist, their team column and activation are read from `base.Role` (`RoleActivation.AvailableAsync`), not from the enum: the platform admin adds roles (`Features/Roles/Platform`, `PlatformRoleController`, id ≥ `RoleExtentions.FirstCustomId`, name `custom<id>`). An added role has no enum member, never opens a login (`LoginRoles.CanOpen`) and is paid by the simple `Time` card; a used one is retired, never deleted. `Role.IsTeamColumn` is only the default: the platform admin picks the team columns per studio (`TenantFeature` key `team.<name>`), so read them through `RoleActivation.TeamAsync`. Designer, Editor and Admin on a project team are paid only a typed amount (`StaffPayCatalog.TeamPayIsTypedOnly`). Execution roles are retired: keep their tables, build nothing on them. Design: `docs/roles-instead-of-execution-roles-design.md` |
| Access to a menu page | `Api/Filter/RequirePageAttribute` + `CanOpenPageQuery` | `[RequirePage(Pages.X)]` on writes that belong to one page: admin always, others by their role's `Permission` row, else 403 |
| Staff pay | `Application/Features/StaffPay/*` (pure engine + rates/month/exporter), `Api` `StaffPayController`, pages 42/43, feature `staff-pay` | Admin only. Computed live, nothing is stored as paid yet. A work without a rate or a count is an issue, never a silent zero. Rates have a start date; add a row, never edit one. Team fees are returned and accepted for Admin and Secretary only; `NoPay` = zero on purpose, empty/0 = by the rates |
| Customer panel | `Application/Features/CustomerPanel` (`GetCustomerPanelQuery`), `Authentication/CustomerSessions`, `CustomerFamily`, `Api` `CustomerPanelController`; sessions in `CustomerSession` through `ICustomerSessionStore` | The family comes from the token (`CustomerFamily.Of`), never from the request. Tags of a customer and staff notes never reach a customer, not even inside a response. Every customer token names a live session (`UserValidationMiddleware`); logout revokes it. The address in SMS texts is `CustomerPanelLink` |
| A customer's name as a link to their file | `Application/Features/CustomerProfile` (`ICustomerProfileAccess`, `GET CustomerProfile/Access`) | Only Admin, and Secretary with page 40 (on by default); never another role, not even with a `Permission` row (owner's decision). A list that shows a customer's name returns `FamilyId` too; a list that designers and editors read returns it only when `CanViewAsync` says yes (`CanViewCustomerProfile`) |
| Project photos for the customer | `Application/Features/ProjectPhotos`, `ITenantFileStorage` → `Infrastructure/Services/FileUpload/FtpTenantFileStorage`, `Api` `ProjectPhotoController`; tables `ProjectPhotoFile`, `TenantStorage`; feature `photo-upload` | Each studio has its own FTP account; the path always comes from `StorageConnection.Root` (tenant id) and the password is never returned or logged. Images leave only through the API with a token. Every customer read passes `CustomerPhotoGate` (own family, and nothing at all while they must settle). Light JPEGs only; quota is reserved under a lock |
| Money unit of a studio (toman/rial) | `Application/Features/Tenants/MoneyUnit`, `Persistence/Repositories/MoneyUnitStore`, table `MoneyUnitChange` | Platform admin only. A change of the unit changes no number; amounts are converted only by `Tenant/ConvertMoney`, once per change, all or nothing. A new amount (column, JSON or text) must be added to `MoneyUnitStore` |
| Management reports | `Application/Features/Reports` (`ReportRules`, pure `ProjectProfitCalculator`, `ReportBuilder`, port `IReportReader` → `Persistence/Repositories/ReportReader*`), `Api` `ReportController`, page 49, export `ReportExporter` + `ExcelSheets` | Access is the page tick only (`[RequirePage]`), and it opens everything, wages included (owner's decision): no access per section. Sales = invoices by date, after discount, without tax; received = by pay date; refunds subtracted. A project belongs to the period of its first invoice. A cost that is not recorded is a `Missing` text, never a silent zero. A figure and its list (`ReportList`) come from the same query. `Cost.ProjectId` links an expense to a project; the same money must not be typed twice |
| Work per time on the preparation boards | `Application/Features/ProjectWorker/ProjectWorks`, `Queries/GetWorkerProjectTimes`, `Command/SetWorkDone`; `IProjectWork` | A photo/album/film row is done by its own `DoneAtUtc`, else by the project's step. Who sees which row: `ProjectWorks.VisibleTo`. In staff pay a worker's move of a shared card speaks only for their own rows (`PayCalculator.SpeaksFor`) |
| Steps of the preparation boards a user may use | `Application/Features/ProjectWorker/StepAccess` | «مشاهده» of a step is the only access (owner's decision): who sees it moves cards out of it both ways. A step without a stored tick is open to who has another step of that board. `DataPermission.CanGoNext/CanGoPre` are not read |
| Preparation work that goes back | `Application/Features/ProjectReturns` (`ProjectReturnRecorder`, `IProjectReturnStore`), `Api` `ProjectReturnController`; tables `ProjectReturn`, `ProjectCorrection` | Only the three preparation boards (owner's decision): they send `return` with a step back and the recorder writes it in the command's own save (`AddAsync`, else `MovedForwardAsync`; a finished project: `ProjectFinishedAsync`). The project list and form move back without it. The office must say whether it is a correction; a designer or editor gives only the reason. A project with an open correction is on the board of that work in any status. Rows are never deleted: they are the count. Staff pay does not read them |
| What the staff did on a day («کار پرسنل») | `Application/Features/StaffDay` (`StaffDayBuilder` pure, port `IStaffDayReader` → `Persistence/Repositories/StaffDayReader`), `Api` `StaffDayController`; edits: `Persistence/Interceptors/StaffEditInterceptor` + `Persistence/StaffEdits/*`, tables `StaffEdit`, `StaffEditField` | Admin only (owner's decision: not a secretary, whatever their permissions). Nothing is stored for the page except edits and deletions: the interceptor writes the values before and after in the save of the change, for staff only, never for a customer, a job or a flow. A new field people can change on an invoice, payment, expense, appointment, project, customer or follow-up needs a line in `StaffEditCollector`; statuses and steps come from `ProductionTransition`, cheques from `ChequeHistory`. What the system does in somebody's name (website leads, flows, online payment) is not their work |
| Passwords | `IPasswordHasher` port → `Infrastructure/Services/Security/Pbkdf2PasswordHasher` | Never compare/store/return raw passwords |
| Public demo | `Application/Features/Authentication/DemoOptions` (`Demo:Enabled`, only in the demo server's own `appsettings.Production.json`) | Shared accounts: two-factor off (`TwoFactorService.Enabled`), password change/recovery/`User/Update` password and `Session/RecentSignIns`/`List`/`Revoke`/`RevokeAll` refused, no forced password change at sign-in. Booking-website `otp/send` sends no SMS and returns the code (`data.demoCode`). `Session/Options` says `demo`; the frontend (`studio-v3/demo-mode-v1.js`) marks every page |
| Public rate limits | `Api/Extentions/RateLimitingExtensions`, `ClientAddress`, `Filter/PublicTenantRateLimitAttribute` | The middleware limiter runs before tenant resolution: partition by address only, never by request text. Per-tenant budgets go in a filter |
| Booking website API | `Api/Controllers/Site/SiteBaseController` (`api/site/*`) | Plan: `../BOOKING_WEBSITE_PLAN.md`. Every controller derives from it (feature `booking-website`, policies `SiteRead/SiteOtp/SiteSubmit`); phase 2 is done (holds, OTP, submit, gateway); the static site lives in `../website` (own repo). `GET bootstrap` additions are additive only (`phone`, `instagram` = a checked plain handle). Background jobs that need a studio run under `TenantService.RunAs(tenant)`; gateways take an optional `TenantId` on `PGBeginRequest/PGVerifyRequest` |
| Requests of the studio's own website | `Application/Features/Site/Leads/*`, `Api/Controllers/Public/SiteLeadsController` (`POST api/site/leads`), table `SiteLead` | Server to server: `[RequireApiKey]`, so `x-api-key` only, never `Origin`, and not a key that follows from the domain. Like `SiteBookingAddressController` it is under `api/site` without deriving from `SiteBaseController`. Answers real status codes whatever `ApiResponses` says, because the website drops a request at any 2xx. Idempotent by the website's id. Never edits an existing family (the mobile is unproven). Creator = person in charge (setting `WebsiteLeadAssigneeUserId`, else first active secretary, else admin): lists join the creator within the studio |
| Address of the booking website | `Tenant.BookingUrl`; rules in `Application/Features/Tenants/TenantAddressRules`; `GetBookingAddressQuery` + `Api/Controllers/Public/SiteBookingAddressController` (`GET api/site/booking-address`, by API key) | Tenant lookup for `api/site`, CORS, the return from the deposit gateway and the activation checklist read `BookingUrl`, never `WebsiteUrl`. `WebsiteUrl` is the studio's own website: shown to people, allowed in CORS, decides nothing |
| Website staff side | `Application/Features/Site/Admin/*` (`SiteRequestAdmin`, `SiteSettingsAdmin`, `SiteCatalogAdmin`), `Api/Controllers/SiteRequestsController`+`SiteAdminController`, pages 47/48 | Approve/reject move status under `ScheduleDepositLock` in a transaction and reuse `CreatePaymentCommand`; activation is refused server-side until the checklist's essentials pass; new actions go in `ImpersonationAccess` |
| First setup of a studio | `Application/Features/Onboarding` (`OnboardingSteps`), `Api/Controllers/OnboardingController`, page `GettingStarted.aspx` | Admin only. Done/not done is read from the studio's data, never ticked by hand. The page owns the texts, matched by step key: a new step needs both sides. Values of the simple lists of a new studio: `TenantCreatedSeedData.GetSimpleLists` |
| FAQ of the panel | `Application/Features/Help/Faq/*` (`PersianSearch`, `FaqRules`), `Api` `FaqController`, `Panels/Admin/FaqAdmin.aspx` | Platform-wide, edited by platform admins per environment; `Persistence/Seed/FaqSeed` is frozen with its migration. A question without an answer is a `SupportTicket` with `Kind = Question`, not a table of its own. New everyday words go in the item's `Keywords`, general synonyms in `PersianSearch` |
| Website SMS | `Application/Features/Site/SiteSms.cs` (`SiteSmsPlan`, `SiteSmsStager`, `DeliverSiteSmsCommand`), `Infrastructure/BackgroundServices/SiteSmsWorker`, table `SiteSmsOutbox` | Stage rows in the booking's own transaction; never send from handlers; texts live on `SiteProfile` (null = default, empty = off); separate from the old `NotificationSchedule` queue. Alert `site_request_unreviewed` lives in `AlertCatalog` (keep the frontend `alert-engine.js` list and the catalog test count in step) |
| Transactions / races | `IUnitOfWork.ExecuteInTransactionAsync`, `AcquireExclusiveLockAsync` (`sp_getapplock`), `ScheduleBookingLock` | Check-then-act on shared resources runs under a lock in a transaction; dispatch domain events after commit |
| Dapper | `ISqlConnectionFactory` → `DbConnection` | `await using`; explicit `TenantId = @TenantId` predicate |
| SMS transport | `ISmsSender` → `Infrastructure/Services/Sms/SupportChannelSmsSender` (Kavenegar behind it) | Every SMS goes through `ISmsSender`. `Sms:RedirectToSupportChannel` = true (stage only, in the server's own `appsettings.Production.json`) sends all of them, OTP included, to the error-report chat; a failed redirect never falls back to Kavenegar |
| Appointment SMS | `Application/Features/Schedules/Notifications/*` (`IScheduleNotifications`, `ScheduleNotificationPlan`, `ScheduleNotificationDelivery`, `ScheduleMessageCatalog`) | Stage `NotificationSchedule` rows inside the command's transaction; never send from handlers/events. Messages are identified by `NotificationSchedule.TemplateKey` and configured **only** per `Schedule.PhotoTopicId` in `ProjectTypeNotificationTemplate` (defaults in `ScheduleMessageCatalog`) — never read the global `NotificationTemplate` for them |
| Flows (روندها): what happens by itself | `Application/Features/Flows` (`FlowRules`, `FlowProcessor`, `FlowSubject`, `FlowSmsDelivery`, `FlowAdmin`, port `IFlowStore`), `Persistence` `FlowEventInterceptor`+`FlowStore`, `Infrastructure/BackgroundServices/Flows`, `Api` `FlowController`, page 50; tables `Flow`, `FlowAction`, `FlowEvent`, `FlowRun` | The interceptor writes a `FlowEvent` in the save of the change, only while the studio has a flow that is on; the worker runs it as that studio, one transaction per event. Never start a flow from a handler. What a flow changes starts no other flow (`FlowScope.Running`). A card that goes back undoes the run, unless somebody chose another status meanwhile. Two flows that could put one project in two statuses are refused on save (`FlowRules.Contradicts`). SMS rows carry `NotificationSchedule.FlowActionId`, wait ~10 minutes and are resolved when due (worker and queue preview share `FlowSmsDelivery`). Alerts of flows live in the Alert Center with `Condition = "flow"`, no rule |
| Customer SMS of a preparation step | `Application/Features/Flows`; `StepSmsRules` keeps the shared keys | An action of a flow since 2026-12-31; the step templates only keep the old texts. Never for the first step of a board; once per project unless `Repeat` |
| Project staff SMS | `Application/Features/Projects/Notifications/*` (`IProjectNotifications`) | Same staging pattern; only `FailedProjectEvent` stays a post-commit event |
| Alert Center V2 | `Application/Features/Alerts/*` (`AlertCatalog`, `AlertReadyRules`, `AlertReconciler`, `AlertEvaluationService`, `Notifications/*`), `Persistence/Repositories/AlertStore`+`AlertSourceReader`, `Infrastructure/BackgroundServices/Alerts/*` | Full record in `ALERT_CENTER_V2.md`. Open to every studio but **off** until its manager switches it on; ready-made rules never send SMS and never start by themselves (owner's decision). Designer/Editor see only alerts of their own work (`AlertViewer.OwnOnly`). One tenant lock (`AlertLocks.For`) for rule/settings saves and evaluation; read time columns only through `AlertTime`; SMS only through the alert outbox → `ISmsSender` |

Open gaps: MAJ-01 (focused repositories instead of `DbSet` exposure), transactional outbox (MAJ-02 full), `Nullable` disabled in Domain/Application.

## Release notes («به‌روزرسانی‌ها») — add a draft after every task
**Rule:** when you finish any task that changes what studio staff see or do (backend **or frontend**), add its release note in the same
task, without being asked, as a new migration in this repo. The same applies when the user asks to prepare a release: cover the commits
of both repos that have no note yet. Short, general Persian for studio staff, not commit subjects; leave out security fixes and internal
work (then no migration).
1. `cd Studio.Api && dotnet tool run dotnet-ef migrations add ReleaseNotes_<yyyyMMdd>_<Topic> -p ../Studio.Infrastructure.Persistence -s .`
   Check that `StudioDbContextModelSnapshot.cs` is unchanged and the new `Up` holds no schema operations; otherwise there is a pending
   model change that belongs in its own migration first.
2. In `Up`, call `ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(y, m, d), (category, area, title, description), …)`.
   Never `Add` (it is frozen for the one migration written before the `Key` column existed). Leave `Down` empty: the product manager
   edits the rows. Titles of one day must differ (the item's `Key` is a hash of day + title).
3. `dotnet test Studio.sln` checks the texts and the keys.

**One set of notes for stage and production.** Stage is the master:
- The migration only decides *which* notes exist: it reaches production only when the code is merged to `main` and deployed, so notes of
  unreleased work never show up early.
- The product manager reviews, edits and publishes on stage (`Panels/Admin/ReleaseNotesAdmin.aspx`). Production then copies text, category,
  area, order and status of the items it has, matched by `ReleaseNoteItem.Key` (`ReleaseNoteSynchronizer`): once after start-up (20 s),
  every 15 minutes (`ReleaseNoteSyncWorker`) and on the page's «همگام‌سازی همین حالا» button. It never creates items or changes dates;
  an item added by hand on stage stays on stage. Unreachable stage = nothing changes, a warning is logged.
- Production refuses `Create`, `Item` and `SetStatus` (the page is read-only there): edit on stage only.
- Server configuration (`appsettings.Production.json`, never committed; without it each environment manages its notes alone as before):
  stage `ReleaseNotes:SyncKey` = long random value (≥ 32 chars); production the same `ReleaseNotes:SyncKey` plus
  `ReleaseNotes:Source:BaseUrl` = the stage API (https; the key is sent in the `X-Release-Sync-Key` header of `GET ReleaseNote/Export`,
  which answers 404 unless the environment is a configured master, 401 for a wrong key, and is rate limited).
- Migrations run on startup only while `Database:MigrateOnStartup` is true on that server.

The note reaches the database only once the backend is deployed, also for a frontend-only change. Merge backend and frontend to `main`
together: the gate is the backend merge, so a note the product manager already published on stage would otherwise appear on production
before its feature does. Rollout order: push the backend to stage (the `Key` migration runs) → set `SyncKey` on stage → after the merge set
`SyncKey` + `Source:BaseUrl` on production. Before switching production over, review its panel: items written by hand there get a
random key and can no longer be edited, and items written by hand on stage are never copied (the stage form says so).
Never edit an applied migration.
The `base.ReleaseNote*` tables are platform-wide on purpose (no tenant filter).

## Platform admins (tenant management, release notes)
Accounts live in server configuration (`PlatformOptions`): `Platform:Admins[] = { UserName, PasswordHash, FullName }`, in the server's
`appsettings.Production.json` (gitignored) or environment; local development uses user-secrets. `PasswordHash` is the ASP.NET Identity v3
hash (`PasswordHasher<T>`). They sign in on any active tenant's `Login.aspx?admin=1` and get the `SystemAdmin` role: only
`StudioPolicies.PlatformAdmin` endpoints, never studio data (`IsStaff` excludes them). No database row; removing the entry revokes the token.

## Working Rules for Agents
- Read only files related to the current tracker item; use `grep` to locate.
- After each fix: `dotnet build Studio.sln` must succeed with no new errors; update the tracker row (Status + Resolution Notes).
- EF model changes require a migration in `Studio.Infrastructure.Persistence/Migrations`; never edit applied migrations.
- Do not change public API contracts (routes, DTO shapes) without noting it in the tracker as a breaking change.

## Context & Navigation
- For deep architectural questions, complex refactoring, or dependency analysis, refer to `../graphify-out/GRAPH_REPORT.md`.
- Use the map defined in `GRAPH_REPORT.md` to identify which files or modules are relevant to your current task before reading the full codebase.