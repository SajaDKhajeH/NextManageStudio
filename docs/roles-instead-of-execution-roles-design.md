# Design: responsibilities as user roles, login by role, limited "My Desk"

Date: 2026-12-28 (all decisions D1–D5 and O1–O7 DECIDED; stage 1 redefined in section 10) · Status: **stage 1 in implementation**
Replaces `secretary-executive-responsibilities-design.md`. Commission is now in `commission-policy-design.md`.

Sizes: **S** ≤ 1 day · **M** 2–4 days · **L** 5 days or more. Findings come from reading the code; no database was queried and nothing was run.

## 0. Summary

### Decisions

| # | Decision | Status | Section | Size |
|---|---|---|---|---|
| D1 | Remove the `DesignSupervisor` and `EditorSupervisor` roles, with a cleanup that breaks nothing | **DECIDED** | 2 | M |
| D2 | Photographers and videographers log in to a limited view only: weekly «میز کار من» and their own follow-ups. Enforced on the server | **DECIDED** | 3 | L |
| D3 | No studio-defined roles. Each role is **public** or **requires activation** per studio by the platform admin. Reservation and Photo Selection require activation | **DECIDED** | 4 | M |
| D4 | Drop the "who did this?" prompt on status change | **DECIDED** | 6 | S |
| D5 | A Secretary may grant these roles only with the staff management permission | **DECIDED** | 5 | S |

Other work: three new roles and team columns (M), retiring ExecutionRole (M), other impacts (M), tutorial (M). **Total: L**, released in the stages of section 9.

### Consequences to know before building

1. **A Secretary can never give the new roles to another Secretary or to an Admin.** The existing rule lets only an Admin manage those accounts (`StaffManagementRules.CheckManageUser`), and nobody can change their own roles. If secretaries take reservations or do photo selection, an Admin assigns those roles.
2. **Photographers can reach far more today than the limited view.** Any staff token passes endpoints that have no role restriction, for example everything in `BasicDataController` (including create and delete) and `DashboardController` (including family information). D2 closes this, so ship it first.
3. **Deactivating a role must not lose data.** The existing fee-erasure path (section 7) must be fixed before any column can be hidden.
4. New roles do not become team columns by themselves; the columns are a hard-coded list.

## 1. New roles (size M)

| Id | Name | Title | Login | Mode |
|---|---|---|---|---|
| 12 | `Reservation` | رزرواسیون | None | Requires activation |
| 13 | `Reception` | پذیرش | None | Requires activation (suggested) |
| 14 | `PhotoSelection` | انتخاب عکس | None | Requires activation |

Add them to the `Roles` enum and `RoleSeed`, with a migration. Remove the `[Flags]` attribute from `Roles` in the same change (12 would otherwise read as Photographer | Videographer); a text search found no bitwise use.

Columns still need code in: `project-registration.js` (`TEAM_FRONT_INFO`), `UserController` (one list endpoint per role), `studio-settings.js` (`teamRoleKeys`), `ExecutionOrder.LegacyColumns`, and the role-name map in `Personnel.aspx`. Recommended: an `IsTeamColumn` flag on `Role` and one endpoint `User/GetByRole`, so a later role needs only data. Columns are stored in `ProjectStaff`, so fee and staff SMS work unchanged.

## 2. D1: remove the supervisor roles (size M) — DECIDED

### Why this is safe

Every check I found in backend and frontend pairs a supervisor with the plain role (`Designer` with `DesignSupervisor`, `Editor` with `EditorSupervisor`). The work boards show only own and unassigned items to everyone except Admin and Secretary, so supervisors have no wider view today. The only per-person difference is the page and data permissions on the user-role. So each supervisor becomes a Designer or Editor **and keeps those permissions**.

### Data migration

1. **Count first**, per studio: active supervisor user-roles, how many of those people already have the plain role, and their shift and team rows.
2. For each supervisor user-role: find the same user's Designer/Editor user-role, reactivate it, or create it.
3. Merge `Permission` (pages) and `DataPermission` (steps, project types, statuses) into it: the union. Where a discount limit differs, keep the higher.
4. Repoint `StudioWorkShiftStaff` and `ProjectStaff` rows to the plain user-role, removing duplicates. Before writing the migration, list every foreign key to `UserRole` from the EF model and handle each.
5. Deactivate the supervisor user-roles. **Do not delete them**, or the `base.Role` rows 2 and 9: login history and sessions refer to them. Keep them in `RoleSeed` (removing them would generate a delete of referenced rows) and mark them retired.
6. Open sessions under a supervisor role end at the next request; the person signs in again as designer or editor. Announce this.

