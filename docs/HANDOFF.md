# Handoff

Lightweight working status. Prefer this file over chat history. Update the sections below when work starts or finishes. Do not duplicate [`ARCHITECTURE.md`](ARCHITECTURE.md) or [`22_Security_Baseline.md`](22_Security_Baseline.md).

---

## Current Status

Cross-Tenant Duplication **v1.1** is **completed** on `July_to_Sept26_DevNSupport` at `88f9d0f` (PR **#92** merge of Skip Already Duplicated). Baseline reports: [`44_CrossTenant_Final_Integration.md`](44_CrossTenant_Final_Integration.md), [`45_SkipExisting_BulkDuplication.md`](45_SkipExisting_BulkDuplication.md).

Cross-Tenant Duplication **relationships** are **completed and published** on `July_to_Sept26_DevNSupport` at `282cfce67a96f0a057cda7553beceb136ef15e50`. The push succeeded at that publication. That historical synchronization statement is not the current repository state. Current committed HEAD is `cursor/FLMX-register-close-and-freight` at `101fa879df80b1d192c8091a61376855727f930b`. Parent `9850cb394d49d2093d219b459797a67cbd97f881` is the pre-SR-040 checkout. Local `July_to_Sept26_DevNSupport` is `ced84665e64240d3a782fb8f3dde0736f0be0aa8`, ahead 2 of `origin/July_to_Sept26_DevNSupport` at `0a14f473f32f35eeeab44d33245831e5baaa9384`. Origin July does not contain approved baseline `6ecd1f485429a6bf643fa50fd83a27f84a565ae8`. Delivered: persistent `dbo.tbl_CrossTenantDuplication` schema, relationship write inside the existing duplication transaction, authorized bidirectional counterpart display on View Vendor / View Customer, and historical labeling when the counterpart record no longer exists. UAT validated. Limitation: Customer-side R7 (no counterpart shown without access to the counterpart company) was not independently exercised, because the restricted UAT role could not open `View_client.aspx`. That is a test-access gap, not an implementation failure. Record: [`47_CrossTenant_Duplication_Relationship_Architecture.md`](47_CrossTenant_Duplication_Relationship_Architecture.md).

PR **#84** Switch User work remains on this branch (first parent `fa777e9`; merge commit `d67e854` on `master`). Impersonation runtime was preserved during the duplication merge. ADR-001 unchanged (`AuthGuard` / `SecurePage` / `UserCompanyAccess` / fail-closed). Runtime lives only in `Bill_Software/corporate/business/app/SwitchUser.aspx.cs`.

Switch User post-Start runtime failure is **closed**.

**Root cause:** after `ImpersonationRuntime.Start`, `Session["USERID"]` is the target. `AuthGuard.HasPermission("SwitchUser")` reads that identity, so `EnsurePage(..., PermissionKey)` 403'd the impersonated session. `Redirect(..., false)` without `CompleteRequest()` let the Switch User request keep running.

**Resolution:**
- Permission key is omitted only when `Session[ImpersonationGovernance.SessionLinkKey] != null`. That key is written solely by `ImpersonationRuntime.ApplyTargetSession` and removed on rollback. Session + company still run (`EnsurePage(this, true, null)`).
- Successful Start: `Response.Redirect("~/corporate/business/app/home.aspx", false)` then `Context.ApplicationInstance.CompleteRequest()`.

**PASS matrix:** initiate impersonation; End Impersonation banner (`ActorHoldsSwitchUser` / `CloseCurrent(ManualRollback)`); INV-13 nested (page hides list; `GateActor` still denies); redirect has no handler code after `CompleteRequest`; rollback restores actor identity, `CompanyID` never swapped; non-impersonating users without `SwitchUser` still 403.

Attendance regularization → rules-engine integration is **closed** (implementation + functional UAT). Architecture: [`ARCHITECTURE.md`](ARCHITECTURE.md) scheduler row. Callers: [`page-catalog/SHARED_RUNTIME.md`](page-catalog/SHARED_RUNTIME.md), [`page-catalog/UAT_CATALOG.md`](page-catalog/UAT_CATALOG.md). Domain pages: [`page-catalog/DOMAIN_attendance-hr.md`](page-catalog/DOMAIN_attendance-hr.md).

Add Proforma company-scoped client join is **completed** (investigation, implementation, browser UAT; 2026-11-06). **Not committed:** the change is in the working tree of `feature/add-proforma-ui-refactor` at `9140326`, alongside the earlier uncommitted Add Proforma service-summary `OUTER APPLY` fix in the same file.

**Defect:** the three quotation searches in `Bill_Software/corporate/business/app/Add_proforma.aspx.cs` (Only Client, Only Date, Client & Date) joined `tbl_Client` on `Client_Id` alone. `tbl_Client` has no unique key on `Client_Id` or (`Client_Id`, `CompanyID`). Read-only `flamex_uat` checks as `flmx_mcp_reader` found 7 codes in both companies, one row each (AD02, AD03, AD04, AD05, AD06, AD08, AD09); no same-company duplicates. Five Company 1 quotations used three of those codes, so each returned a second row with the Company 2 client name: `PO/FE/26-27/2`, `QTN/FE/25-26/13`, `/54`, `/60`, `/61`. The single Company 2 quotation `QTN/AA/26-27/1` uses `AD01`, which exists only in Company 1 (`3AP POLYMERS`).

**Resolution:** all three joins are `LEFT OUTER JOIN tbl_Client c ON qut.Client_Id = c.Client_Id AND c.CompanyID = qut.CompanyID`. Projections, filters, parameters, ordering, and binding are unchanged. LEFT JOIN keeps quotations without a same-company client visible with a blank client name; there is no fallback to another company's client. MSBuild 14 Debug build succeeded.

**Browser UAT PASS** (Search and Reset only; no quotation selected, no Save, no business data modified):

| # | Company | Search | Result |
|---|---|---|---|
| 1 | 1 | Only Date, 01-Jan-2020 to 06-Nov-2026 | PASS: 158 rows, 158 distinct quotations, no duplicates, no blank client names |
| 2 | 1 | Only Client, ACC LIMITED (Sindri) | PASS: 3 (`QTN/FE/25-26/61`, `/60`, `/13`) |
| 3 | 1 | Only Client, ACC Limited (CHAIBASA) | PASS: 1 (`PO/FE/26-27/2`) |
| 4 | 1 | Only Client, AMALGAM STEEL & POWER LIMITED | PASS: 1 (`QTN/FE/25-26/54`) |
| 5 | 1 | Client & Date, ACC LIMITED (Sindri), 01-Jul-2025 to 31-Jul-2025 | PASS: 2 (`QTN/FE/25-26/61`, `/60`) |
| 6 | 1 | Client & Date, ACC LIMITED (Sindri), 01-Jan-2020 to 31-Dec-2020 | PASS: "No Data Found..." |
| 7 | 2 | Only Date, 01-Jan-2020 to 06-Nov-2026 | PASS: `QTN/AA/26-27/1` visible with a blank client name; `3AP POLYMERS` not shown |
| 8 | 2 | Only Client, Heatworks Pvt. Ltd. (`AD02`) | PASS: "No Data Found..."; Company 1 `PO/FE/26-27/2` not returned |

The Company 1 full-range count fell from 163 rows to 158: the five removed rows were the cross-company client matches. `QTN/FE/25-26/62`, `/63`, `/64` legitimately show "Heatworks Pvt. Ltd." because they use Company 1's own client `AD423`; that is not cross-company leakage. `PO/FE/25-26/19` (TATA STEEL LTD.(Jamshedpur), SUPPLY OF LUBRICANT) and `QTN/FE/25-26/69` (2M INTERNATIONAL, SUPPLY OF LIGHTS) were also correct.

**Limitations:** blank service categories on `QTN/FE/25-26/31A`, `PO/FE/25-26/59`, `PO/FE/25-26/60` are pre-existing and unrelated to the client join. `QTN/AA/26-27/1` keeps `Client_Id = AD01` and can be found in Company 2 only by Only Date; repointing it is a separate data change needing its own write approval. Nothing in the schema prevents future duplicate (`Client_Id`, `CompanyID`) rows.

**UAT RBAC (`flamex_uat`) — recorded separately from LIVE; not LIVE deployment; 114-key = approved nav catalog only.**

Approved remediation TXN on `flamex_uat` committed successfully. Postconditions verified:

| Check | Result |
|-------|--------|
| Catalog coverage among `live_superadmin_nav_grant.sql` `#TargetKeys` | **114/114** present in `dbo.Permissions` |
| RoleId **1** (Super Admin) grants among those 114 keys | **114/114** present in `dbo.RolePermissions` |
| RolePermissions inserts this run | **16** total = **13** reviewed Id/Key grants + **3** catalog-key grants (`ManagePermissions`, `ManageRoles`, `my_leaves`) |

Direct-page smoke (authorized Super Admin path) **PASS**:

| Page | Result |
|------|--------|
| `ManagePermissions.aspx` | **PASS** |
| `ManageRoles.aspx` | **PASS** |
| `MyLeaves.aspx` | **PASS** |
| `AdminShiftAssignment.aspx` | **PASS** |

Negative AuthZ (**FLM013**, normal user) **PASS**:

| Case | Actor | Action | Expected | Result |
|------|-------|--------|----------|--------|
| FLM013 | Normal user (non–Super Admin) | Direct URL `ManagePermissions.aspx` | Denial body `Unauthorized` | **PASS** |

CompanyID isolation for the remediated surfaces / RoleId 1 grant scope: **CLOSED (reported test outcome)** — user-reported; not an independently agent-attested transcript. Does **not** claim product-wide AuthZ beyond the approved-nav 114-key set and the named smoke/negative cases. Auth chain unchanged: `SecurePage.OnInit` → `AuthGuard.EnsurePage` → session → company → `HasPermission` (menu ≠ auth).

**LIVE RBAC (`flamex_live`) — recorded separately from UAT; PR merge ≠ DB deploy; 114-key = approved nav catalog only.**

Repository merges on `July_to_Sept26_DevNSupport` (from merge-result evidence; do not invent SHAs):

| PR | Artifact | Merge commit |
|----|----------|--------------|
| [#115](https://github.com/Aminrup-Technologies/Bill_Software/pull/115) | `empconfig_override_shift_live_catalog_seed.sql` (catalog-only Override + ShiftAssignment) | `0ab39827fe76008abf2da8b3a674838e645474bb` |
| [#116](https://github.com/Aminrup-Technologies/Bill_Software/pull/116) | `live_nav_28_catalog_seed.sql` (28 newly derived nav keys) | `2b292e2ee3dba44cb75ac4ac91c79085523531b3` |
| [#114](https://github.com/Aminrup-Technologies/Bill_Software/pull/114) | `live_superadmin_nav_grant.sql` (AAD catalog if absent + RoleId 1 grants for 114) | `2412dfd8a6e3cefc16f5366a9e4bd66f9777fe04` |

User-confirmed LIVE DBA execution (distinct from the PR merges above):

| Check | Result |
|-------|--------|
| PR #115 seed counts | `AdminShiftAssignmentCount=1`, `AdminOverrideCount=1` |
| PR #114 grant | committed **114/114** |
| PR #116 standalone seed execution output | **Not independently confirmed** — **documented gap**; do not invent a #116 run transcript. Rely on final LIVE postflight **114/114** catalog closure. |

Read-only LIVE postflight (`docs/sql/live_rbac_readonly_postflight.sql`; `SOURCE_HEAD` `2412dfd8…`) **PASS**:

| Check | Result |
|-------|--------|
| Target keys / catalog / RoleId 1 grants | **114** / **114** / **114** |
| Missing / duplicate catalog keys | **zero** |
| Missing / duplicate grant mappings | **zero** |
| Ambient `@@TRANCOUNT` | **0** |
| Concurrent marker | limited aggregate-count OPEN/CLOSE only — **not** proof of no concurrent change |
| `AdminAttendanceDashboard` | reported **separately** (not folded into the 114 arithmetic narrative) |

User-confirmed LIVE app smoke (AuthGuard chain preserved):

| Case | Result |
|------|--------|
| Super Admin → `ManagePermissions` / `ManageRoles` / `AdminShiftAssignment` / `AdminOverride` | **PASS** |
| Normal user → `ManagePermissions` | **Unauthorized** |
| CompanyID isolation | **CLOSED (reported test outcome)** |

Out-of-scope remains as already documented: legacy/non-nav, kiosk, QuickAction tokens, print, SwitchUser. Not a claim that every legacy page/object is covered by the 114-key approved-nav set.

**PR #120 exception-disclosure (MyLeaves + EmpConfig) — localhost UAT closed with qualification (2026-11-17, Asia/Calcutta).**

| Gate | Result |
|------|--------|
| Implementation HEAD | `f188a645995c46afb135d57a6a1813f186ac81bd` on `cursor/exception-disclosure-myleaves-empconfig-1a9d` |
| Static disclosure (6 owned files; zero `ex.Message`) | **PASS** |
| Six-page UI navigation (`:1216` / `flamex_uat` / CompanyID **1**) | **PASS** |
| ShiftSetup `tran.Rollback(); throw;` | **PASS** |
| VS debugger attachment / Debug output capture capability | **PASS** |
| Specific modified catch-block `Debug.WriteLine` emission | **NOT VERIFIED** |
| Business-data mutations this verification | **None** |
| **Overall** | **PASS WITH QUALIFICATION** |

Record: [`uat-wave1-pr120-disclosure-uat.md`](uat-wave1-pr120-disclosure-uat.md). Does **not** claim forced-fault runtime emission of the new catch-site `Debug.WriteLine` calls. Docs-only close-out must not stage `Web.config`, `.pubxml`, `.freebuff`, SQL, or application source.

**FLMX Wave 1 integration — PRs #117–#120 merged into default `July_to_Sept26_DevNSupport` (2026-11-17, Asia/Calcutta).** No deployment. UAT qualifications preserved (not cleared by merge).

| PR | Source HEAD | Merge commit | UAT qualification retained |
|----|-------------|--------------|----------------------------|
| [#117](https://github.com/Aminrup-Technologies/Bill_Software/pull/117) | `5b6f21c01c55f78015a00d0fc88f3b82771e9172` | `4fc3635a5ca9f20db1fcb2848a20abba2f987643` | ForceOut scenario **BLOCKED**; rollback **NOT RUN** |
| [#118](https://github.com/Aminrup-Technologies/Bill_Software/pull/118) | `b5d9f34088a6cbc58db5f899540875cb085ef9a2` | `35e35a32c36ffa3ab3c8793c2a8f108e7df5f058` | Negative authorization test **NOT PROVEN** |
| [#119](https://github.com/Aminrup-Technologies/Bill_Software/pull/119) | `053ba0754975582dd6893cd738a0e52c5f38a36d` | `16952900d6a884dac6c3820329eb2511f63e8988` | Approval Dashboard / ForceApprove / QuickAction multi-day **PASS**; future Ask-A UI visibility limitation documented |
| [#120](https://github.com/Aminrup-Technologies/Bill_Software/pull/120) | `47e4574abb7a4d94ca11052c6a98bd014ba42b2c` (docs on `f188a645…`) | `1e1372885849dec8e279daf2c64a79c5897c440c` | **PASS WITH QUALIFICATION**; specific catch-block `Debug.WriteLine` emission **NOT VERIFIED** |

Merge tip after wave: `1e1372885849dec8e279daf2c64a79c5897c440c`. Docs tip on default (post-integration record): `bed7daef98fadac3f061a1fdee0b2d52eb3484ee`. Historical Wave 1 default tip after PR #121: `8e09bc0120e09db76dd4cda091c018307d92b06c`. That SHA is an ancestor of local July and of the current checkout. It is not the current July tip and not the current checkout. Current committed HEAD: `cursor/FLMX-register-close-and-freight` at `101fa879df80b1d192c8091a61376855727f930b`. Parent `9850cb394d49d2093d219b459797a67cbd97f881` is the pre-SR-040 checkout. Local July tip: `ced84665e64240d3a782fb8f3dde0736f0be0aa8`. Evidence: Project store `docs/uat-wave1-integration-117-120.md`.

**Post-merge verification (2026-11-17, Asia/Calcutta):** on `July_to_Sept26_DevNSupport` @ `bed7daef98fadac3f061a1fdee0b2d52eb3484ee` — ancestry of #117–#120 merges + docs `47e4574…` **OK**; Debug/Release builds **PASS** (0 errors); localhost/`flamex_uat` load-only smoke **PASS** (attendance register, attendance page, ApprovalDashboard, MyLeaves, QuickAction without token, AdminOverride, six disclosure pages). **No deployment.** Evidence: Project store `docs/uat-wave1-postmerge-verify.md`. Qualifications above are **unchanged** (not converted to PASS).

**Attendance & Leave hardening roadmap after Wave 1:**

| Item | Status |
|------|--------|
| Wave 1 (PRs #117–#120) | **Completed** — merged into `July_to_Sept26_DevNSupport`, post-merge verified; qualifications retained; **not** production-deployed |
| Wave 2 (system hardening) | **DEFERRED / PARKED** — not authorized; not in progress; no implementation or remediation from this parking |

Broader hardening remains deferred context only. Reassess when current feature-development priorities permit. Do not start Wave 2 unless explicitly authorized.

**Current execution priority (ordered):**

1. Bug fixing and remediation of already implemented features.
2. Development of approved new features.
3. Regression verification and documentation of completed changes.

Prioritize work by business impact, defect severity, dependencies, and implementation scope.

---

## Completed Work

- v2.1 Security Foundation (AuthGuard, SecurePage, tenant membership, resource scope phases). Contract: `docs/22`.
- Page catalog + data dictionary + UAT catalog generators.
- Impersonation governance + dormant runtime + UAT activation docs (`ADR-001`, `docs/29`–`docs/37`).
- Switch User runtime patch: `SessionLinkKey` permission exception + `CompleteRequest` redirect. Investigation closed (no remaining Switch User runtime work).
- Cross-Tenant Duplication PR-1–PR-4 merged at `577ebcf` (`DuplicationService`, View Vendor/Customer single + bulk, live `WriteDuplicationAudit`). Docs: `34` CrossTenant, `37` completion, `41`–`43` UAT, `44` integration.
- Cross-Tenant Duplication **v1.1** completed at `88f9d0f` (PR **#92**): bulk Skip Already Duplicated. Spec: `docs/45`.
- Cross-Tenant Duplication relationships published at `282cfce` (persistent source → target links, transactional write, authorized bidirectional display, historical counterpart handling; UAT validated with Customer-side R7 not independently exercised). Spec: `docs/47`.
- Ponytail + solution-docs Cursor rules (existing).
- This bootstrap: `docs/ARCHITECTURE.md`, `docs/HANDOFF.md`, `docs/CURSOR_RULES.md`, `Bill_Software/.cursor/rules/project.mdc`.
- Attendance regularization approval → `dbo.sp_RunAttendanceRulesEngine` (same C# `SqlTransaction` as the approval write) on `AdminApprovalDashboard` / `AdminOverride` / `QuickAction` when **Reg + Approved** only. Leave approve/reject and Reg reject do **not** call the engine. `attendance.aspx` punch path unchanged. `AdminOverride` / `QuickAction`: `RequestStatus = 'Pending'` on UPDATE; zero rows → SQL `THROW 50001` into C# rollback + controlled UI error (`Debug.WriteLine` keeps the exception server-side). `AdminApprovalDashboard` retains its existing Pending + `@@ROWCOUNT` abort. Alerts only after `Commit`. Request rows in `tbl_AttendanceRegularization` remain independently auditable. Debug and Release builds succeeded. **UAT PASS (functional):** Reg approval recalculates dependent fields; calendar / Day Detail consistent; Reg rejection and leave approval unchanged (no engine). **Deferred validation (not PASS):** failure-injection rollback of the engine, simultaneous dual-approval race, AdminApprovalDashboard concurrency review.
- Add Proforma company-scoped client join (2026-11-06; uncommitted on `feature/add-proforma-ui-refactor`): all three searches in `Add_proforma.aspx.cs` join `tbl_Client` on `qut.Client_Id = c.Client_Id AND c.CompanyID = qut.CompanyID`. Read-only `flamex_uat` investigation, MSBuild 14 Debug build, and eight-test browser UAT in Company 1 and Company 2 all PASS. Details and limitations: Current Status above.
- UAT RBAC 114-key remediation on `flamex_uat`: TXN COMMIT; **114/114** catalog; **114/114** RoleId 1 grants; **16** RolePermissions inserts (13+3); Super Admin smoke PASS ManagePermissions / ManageRoles / MyLeaves / AdminShiftAssignment; **FLM013** Unauthorized PASS; CompanyID isolation **CLOSED (reported)**. Not LIVE. Details: Current Status above.
- LIVE RBAC 114-key rollout on `flamex_live` (DB deploy distinct from PR merges #115/`0ab39827…`, #116/`2b292e2…`, #114/`2412dfd8…`): user-confirmed #115 counts Override/ShiftAssignment = 1 each; #114 grant 114/114; read-only postflight **PASS** (114/114/114; zero missing/dups; `@@TRANCOUNT` 0; limited aggregate concurrent marker only; AAD separate); Super Admin smoke PASS + normal-user Unauthorized; CompanyID isolation **CLOSED (reported)**. **PR #116 standalone seed execution output not independently confirmed** (gap). Details: Current Status above.
- PR **#120** exception-disclosure localhost UAT (**PASS WITH QUALIFICATION**, 2026-11-17): static + six-page UI + ShiftSetup rollback/rethrow **PASS**; VS Debug capture capability **PASS**; specific catch-block `Debug.WriteLine` emission **NOT VERIFIED**; no business-data mutations. Implementation HEAD `f188a645…`. Record: [`uat-wave1-pr120-disclosure-uat.md`](uat-wave1-pr120-disclosure-uat.md).
- FLMX Wave 1 PRs **#117–#120** merged into `July_to_Sept26_DevNSupport` (merge SHAs `4fc3635…` / `35e35a3…` / `1695290…` / `1e13728…`; docs tip `bed7daef…`). Post-merge verify **PASS** (builds + load-only smoke). Qualifications retained. No deployment. Wave 2 hardening **PARKED**.

---

## Current Task

**Existing-feature bug fixing and approved new-feature development** (primary). Wave 1 Attendance & Leave (#117–#120) is **complete** on default `July_to_Sept26_DevNSupport` (Wave 1 docs tip `bed7daef98fadac3f061a1fdee0b2d52eb3484ee`, post-merge verified; qualifications retained; **not** deployed). Historical default tip after PR #121: `8e09bc0120e09db76dd4cda091c018307d92b06c`. Current committed HEAD: `cursor/FLMX-register-close-and-freight` at `101fa879df80b1d192c8091a61376855727f930b`. Local July tip: `ced84665e64240d3a782fb8f3dde0736f0be0aa8`. Wave 2 system hardening is **DEFERRED / PARKED** — do not start unless explicitly authorized. **GATE 2 BLOCKED.** **X-18 COMPLETE WITH QUALIFICATION** (2026-12-03; LIVE absences of `tbl_Tieup_Company` / `tbl_StockAdjustments` **CLOSED — ACCEPTED ABSENCE** by user approval 2026-12-03). **X-19 FINDINGS RECORDED** (2026-12-17 read-only `flamex_uat`; [`architecture/X19_FLAMEX_UAT_CENSUS.md`](architecture/X19_FLAMEX_UAT_CENSUS.md), included in local commit `101fa879df80b1d192c8091a61376855727f930b`). **X-30 NOT STARTED**. Attendance rules-engine resilience validation stays deferred. Do not start Gate 3.

---

## Pending Work

- Known debt (do not start unless requested): leftover concatenated SQL on invoice / PO / stock / scheduler surfaces; kiosk plaintext; some direct `SmtpClient` pages; UAT objects not applied.
- Product, stock, purchase, and invoice ownership implementation stays blocked. Live read-only check of `flamex_uat` on 2026-10-01 is in [`architecture/OWNERSHIP_AUDIT.md`](architecture/OWNERSHIP_AUDIT.md). D1–D8 labels were not in the tree when the audit ran; they are now ratified in [`architecture/ADR-002_MultiTenancy_Ownership_Model.md`](architecture/ADR-002_MultiTenancy_Ownership_Model.md). `UserCompanyAccess` is present on this UAT copy (28 active rows), which contradicts the 8 Sep `SHARED_SCHEMA.md` “missing on UAT” sentence. Do not treat that snapshot sentence as current. Do not start schema or tenancy code from the verification.
- Multi-tenancy target: D1–D8, S1, S2, and Amendment A1 in [`architecture/ADR-002_MultiTenancy_Ownership_Model.md`](architecture/ADR-002_MultiTenancy_Ownership_Model.md) and [`architecture/UAT_MIGRATION_GOVERNANCE.md`](architecture/UAT_MIGRATION_GOVERNANCE.md), dated 2026-10-01. Both files are tracked at current committed HEAD `101fa879df80b1d192c8091a61376855727f930b`. They are absent from `4918b977`. SR-040 included those tracked files at that HEAD. This SR-042 working tree differs from that HEAD until a later commit. Gate 1 remains complete as recorded in the governance plan. No approver name is recorded. A1 stands: invoice payment / due / TDS are children of the invoice; `tbl_StockAdjustments` is a tenant-owned movement on shared stock at `ProductID + StoreID`; `tbl_stock.Quantity_Num` is the only quantity of record.
- **GATE 2 BLOCKED** (2026-11-05; still blocked after 2026-12-03 X-18 COMPLETE WITH QUALIFICATION and LIVE absence acceptance; status retained). Exit criteria are the Gate 2 column in governance §2. Inventory: [`architecture/GATE2_DEPENDENCY_IMPACT_REPORT.md`](architecture/GATE2_DEPENDENCY_IMPACT_REPORT.md). `dbo.tbl_CrossTenantDuplication` is §16.6 row 29 (Open; not classified; not approved). Supplied `flamex_uat` collection `2026-11-05T02:55:01.975Z` recorded 22/22 module bodies in report §12.2 (`OBJECT_DEFINITION()`, UAT only). **X-11** SQL Agent inventory gap from that UAT MCP run is superseded (see next bullet). **X-18** formal Option A LIVE census is **COMPLETE WITH QUALIFICATION** (2026-12-03; see dedicated bullet) — evidence collection complete; LIVE absences of `tbl_Tieup_Company` and `tbl_StockAdjustments` **CLOSED — ACCEPTED ABSENCE** (explicit user approval 2026-12-03; no create/remediate). Remaining failing Gate 2 criteria include: repository-owner Gate 2 report approval (explicit statement in this file; not given — absence acceptance ≠ Gate 2 approval); X-20, X-21, and X-22 unchanged; **X-30 NOT STARTED**. **X-19 FINDINGS RECORDED** (2026-12-17; LIVE census is not a substitute; findings do not approve Gate 2). Gate 3 decisions X-23, X-24, X-25, X-28, X-31 stay open (report §16). Scripts are written in Gate 3 and first run in Gate 5 on `flamex_uat` only. Application adaptation is Gate 7. Production is a replay under its own approval. Gate 3 is **NOT AUTHORIZED**. X-18 COMPLETE WITH QUALIFICATION does **not** mean Gate 2 passed or LIVE is migration-ready. `employee_config_permissions.sql` is parked and is outside this gate.
- **X-11 CLOSED — EVIDENCE CAPTURED (2026-12-01, Asia/Calcutta).** Complete unfiltered LIVE SQL Agent inventory was captured. Qualification: inventory capture does **not** establish successful job execution, and does **not** authorize inferring that any maintenance job writes FLMX business data. Historical 2026-11-05 `flamex_uat` MCP `sysjobsteps` rejection remains a UAT-era fact only. X-11 closure does **not** approve Gate 2 or authorize Gate 3.
- **X-18 Option A recorded (2026-12-01, Asia/Calcutta — user explicit approval).** ADR-002 §2 is the sole governing source for ADR-derived X-18 requirements. ADR-002 has numbered §§1–5 only; every “ADR-002 §7” citation is invalid and is not replaced by Gate 2 §7, governance §7, or FLMX §7. Non-§2 items (for example `CompanyStore`, `vw_StockReconciliation`) are supplemental, not ADR-mandatory. This closes the citation conflict only. Historical note: at that date LIVE collection was not yet closed. Superseded for evidence-collection status by the 2026-12-03 COMPLETE WITH QUALIFICATION bullet below. Gate 2 remains **BLOCKED**; Gate 3 remains **NOT AUTHORIZED**. Decision also logged in Gate 2 report header.
- **X-18 COMPLETE WITH QUALIFICATION (2026-12-03, Asia/Calcutta).** Formal Option A read-only `flamex_live` census via `user-flamex_live` (pass 1 preserved; second-pass schema close-out appended). Agent-store evidence: `docs/x18-flamex-live-formal-census-2026-12-03.md`, `docs/x18-flamex-live-second-pass-schema-2026-12-03.md`. Recorded: 26/26 outstanding descriptions SUCCESS; 12/12 ADR-002 §2 parent FKs enabled and trusted; unique constraints identified; heaps `tbl_invoice_due`, `tbl_invoice_payment_tds`, `tbl_purches_due`; `Stores.StoreId` has no unique constraint. **Complete LIVE-absent ADR-002 §2 list:** `tbl_Tieup_Company` (#19), `tbl_StockAdjustments` (#46).
- **X-18 LIVE absence dispositions CLOSED — ACCEPTED ABSENCE (2026-12-03, Asia/Calcutta — explicit user approval).** `dbo.tbl_Tieup_Company`: LIVE absence accepted; no creation or remediation authorized. `dbo.tbl_StockAdjustments`: LIVE absence accepted; no creation or remediation authorized. Grounding on `flamex_live` X-18 evidence: both **ABSENT**; matching object count **0**; stored-module text search and `sys.sql_expression_dependencies` returned **no references**. **Residual qualification (keeps X-18 COMPLETE WITH QUALIFICATION):** database metadata searches do **not** rule out dynamic SQL, external application references, encrypted modules, or dependencies outside the database. Does **not** approve Gate 2, authorize Gate 3, start X-30, create either object, or authorize migration/remediation. Also logged in Gate 2 report / governance / ADR-002 implementation status / OWNERSHIP_AUDIT LIVE note.
- **X-19 FINDINGS RECORDED (2026-12-17, Asia/Calcutta).** Read-only `flamex_uat` re-verification via `user-flamex_uat` (`WIN-8H6JMQBVGP2\MSSQLSERVER2017` / `flamex_uat` / `flmxuat`). Evidence: [`architecture/X19_FLAMEX_UAT_CENSUS.md`](architecture/X19_FLAMEX_UAT_CENSUS.md), included in local commit `101fa879df80b1d192c8091a61376855727f930b`. That file was not in parent `9850cb394d49d2093d219b459797a67cbd97f881`. Ticket FLMX-SR-022 / R-000346. Recorded: named masters and §7.2 children exist; `CompanyID` present on the six named masters and on quotation / invoice / proforma / requisition / PO item children; other §7.2 children have no `CompanyID`; cross-company state / city / VAT duplicates **0**; same-company state `Kerala` x2; UAT `tbl_StockAdjustments` 126 rows all `Applied = false`; `Stores.StoreId` has no unique constraint (3 distinct current values); legacy `tbl_Product` / `tbl_parentProduct` **0** / **0**. The census is the full record of those findings. Does **not** approve Gate 2, authorize Gate 3, start X-30 design, or authorize warehouse / stock writes. `tbl_CrossTenantDuplication` live presence is not recorded in that census.
- **M1–M3 remaining master facts recorded (2026-12-17).** Ticket FLMX-SR-023 / R-000347. Evidence: [`architecture/M1_M3_MASTER_FACTS.md`](architecture/M1_M3_MASTER_FACTS.md), included in local commit `101fa879df80b1d192c8091a61376855727f930b`. That file was not in parent `9850cb394d49d2093d219b459797a67cbd97f881`. UAT categories and products are company 1; product `parentId` is complete; in-use category delete is blocked by FK `NO_ACTION`. Live retired FLM-10 rows 20 and 43 are a residual picker risk: the picker queries read do not filter `[RETIRED-FLM-10]`, and A7 UI smoke was not run. `NewUpdate_product.aspx` is an unlinked SecurePage. M4–M10 stay blocked. Parent R-000345 stays assigned.
- **FLM-10 Option C (this pair only) COMPLETE** (execution result recorded 2026-11-30 15:43:38 Asia/Calcutta) on `flamex_live`: TOOLS **43→12** (31 products), WELDING **20→14** (3 products), soft-retire keep-rows `[RETIRED-FLM-10]…` on empty **43**/**20**; A1–A6 PASS; **A7 UI smoke NOT PERFORMED** (residual risk: retired categories may remain visible in unfiltered pickers); NR-01/NR-02 untouched; no app PR / DDL / X-21 / Shared remediation. Layers (do not conflate): **business/plan approval** (proposal §8 D1–D6 — reported); **execution authorization** (owner go-ahead for FLM-10 — reported in execution log); **execution result** COMPLETE; **post-checks** (after-state + partial LIVE verify census); **independent transcript verification** of chat approvals = **not performed** in this documentation pass. Evidence is **Project-store only** (not in this repository): `docs/flm-10-execution-log.md`, `docs/flm-10-after-state-results.md`, `docs/flm-10-remap-map.csv`, `docs/category-merge-approval-proposal.md` §8, `docs/business-category-merge-report.md`, reconciliation `docs/flm-10-reconciliation-readiness.md`. **Further** category merges, Shared/X-21 remediation, Gate 3 design, and inventory P01–P11 implementation remain **unauthorized**.
- Product stops still closed: Decision #8 (`ReportingManagerId` ACL), Decision #9 (HQ cross-company), `machineKey` rotation, secret cutover ops.
- **LIVE Super Admin approved-nav 114-key rollout (execution recorded; PR merge ≠ DB deploy):** Historical pre-deploy census Expected=114 / Present=83 / Missing=31 is retained as history only. Merged scripts: PR [#115](https://github.com/Aminrup-Technologies/Bill_Software/pull/115) [`empconfig_override_shift_live_catalog_seed.sql`](../Bill_Software/corporate/business/sql/empconfig_override_shift_live_catalog_seed.sql) merge `0ab39827…`; PR [#116](https://github.com/Aminrup-Technologies/Bill_Software/pull/116) [`live_nav_28_catalog_seed.sql`](../Bill_Software/corporate/business/sql/live_nav_28_catalog_seed.sql) merge `2b292e2…` (**standalone seed execution output not independently confirmed**); PR [#114](https://github.com/Aminrup-Technologies/Bill_Software/pull/114) [`live_superadmin_nav_grant.sql`](../Bill_Software/corporate/business/sql/live_superadmin_nav_grant.sql) merge `2412dfd8…`. User-confirmed LIVE: #115 counts = 1/1; #114 grant 114/114; postflight **PASS**; smoke + CompanyID **CLOSED (reported)**. Classification archive: Project store `docs/live-missing-31-permissionkeys-classification.md`. Arithmetic retained: 31 = 28 + 2 + 1; 83 + 28 + 2 + 1 = **114**. Details: Current Status above.
- **Attendance & Leave Wave 2 (system hardening): DEFERRED / PARKED.** Not authorized; not in progress. Wave 1 qualifications and open verification limits (ForceOut BLOCKED; rollback NOT RUN; AuthZ NOT PROVEN; Ask-A future limitation; catch-block `Debug.WriteLine` emission NOT VERIFIED; rules-engine resilience deferred) remain documented — do not treat parking as closure of those gaps. Reassess when bug-fix / new-feature priorities permit.

---

## Constraints

- Repository-first. Ignore chat unless summarized here or in `ARCHITECTURE.md` / `CURSOR_RULES.md`.
- Preserve architecture in `ARCHITECTURE.md` and `docs/22`. No parallel AuthN, no JWT, no Identity, no Windows Service host.
- Modify only files explicitly referenced. Unified diffs only.
- Parameterized SQL + `CompanyID` (or documented ownership). No static user state in `.aspx.cs`.
- Do not change `AuthGuard`, `SecurePage`, `UserRoleAssignment`, or `UserCompanyAccess` without architectural review.
- Do not edit README.md or CONTRIBUTING.md unless a task names them.
- No secrets in diffs, docs, or commits.

---

## Next Action

Take the next named **bug fix** on an already-shipped feature, or the next **approved new feature**, prioritized by business impact, defect severity, dependencies, and scope. After each completed change: regression-verify and document. Do **not** start Attendance & Leave Wave 2 hardening unless explicitly authorized.

Optional (not current priority; do not invent PASS): PR #120 forced-fault `Debug.WriteLine` proof; PR #116 standalone LIVE seed transcript; attendance Reg resilience inject/race/concurrency — remain deferred as previously recorded.

Verified repository state for this parking: current committed HEAD `cursor/FLMX-register-close-and-freight` at `101fa879df80b1d192c8091a61376855727f930b`. Parent `9850cb394d49d2093d219b459797a67cbd97f881` is the pre-SR-040 checkout. Local `July_to_Sept26_DevNSupport` tip `ced84665e64240d3a782fb8f3dde0736f0be0aa8`. Historical Wave 1 default tip after PR #121: `8e09bc0120e09db76dd4cda091c018307d92b06c` (Wave 1 docs tip `bed7daef98fadac3f061a1fdee0b2d52eb3484ee` remains the post-merge verify baseline). Attendance rules-engine integration remains in ancestor `4918b977`. Do not reopen Switch User **runtime** unless a new defect is named. Cross-Tenant Duplication v1.1 remains closed at `88f9d0f`. Relationships closed at `282cfce`. Gate 2 stays **BLOCKED**. **X-18 COMPLETE WITH QUALIFICATION** (LIVE absences of `tbl_Tieup_Company` / `tbl_StockAdjustments` **CLOSED — ACCEPTED ABSENCE**). **X-19 FINDINGS RECORDED** (2026-12-17). **X-30 NOT STARTED**. Gate 3 **NOT AUTHORIZED**. Wave 2 stays **PARKED**. No deployment. Masters-to-warehouse implementation (M4–M10) stays blocked.

---

## Notes

- Shared AuthN/tenancy lives in `page-catalog/SHARED_CONTEXT.md`; do not copy it into domain catalogs.
- Module docs `01`–`13` are leftover pointers. Sales-visit audit is a dated snapshot (`sales-visit-workflow-audit/00_SNAPSHOT_STATUS.md`).
- Replace the Current Task / Pending Work / Next Action bullets when work is assigned. Delete stale chat-derived claims; this file is the source of session truth.
