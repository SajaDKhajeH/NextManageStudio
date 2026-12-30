# Alert Center V2 — backend implementation record

Source spec: `../new-feature/Mahya_Alert_V2_Claude_EN.md` (product manager). Product answers to the open questions:
`../new-feature/Mahya_Alert_V2_Questions_FA.md` + the decisions listed in "Product decisions" below.
Frontend consumer: `AlertCenter.aspx`, `AlertSettings.aspx`, `assets/js/alerts/*`. Status (2026-12-30): **open to every studio, off until its manager
switches it on**. There is no switch in the tenant management and none in `web.config` (the pages are `live` by default).

## Ready-made rules (owner's decisions, 2026-12-30)

`AlertReadyRules` = 17 rules every studio gets, created when the rules tab is opened or before the module is first switched on
(`IAlertStore.AddReadyRulesAsync`, once per studio, under the tenant lock; a kind of alert the studio already has a rule for is skipped). All without SMS.
A studio whose module is already on gets the new ones switched off, so nothing starts by itself.

| Condition | Default | Recipients |
|---|---|---|
| `photo_due`, `video_due`, `album_due` | 2 days before the delivery date | Admin, Secretary, the person of the work |
| `photo_overdue`, `video_overdue`, `album_overdue` | from the day after it (Important, shows days late) | the same |
| `project_no_due` | 1 day after the project was registered | Admin, Secretary |
| `project_correction` | at once | Admin, Secretary, the person of the work |
| `project_no_team` | 3 days before the time; off until project types are chosen; one person is enough | Admin, Secretary |
| `project_ready_step` | 14 days in the chosen "ready" step, until `SuccessFinished`; off until a step is chosen | Admin, Secretary |
| `track_overdue` / `schedule_no_deposit` / website request | 1 day / 1 day / 2 hours | Admin, Secretary |
| `finance_debt_last_project` | 30 days after the last project | Admin |
| `finance_cheque_due`, `finance_cheque_overdue`, `finance_cheque_bounced` | 3 days before / after the date / at once (Critical) | Admin |

- Delivery dates are read per photo, film and album row of a time (`AlertProductionReader`). The alert ends when the row is done (`DoneAtUtc`), the project
  reaches the last step of that board, or the date changes (counted anew: the date is part of the occurrence key).
- Day-based conditions (`DayBased`) count studio days (Tehran), not hours. `TypeRequired`/`StageRequired`: such a rule cannot be switched on without a choice.
- Step entry times exist since `ProductionTransition` was deployed; a project that entered its step earlier and has not moved is skipped by `project_ready_step`.
- Not wanted by the owner: "project stays in «آماده برای طراحی و تدوین»", "work without a designer or editor".
- **Designers and editors** (`AlertViewer.OwnOnly`) see and act on alerts of their own work only (`Alert.OwnerUserIds`, `,12,15,`), only of rules sent to
  "the person of the work". They get the menu entry while the module is on; no rules, settings, report or digest.
- Saving a rule or the settings hints the worker (`IAlertEvaluationSignal`), so the effect is visible within seconds.

## Commits (backend, branch `stage`)

| Commit | Content |
|---|---|
| `1a8dcea` | Data model, EF configs, query filters, migration `AlertCenterV2_Foundation`, page seed, `ProductionTransitionInterceptor` |
| `123a776` | Catalog, rule rules, `SaveRule`/`SaveSettings`/`Action`, `Summary`/`Workspace`/`Lookups`, `IAlertStore`, `AlertController` |
| `2bc65e4` | Evaluator + reconciler, source reader, time conversions, evaluation service, worker, dirty-hint interceptor |
| `25c73e0` | Staff SMS: outbox planner, delivery service, quiet hours, daily cap, digest |
| `71d3df1` | Release-note drafts (migration `ReleaseNotes_20261211_AlertCenter`) |

## Product decisions (from the product manager)