### Code cleanup

| Area | Change |
|---|---|
| `AuthRolesConstants` | `DesignTeam` = Designer, `EditTeam` = Editor |
| Role list and assignment | Retired roles are never listed, and assigning one is refused on the server |
| Backend checks | `RoleExtentions`, `PersonnelProfileRules`, `PersonnelProfileSections.Work`, `GetWorkerStepsQueryHandler`, worker-description handlers |
| `User/GetAllDesignSupervisors`, `User/GetAllEditorSupervisors` | Return an empty list for one release (cached pages), then delete. Deleting them also means editing `ImpersonationAccess`, or its unit test fails |
| Frontend | `MasPage.Master` (menu and view rules), `Personnel.aspx`, `tracking-modals.js`, `auth-landing-v3.js`, `r.aspx`, `Login.aspx` (role icon) |
| Keep | The labels in `login-audit-v3.js` and the enum values, so old records still display |
| Docs and tests | `api-authorization-map.txt`, tests that use supervisor roles |

Menus need no data change beyond step 3. Reports that read item assignments use the user id, so history is unchanged. Release backend and frontend together.

## 3. Login scope and the limited view (D2, size L) — DECIDED

### Scope per role

The old yes/no flag becomes three levels, defined in code so no screen or data edit can change them.

| Scope | Roles |
|---|---|
| **Full** | Admin, Secretary, Designer, Editor |
| **Limited** | Photographer, Videographer |
| **None** | Helishot, Crane, PhotographerInHospital, Reservation, Reception, PhotoSelection |

A user who has a full role is offered only full roles at login, so a secretary who also shoots gets no role picker (decided, O1: no). Someone who is both Photographer and Videographer gets no picker either: one is selected automatically, since the view is the same. None-scope roles are never offered to someone who has another login role. This filter applies to login, the role picker, refresh, role switching and the header list.

### Pages

| Page | Content |
|---|---|
| `Login.aspx` | Unchanged; limited roles land on `MyDesk.aspx` |
| `MyDesk.aspx` (new, «میز کار من») | Weekly calendar (Saturday to Friday), follow-ups, password and two-factor settings, sign out |

`MyDesk.aspx` is a **standalone page without `MasPage.Master`**. The master calls settings, menus, notifications and lookups that limited users may not use. Every other staff page redirects a limited user to `MyDesk.aspx` (convenience only; the API is the guard).

### APIs

| Endpoint | Purpose |
|---|---|
| `GET MyDesk/Week?from=` | The caller's project times and hall shifts for 7 days, and the studio name |
| `GET MyDesk/Followups` | The caller's open follow-ups: overdue, today and upcoming. Family name, type and due time only |
| `POST MyDesk/CompleteFollowup` | Record the result |
| `Authentication.ChangePassword` | Own password |
| `Session.Roles`, `Session.SwitchRole`, `Session.List`, `Session.Revoke`, `Session.RevokeAll`, `Session.RecentSignIns` | Own sessions |
| `TwoFactor.Status`, `Setup`, `Confirm`, `Disable`, `RegenerateRecoveryCodes` | Account security (decided, O2: yes). Not `TwoFactor.Reset` |

Sign-in itself is `[AllowAnonymous]` and outside the filter: `Authentication.Login`, `SelectRole`, `VerifyTwoFactor`, `SetupTwoFactorByTicket`, `ConfirmTwoFactorByTicket`, captcha and password-reset actions, `Session.Refresh`, `Session.Logout`.

**Nothing else.** In particular no `PersonnelProfile`, `Track`, `Project`, `Family`, `Dashboard`, `BasicData`, `ShiftSchedule`, `Setting`, `Permission` or `Help` call.

### Server enforcement: deny by default

- One global authorization filter: if the token's role is Limited, the action (`Controller.Action`) must be on a `LimitedAccess` allow-list, otherwise 403. It follows the existing `ImpersonationAccess` pattern, and it covers endpoints with no attribute, `[Authorize]`, `StaffOrCustomer` and `HelpReader` alike.
- A new endpoint is therefore closed to limited users until someone adds it.
- A unit test pins the list and checks that every name on it exists.
- Adding role attributes endpoint by endpoint is **not** enough.
- Every new action, including `MyDesk.*`, must also be classified in `ImpersonationAccess`, or its unit test fails.
- `MyDesk` endpoints take no user id; the caller comes from the token.
- Check SignalR hubs and any static file routes for staff data.

### Calendar rules

- **Project times:** `ProjectStaff` rows of this user as Photographer or Videographer (both, if they hold both). Show date, time, duration, hall, location, project types, family title, own role. No money, no phone numbers, no other staff (decided, O3: family name yes, co-workers no). Exclude deleted and failed projects and times whose appointment is cancelled.
- `ProjectTime.Date` is a Shamsi string with no Gregorian column: query the seven Shamsi dates, after verifying stored values share one format.
- **Hall shifts:** every shift where one of this user's user-roles is listed (`StudioWorkShiftStaff`), matched by `StudioWorkDay.MiladiDate`, days off excluded. Show hall and start/end, and **the appointments booked in that hall during the shift** (decided 2026-12-28), also when the person is not on the project's team: time, family name and project type only. Leave out cancelled appointments, those of a failed or deleted project, and those already shown as the person's own project time. An appointment that overlaps the shift only partly is included. Never call the schedule editor's endpoint, which returns everyone.

### Follow-up rules

- "Related to them" means: an open case whose **latest** entry names them as next responsible.
- The existing "my follow-ups" query returns only due and overdue ones, so `MyDesk` needs its own.
- The existing create and finish commands accept **any** case id. `MyDesk` commands must check inside the transaction that the latest entry still names the caller, and that the entry id the caller saw is still the latest.
- **Complete** = add an entry with a required note, and hand the next follow-up back to whoever assigned it, dated today. The limited user cannot close the case or choose another person (decided, O4).
- **No amounts and no family phone numbers, anywhere (decided 2026-12-28).** The office's notes and the case history are therefore not returned at all: they are free text and may hold either, also in words. The former `GET MyDesk/Followup` endpoint (history and contact number) is removed. The project's own title is free text too and is left out. Runs of four or more digits are dropped from family, project type and follow-up type titles.
- Verify that the "next responsible" list (`User/GetAllUsers`) offers photographers and videographers; otherwise they never receive a follow-up.

### Refusal of non-login users

For users whose roles are **all** None-scope: refuse at login, refresh, password reset and impersonation, and end live sessions (`UserSessionStore.FindUserAsync` and `IsValidAsync`). Message: «نقش شما اجازهٔ ورود به سامانه را ندارد. با مدیر مجموعه تماس بگیرید.»

- Ship it behind a server option, **off at deployment**.
- Before switching on, list per studio the affected users and their last login. Now that photographers and videographers log in, the lockout risk is mainly Helishot, Crane and hospital-photographer holders.
- Admin can always log in, and the last active Admin cannot be removed.

On the Staff page, hide user name and password only when every selected role is None-scope. Keep stored credentials.

## 4. D3: public and activation roles (size M) — DECIDED

| Role | Mode |
|---|---|
| Admin, Secretary, Designer, Editor, Photographer, Videographer | Public (suggested) |
| Reservation, Photo Selection | **Requires activation (decided)** |
| Reception | Requires activation (decided, O6) |
| Helishot, Crane, PhotographerInHospital | Requires activation (decided, O6) |

No studio-defined roles. **Extended 2026-12-29 (product owner):** the platform admin may add roles and give them to all or chosen studios (`Roles.aspx`, `PlatformRoleController`); roles left the «امکانات» list and have their own window per studio. An added role has no login by itself.