- V1 never existed in this backend: no V1 migration; start from zero.
- Production-stage history is recorded **from deployment day**; older records are "unknown" and skipped (never dated by another column).
- Phase 1 = finance (debt), project (status based), tracking, appointments. Photo/video/album are phase 2.
- Tracking complaints / tracking statuses: not supported for now (`track_complaint` unsupported, `trackStatuses` always `[]`).
- Deposit: an active, non-cancelled appointment that **requires a deposit and has none registered**; the grace is measured from the
  appointment's registration time.
- Installments: no source → unsupported.
- Debt = the net balance already shown on the customer-balances page; currency from the tenant's `IsToman` setting.
- Debt age = creation time of the family's latest project that is not deleted and not `IsFailed` (failed = cancelled). A newer project
  resets the age (its id is the alert's occurrence key).
- Turning a rule/category/module off **cancels** active alerts (history kept, not "resolved"); turning it on evaluates only the current truth.
- Time zone `Asia/Tehran` for everyone. Quiet hours **00:00–08:00**. Daily SMS cap **10 per user** (tunable: `AlertSettings.DailySmsCap`).
- SMS text carries **no names or amounts**, only a link to `https://{tenant domain}/AlertCenter.aspx` (our default; not explicitly answered).
- Secretary: view/act needs page permission **AlertCenter (38)**; saving rules/settings needs **AlertSettings (39)**, which the admin can grant
  from the permissions screen. Finance alerts additionally need **CustomerBalances (37)**.

## Data model (`base` schema; all tenant-owned, query-filtered, no soft delete, no FKs to users)

`AlertSettings` (one row per tenant, created lazily with everything off) · `AlertRule` + `AlertRuleScope` (id lists per kind) ·
`Alert` (+ `UX_Alert_ActiveSource`: unique filtered index on tenant + condition + source kind + source id + occurrence key where `Status = Active`) ·
`AlertUserState` (read/snooze per user) · `AlertEvent` (immutable history/audit) · `AlertOutbox` (SMS queue + digest log, unique idempotency key per tenant) ·
`ProductionTransition` (when a project entered a status / photo / video / album stage).

Enums are persisted as `tinyint`: never renumber (`Studio.Domain/Enums/AlertEnums.cs`). Pages seeded: 38 `AlertCenter.aspx` (menu key `alertcenter`), 39 `AlertSettings.aspx` (no menu).

## API (all under `[Authorize(Roles = AllStaffs)]`; real checks in handlers via `IAlertAccess`)

| Route | Notes |
|---|---|
| `GET /Alert/Summary` | counts of the viewer's **authorized** active alerts; unread = unread and not currently snoozed |
| `GET /Alert/Workspace` | `schemaVersion=2`, tab/category/priority/read/q/pageIndex(1-based)/pageSize(≤100); adds `canManage` (not in the spec) |
| `GET /Alert/Lookups` | statuses, project types, track types, users, stages per workflow; `trackStatuses` is always empty |
| `POST /Alert/SaveRule` | validation, overlap conflict, tenant lock, `rowversion` token (`version`), returns the persisted DTO |
| `PUT /Alert/SaveSettings` | all seven category flags, `digestTime` `HH:mm`; off ⇒ cancel alerts + pending SMS |
| `POST /Alert/Action` | `read` \| `accept` \| `snooze` (1–168 h); never resolves; a second accept by another user is a conflict |

Failures are `Result` envelopes (`success:false`, `errorType`); HTTP mapping follows `ApiResponses:MapFailuresToHttpStatusCodes`.

## Evaluation

- Catalog and capability flags: `Studio.Application/Features/Alerts/AlertCatalog.cs` (43 conditions, same keys as the frontend). **Supported now:**
  `finance_debt_last_project`, `finance_debt_amount`, `project_stalled`, `project_ready`, `project_correction` (below), `track_overdue/due/inactive/no_owner/no_next`,
  `schedule_due`, `schedule_no_deposit`, `site_request_unreviewed`, and those of the table above. **Unsupported (reason returned to the UI):**
  - installments (no source), `track_complaint` (no source), `schedule_no_project` (no record of a session really taking place);
  - `project_overdue/due/inactive/no_owner`, `finance_delivered_debt` (no single due date or owner of a project or final-delivery instant in the model);
  - the other photo/video/album conditions (stalled, inactive, no owner …); `project_task_overdue` (legacy).
- `project_correction`: one alert per open `ProjectCorrection` (work sent back for correction, see "Preparation work that goes back" in the tracker). Its rule is
  also created with the settings (`AlertStore.GetOrCreateSettingsAsync`) and by migration `ProjectReturns` for the studios that had settings; migration
  `AlertReadyRules` added the person of the work to the recipients where nobody had changed them. The studio may change or switch it off. The designer or editor named for the work gets the
  notice of the page header (`ProjectReturn/OpenCorrections`), which does not depend on this module.
- `AlertReconciler` / `AlertEvaluator` are pure. Rule choice = highest specificity (stage 8, status 4, project type 2, track status 2, track type 1)
  **before** the threshold; ties at the top rank fire nothing. Thresholds are inclusive; near-due is `0 < remaining ≤ threshold`.
- Resolved = the source stopped matching under the same governing rule. Cancelled = module/category/rule off or changed (fingerprint of
  condition, threshold, amount, scopes), or another rule now governs. A condition whose read failed is left untouched ("unknown ≠ false").
- Escalation / critical / reminder run from first detection and ignore snooze (snooze is per user).
- `AlertEvaluationService`: untracked peek → set-based reads (`AlertSourceReader`) → **tenant lock `alert-rules:{tenantId}`** (shared with
  `SaveRule` and `SaveSettings`) → re-read settings/rules/alerts → cancels/resolves saved first, then creates, then events → queue SMS.
- Worker `AlertEvaluationWorker`: every `AlertEvaluation:IntervalMinutes` (default 5) for all active tenants, plus a 5 s-debounced run for tenants hinted by
  `AlertDirtyInterceptor` (projects, payments, appointments, follow-ups saved). One instance at a time (`WorkerInstanceLock "alert-evaluation"`).
  Config: `AlertEvaluation:Enabled` (default true), `AlertEvaluation:IntervalMinutes` (1–60).
- **Time bases** (`AlertTime`): `CreationTime` is server-local (`DateTime.Now`); appointment/tracking date+time are Tehran wall-clock; transitions and alert tables
  are UTC. A date without a time means the **end** of that day. Never compare a raw column with `DateTime.UtcNow`.

## Staff SMS

Queued inside the evaluation transaction (`AlertNotificationPlanner`, rules with `sms` only): initial, reminder (round-numbered key), escalation, and the
daily digest (once per studio-local date, recorded in the same transaction). `AlertSmsDeliveryService` (called by the worker) re-checks module, category,
rule, alert state, recipient authorization/mobile and snooze (escalations ignore snooze), **defers** during quiet hours and above the daily cap, claims each
row before calling `ISmsSender`, backs off 1/5/15/60 min and fails after 5 attempts (event `NotificationFailed`). Known gap: a crash between a successful
provider call and the "sent" save can repeat that one text after the 10-minute claim window.

## Tests

- `tests/Studio.UnitTests/Alerts/*`: rule rules, engine/reconciler (acceptance #2/#3/#5 boundaries), notifications.
- `tests/Studio.UnitTests/Integration/AlertCenterIntegrationTests.cs` (opt-in, `STUDIO_INTEGRATION_DB`; creates and drops its own database): migration, EF
  translation of every store/reader query, evaluation (create / repeat / resolve / cancel), actions, permissions, SMS queue → quiet hours → cap → send → retry.
  Not covered: two workers running at the same moment (only the lock + unique index protect it), `AlertDirtyInterceptor`, a real SMS provider.

## Checked, and what is left

- Checked 2026-12-30 with the real API, worker and SQL Server 2022 in a browser (admin, secretary, designer, editor; 1440px and 390px; light and dark): the off state,
  the rules, the two choices, switching on, the alerts, their links and actions; no SMS was queued. Also `AlertReadyRulesIntegrationTests`.
- Not done: stage, real data, one real SMS to a controlled number, two workers at the same moment.
- The first switch-on shows the backlog of old unfinished projects.
- A deployment can still close the pages with web.config `AlertCenterMode=disabled` (or show sample data with `demo`).