- `Role.RequiresActivation` marks the second kind. Activation reuses the existing per-studio features: one `TenantFeatureCatalog` entry per role (`role.reservation`, …). `ManageTenants.aspx` already renders that list.
- **The migration must switch a role on for every studio that already uses it** (any user-role, team row or execution eligibility), or those studios lose it on deployment.
- Not activated: hidden from the role list and pickers; **adding** it is refused on the server; no empty team column.
- Switching a role off deletes nothing. A time that already has rows keeps the column, read-only for adding.
- Depends on the fix in section 7.

## 5. D5: who may grant the roles (size S) — DECIDED

- "Staff management permission" = the actor's user-role has the «مدیریت پرسنل» page (`base.Page` id 2). Today it only controls the menu; add `Pages.Personnel = 2` and check it in `StaffManagementGuard`.
- A non-Admin without it cannot **add or remove** Reservation, Reception or Photo Selection. The check compares the difference between current and requested roles, because assignment replaces the whole set; a Secretary can still edit other roles of someone who already holds one.
- The Staff page hides those choices; the server decides.
- Where to check: `Role/Assign` (`AssignRoleCommandHandler`) is the only staff path I found that writes user-roles; user create and update take no roles. The other writer is new-studio seeding. The D3 "adding is refused" check goes in the same place, and any future path that sets roles needs both.
- "These roles" is read as the three new ones. Decided (O5): the same permission applies to **all** role changes by a non-Admin, not only the three new roles.

## 6. ExecutionRole and D4 (size M)

**D4 — DECIDED:** remove the confirmation dialog and its preparation step (`ExecutionTransition`, `Project/PrepareStatusTransition`; check the latter has no other job). Status changes go straight through.

Retire the rest of the feature: hide the UI, keep the data, drop nothing. First count, per studio, what was entered.

| Data | Action |
|---|---|
| Eligibility for Reservation, Reception, Photo Selection | Create the user role and activate it for the studio |
| Assignments for those three | Copy to `ProjectStaff` with fee 0, skip duplicates, **queue no SMS** |
| Studio-defined roles (D3), activities, history, status mappings | Keep read-only |

Before hiding it, repoint the appointment's **reservation performer** (`IsSelectableReservationAsync`, `ApplyReservationAsync`, form defaults) to holders of the Reservation user role, and make appointment-to-project linking add a team row. Hide the field where the role is not activated; keep stored values.

## 7. Fix first: saving a project can erase team rows (size S)

The form rebuilds the team from the names on screen and skips anyone not in the current dropdown (`project-registration.js:1782`); the server removes rows that were not sent (`SyncCollection`). By my reading (not reproduced), if a person is deactivated or loses a role, or a column is hidden, **the next save removes their rows and fees**. Show stored rows from project data regardless of the dropdown, and preserve them on the server.

## 8. Other impacts (size M)

| Area | Change |
|---|---|
| SMS | The direct path in `MinutelySmsSenderWorker` sends per user-role, so a person in two columns may get two; deduplicate by person |
| Project list, customer profile | Deduplicate a person listed in two roles |
| Shifts | Check the shift picker lists the new roles (only activated ones) |
| Personnel profile | Unchanged for full-scope users; limited users no longer use it |
| Existing Secretary team rows | Stay «منشی»; the data does not say which responsibility was meant |
| Alerts, management reports | No change found |

## 9. Persian in-app tutorial (size M)

Edit `tools/help/author/` (`personnel.js`, `addeditproject.js`; retire or rewrite `personnelperformance.js`), build, check tour targets (a broken target stops deployment), then import and publish in `HelpAdmin.aspx`. Limited users cannot call Help, so `MyDesk.aspx` carries its own short text.

**Staff page — نقش‌ها و ورود به سامانه**
هر نفر می‌تواند چند نقش داشته باشد. مدیر، منشی، طراح و تدوینگر به سامانه دسترسی کامل خود را دارند. عکاس و فیلمبردار فقط «میز کار من» را می‌بینند. بقیهٔ نقش‌ها فقط برای ثبت در پروژه‌ها هستند و نام کاربری لازم ندارند. بعضی نقش‌ها فقط پس از فعال‌سازی برای مجموعه نمایش داده می‌شوند.

- **چرا نقش «رزرواسیون» را نمی‌بینم؟** این نقش باید برای مجموعهٔ شما فعال شود. با پشتیبانی تماس بگیرید.
- **چرا نمی‌توانم این نقش را به کسی بدهم؟** دسترسی «مدیریت پرسنل» لازم است. نقش‌های مدیر و منشی را فقط مدیر تغییر می‌دهد.
- **سرپرست طراحی و سرپرست تدوین کجا رفتند؟** حذف شده‌اند. افراد با نقش طراح یا تدوینگر و با همان دسترسی‌ها ادامه می‌دهند.

**Project form — تیم اجرایی هر تایم**
برای هر تایم، افراد هر نقش را در ستون خودش انتخاب کنید و مبلغ دستمزد را وارد کنید. یک نفر می‌تواند در چند ستون باشد. با ثبت فرد در تیم، پیامک اطلاع‌رسانی مطابق تنظیمات برای او فرستاده می‌شود.

**My Desk (inside the page) — میز کار من**
برنامهٔ هفتهٔ شما، شامل کارهای عکاسی و فیلمبرداری و شیفت‌های سالن، اینجاست. پیگیری‌هایی که به شما سپرده شده پایین صفحه است. برای جزئیات هر پیگیری با دفتر هماهنگ کنید؛ پس از انجام، نتیجه را بنویسید و «انجام شد» را بزنید.

## 10. Release order

**Redefined 2026-12-28.** Stages 1–3 of the earlier plan are merged into one release (stage 1, backend and frontend together). Commission is out of scope for now: `commission-policy-design.md` and commission code are not touched.

| Stage | Content |
|---|---|
| 1 | (a) Team-row preservation fix (section 7), first. (b) New roles Reservation, Reception, PhotoSelection with team columns (`IsTeamColumn`, `User/GetByRole`), `[Flags]` removed; D3 activation per studio in `ManageTenants` (`TenantFeatureCatalog`) with a migration that activates roles already in use; D5 (`Pages.Personnel` needed for any role change, per O5); D1 supervisor conversion; D4; ExecutionRole UI retired and its data migrated without SMS, appointment reservation performer repointed to the Reservation role; SMS deduplicated per person per project time. (c) Login scope in code (Full / Limited / None) applied at login, role picker, refresh, role switch and header. (d) Photographer and videographer login: `LimitedAccess` deny-by-default filter with allow-list and unit test, standalone `MyDesk.aspx`, `MyDesk` APIs of section 3 |
| 4 | Refusal of non-login users (None-scope): deploy switched off, review, switch on. **Not in stage 1** |
| Later | Commission, see `commission-policy-design.md`. **Not in stage 1** |

Each stage needs its Persian release-note migration, tutorial update, a `Constants.Version` bump for changed JS/CSS, and tracker entries for API contract changes.

### Minimum tests

- A photographer token gets 403 on every action outside the allow-list (enumerate all actions).
- A photographer cannot read or complete another person's follow-up, or see another person's week.
- After D1: former supervisors keep the same menus, steps, types and statuses.
- Saving an old project keeps every team row and fee, including a deactivated person and a hidden column.
- A Secretary without the permission cannot add or remove the three roles.
- A studio that used a role before stage 3 still has it.
- One SMS per person per time.

## 11. Open decisions

The earlier version's questions D1–D5 are answered above. Its D6–D8 (when a fee is earned, designer and editor pay, percentages) moved to `commission-policy-design.md`, and D9 (global roles) is replaced by D3.

All open questions are **DECIDED** (2026-12-28).

| # | Question | Decision |
|---|---|---|
| O1 | Should someone with a full role also be able to pick a limited one? | **No** |
| O2 | Do limited users get password change and two-factor settings despite "nothing else"? | **Yes**; they are account security |
| O3 | Show family name, and co-workers, on calendar items? | **Photographers and videographers see the family name, not co-workers** |
| O4 | What does "complete" a follow-up mean? | **As recommended:** record the result and hand back to the assigner; no closing |
| O5 | Require the staff management permission for every role change, not just the three new roles? | **Yes**; every role change by a Secretary needs `Pages.Personnel`, checked on the server |
| O6 | Accept the suggested modes for Reception, Helishot, Crane and PhotographerInHospital? | **Yes**: all four require activation |
| O7 | Should helicopter-camera or crane assignments show on a videographer's calendar? | **No**: photographer and videographer only |
