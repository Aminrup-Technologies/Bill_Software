# Solution documentation map — ARCHIVE PROPOSAL (7 November 2026)

**This section lists the archive documentation for the 7 November 2026 FLMX Inventory Management Architecture review freeze. Separate from the normative architecture baseline.**

**Archive location reference:** Review artifacts are tracked separately; do not commit to the architecture baseline repository.

**Archive artifacts:** `Section1_Validation_Diff.md`, `REVIEW_REPORT_FLMX_v1.0.md`, `SECTION_1_REVIEW_FLMX_v1.0.md`, `VERIFICATION_REPORT_FLMX_v1.0.md` — archived with "unapproved/unverified" labeling as described in their file headers.

**Baseline architecture:** `docs/architecture/FLMX_Inventory_Management_Architecture_v1.0.md` — remains at commit `6351b6a`; review-facing modifications reverted; archived separately.

**Note:** This archive section is informational only. The normative architecture baseline and its governance documents remain unchanged. Review artifacts are preserved for governance review purposes only and do not constitute approved specifications or implementation directives.

AminrupERP / Flame-ex (`Bill_Software`) documentation is split so **shared architecture is written once** and **every `.aspx` page is listed once**.

**Coverage:** all **188** pages are in the census (Reviewed). Each of the **19** domains has a workflow narrative. Page↔table/SP verbs: [`page-catalog/DATA_DICTIONARY.md`](page-catalog/DATA_DICTIONARY.md). All UAT columns + SP signatures: [`page-catalog/UAT_CATALOG.md`](page-catalog/UAT_CATALOG.md). Handlers/helpers/SPs: [`page-catalog/SHARED_RUNTIME.md`](page-catalog/SHARED_RUNTIME.md). Live UAT objects: [`page-catalog/SHARED_SCHEMA.md`](page-catalog/SHARED_SCHEMA.md). Leftover `docs/01`–`docs/13` are pointers. Visit audit vs current code: [`sales-visit-workflow-audit/00_SNAPSHOT_STATUS.md`](sales-visit-workflow-audit/00_SNAPSHOT_STATUS.md).

## Commercial spine (ERP)

```
Quotation (or Client PO) [tbl_Quotation]
  → DPCC [tbl_Chalan] and/or Proforma [tbl_Proforma]
  → Tax invoice [tbl_Invoice]
  → Payment received [tbl_invoice_payment]
Vendor PR [tbl_RequisitionMain] → Vendor PO [tbl_PO_Header] → Print_PO
Vendor purchase [tbl_Purches] → purchase payment [tbl_Purchess_payment]
Hydrant track (hidden menu): qsHydrentQuotation → HydrentInvoice
Visit track: visit_planner → daily_rpt → vw/srch_dailyrpts + expense_entry
  (table `tbl_SalesVisitReport`, not a table named daily_rpt)
GL expenses: tlb_General_expences / tbl_patty_cash_expenses (not visit expenses)
Card kiosk: tbl_card_login / tbl_employee (isolated)
```

## Start here

| If you need… | Open |
|--------------|------|
| How to review the next undocumented/stale page | [page-catalog/RECURSIVE_INSTRUCTIONS.md](page-catalog/RECURSIVE_INSTRUCTIONS.md) |
| Visit audit findings vs current `.cs` | [sales-visit-workflow-audit/00_SNAPSHOT_STATUS.md](sales-visit-workflow-audit/00_SNAPSHOT_STATUS.md) |
| Every UAT table column + SP signature | [page-catalog/UAT_CATALOG.md](page-catalog/UAT_CATALOG.md) |
| Which page talks to which table / SP (verbs) | [page-catalog/DATA_DICTIONARY.md](page-catalog/DATA_DICTIONARY.md) |
| Cross-cutting AuthN, tenancy, master page, print gate | [page-catalog/SHARED_CONTEXT.md](page-catalog/SHARED_CONTEXT.md) |
| Live UAT schema (tables, FKs, missing objects, SP inventory) | [page-catalog/SHARED_SCHEMA.md](page-catalog/SHARED_SCHEMA.md) |
| Handlers, ASCX, helpers, SQL scripts, SP call index | [page-catalog/SHARED_RUNTIME.md](page-catalog/SHARED_RUNTIME.md) |
| Census of all pages | [page-catalog/PAGE_INVENTORY.md](page-catalog/PAGE_INVENTORY.md) |
| End-to-end commercial lifecycle (master data through accounts receivable), source-reviewed 2026-11-06 on `July_to_Sept26_DevNSupport` | [business_process/BUSINESS_PROCESS_MASTER_INDEX.md](business_process/BUSINESS_PROCESS_MASTER_INDEX.md) |
| Oct–Dec 2026 Support, Development, and Deployment pipelines | [operations/branch-pipelines.md](operations/branch-pipelines.md) |
| Product + Ponytail + setup | [README.md](../README.md) |
| Security contract | [22_Security_Baseline.md](22_Security_Baseline.md) |
| Administrator impersonation (UAT complete; production off) | [ADR-001](ADR-001_Administrator_Impersonation.md), [29](29_Impersonation_Governance.md)–[37](37_SwitchUser_UAT_Completion.md) |
| Switch User host/DBA deploy | [SWITCHUSER_DEPLOYMENT_CHECKLIST.md](SWITCHUSER_DEPLOYMENT_CHECKLIST.md) |
| Cross-tenant vendor/customer duplication (v1.1 complete at `88f9d0f`; relationships published at `282cfce`) | [34 CrossTenant](34_CrossTenant_Duplication_Architecture.md), [37 completion](37_CrossTenant_Duplication_Completion.md), [44 integration](44_CrossTenant_Final_Integration.md), [45 skip existing](45_SkipExisting_BulkDuplication.md), [46 release](46_CrossTenant_Release_v1.1.md), [47 relationships](47_CrossTenant_Duplication_Relationship_Architecture.md) |
| Product / stock / purchase ownership, live UAT verification (implementation blocked) | [architecture/OWNERSHIP_AUDIT.md](architecture/OWNERSHIP_AUDIT.md) |
| Multi-tenancy target ownership model (ratified D1–D8, frozen; Amendment A1) | [architecture/ADR-002_MultiTenancy_Ownership_Model.md](architecture/ADR-002_MultiTenancy_Ownership_Model.md) |
| Multi-tenancy migration gates, exception register, UAT controls, production replay | [architecture/UAT_MIGRATION_GOVERNANCE.md](architecture/UAT_MIGRATION_GOVERNANCE.md) |
| Multi-tenancy Gate 2 dependency / impact report (**BLOCKED**: 22/22 UAT bodies in §12.2; X-11 CLOSED — EVIDENCE CAPTURED 2026-12-01; X-18 COMPLETE WITH QUALIFICATION 2026-12-03; X-19 FINDINGS RECORDED 2026-12-17, census included in local commit `101fa879df80b1d192c8091a61376855727f930b`; X-30 NOT STARTED; X-20, X-21, X-22 unchanged; row 29 Open; live presence of `tbl_CrossTenantDuplication` unchecked; approval pending; Gate 3 NOT AUTHORIZED) | [architecture/GATE2_DEPENDENCY_IMPACT_REPORT.md](architecture/GATE2_DEPENDENCY_IMPACT_REPORT.md) |
| FLM-10 Option C category merge (**COMPLETE** this pair only, 2026-11-30; Project-store evidence; A7 UI smoke NOT PERFORMED; further merges / X-21 / Gate 3 / P01–P11 unauthorized) | Project store `docs/flm-10-execution-log.md`, `docs/flm-10-after-state-results.md`, `docs/flm-10-reconciliation-readiness.md`; verify SQL [category_merger_live_verify.sql](../Bill_Software/corporate/business/sql/category_merger_live_verify.sql) |
| Attendance regularization → `sp_RunAttendanceRulesEngine` (Reg approve only: AdminApprovalDashboard, AdminOverride, QuickAction; Dashboard Pending + zero-row abort; Override/QuickAction Pending + `THROW`; leave and Reg reject excluded; functional UAT PASS; three resilience tests deferred) | [ARCHITECTURE.md](ARCHITECTURE.md) (scheduler row), [HANDOFF.md](HANDOFF.md), [page-catalog/SHARED_RUNTIME.md](page-catalog/SHARED_RUNTIME.md), [page-catalog/UAT_CATALOG.md](page-catalog/UAT_CATALOG.md) (`sp_RunAttendanceRulesEngine`), [page-catalog/DOMAIN_attendance-hr.md](page-catalog/DOMAIN_attendance-hr.md) (three callers and guards; QuickAction page census stays in [DOMAIN_dashboard.md](page-catalog/DOMAIN_dashboard.md)) |
| Add Proforma company-scoped client join (all three searches join `tbl_Client` on `Client_Id` + `CompanyID`; investigation, build, and Company 1 + Company 2 browser UAT PASS; uncommitted on `feature/add-proforma-ui-refactor`) | [HANDOFF.md](HANDOFF.md) (Current Status), [page-catalog/DOMAIN_proforma.md](page-catalog/DOMAIN_proforma.md) |
| FLMX RBAC 114-key approved-nav catalog (UAT + LIVE recorded separately; PR merge ≠ DB deploy): UAT 114/114 catalog + RoleId 1 grants, 16 RolePermissions inserts (13+3), Super Admin smoke PASS, FLM013 Unauthorized PASS, CompanyID isolation **CLOSED (reported)**; LIVE PR #115/#116/#114 merges on base, LIVE postflight **PASS** (114 keys/catalog/grants; zero missing/dup keys/grants/mappings; `@@TRANCOUNT` 0; limited aggregate-count concurrent marker only), Super Admin + normal-user smoke user-confirmed, CompanyID isolation **CLOSED (reported)**; **PR #116 standalone seed execution output not independently confirmed** (gap) | [HANDOFF.md](HANDOFF.md) (Current Status), [ARCHITECTURE.md](ARCHITECTURE.md) (AuthZ overview) |
| PR #120 exception-disclosure UAT (MyLeaves + EmpConfig; HEAD `f188a645…`): static + six-page UI + ShiftSetup rollback/rethrow **PASS**; VS Debug capture capability **PASS**; specific catch-block `Debug.WriteLine` emission **NOT VERIFIED**; overall **PASS WITH QUALIFICATION**; no business-data mutations | [uat-wave1-pr120-disclosure-uat.md](uat-wave1-pr120-disclosure-uat.md), [HANDOFF.md](HANDOFF.md) (Current Status) |
| FLMX Wave 1 Attendance & Leave (#117–#120): **completed** on default `July_to_Sept26_DevNSupport` (Wave 1 docs tip `bed7daef…`; current tip `8e09bc0…` includes #121; merges `4fc3635…` / `35e35a3…` / `1695290…` / `1e13728…`; post-merge verify PASS); qualifications retained (ForceOut BLOCKED; rollback NOT RUN; AuthZ NOT PROVEN; Ask-A future limitation; Debug.WriteLine emission NOT VERIFIED); **not** production-deployed; Wave 2 hardening **DEFERRED / PARKED**; current priority = existing-feature bugs → approved new features → regression/docs | [HANDOFF.md](HANDOFF.md) (Current Status / Current Task), Project store `docs/uat-wave1-integration-117-120.md`, `docs/uat-wave1-postmerge-verify.md` |

## Page catalogs (unique facts only)

| Domain | Pages | File |
|--------|------:|------|
| Authentication & session | 4 | [page-catalog/DOMAIN_auth.md](page-catalog/DOMAIN_auth.md) |
| Home dashboard | 2 | [page-catalog/DOMAIN_dashboard.md](page-catalog/DOMAIN_dashboard.md) |
| Sales visit lifecycle | 5 | [page-catalog/DOMAIN_sales-visit.md](page-catalog/DOMAIN_sales-visit.md) |
| Attendance, leaves, shifts | 8 | [page-catalog/DOMAIN_attendance-hr.md](page-catalog/DOMAIN_attendance-hr.md) |
| Users, roles, permissions | 10 | [page-catalog/DOMAIN_users-rbac.md](page-catalog/DOMAIN_users-rbac.md) |
| Master data | 17 | [page-catalog/DOMAIN_masters.md](page-catalog/DOMAIN_masters.md) |
| Customers & factories | 9 | [page-catalog/DOMAIN_customer.md](page-catalog/DOMAIN_customer.md) |
| Principles & purchases | 11 | [page-catalog/DOMAIN_vendor-purchase.md](page-catalog/DOMAIN_vendor-purchase.md) |
| PR / PO | 18 | [page-catalog/DOMAIN_pr-po.md](page-catalog/DOMAIN_pr-po.md) |
| Quotations | 12 | [page-catalog/DOMAIN_quotation.md](page-catalog/DOMAIN_quotation.md) |
| DPCC / challan | 4 | [page-catalog/DOMAIN_dpcc-challan.md](page-catalog/DOMAIN_dpcc-challan.md) |
| Proforma invoices | 6 | [page-catalog/DOMAIN_proforma.md](page-catalog/DOMAIN_proforma.md) |
| Tax invoices | 7 | [page-catalog/DOMAIN_invoice.md](page-catalog/DOMAIN_invoice.md) |
| Hydrant invoices & quotations | 5 | [page-catalog/DOMAIN_hydrant.md](page-catalog/DOMAIN_hydrant.md) |
| Payments received & purchase payments | 12 | [page-catalog/DOMAIN_payments.md](page-catalog/DOMAIN_payments.md) |
| Payments made (GL expenses) | 7 | [page-catalog/DOMAIN_expenses-made.md](page-catalog/DOMAIN_expenses-made.md) |
| Stock & due reports | 5 | [page-catalog/DOMAIN_reports.md](page-catalog/DOMAIN_reports.md) |
| Print layouts | 29 | [page-catalog/DOMAIN_print.md](page-catalog/DOMAIN_print.md) |
| ID-card kiosk (isolated) | 17 | [page-catalog/DOMAIN_card-kiosk.md](page-catalog/DOMAIN_card-kiosk.md) |

## Module narratives (pointers + unique leftovers — do not duplicate catalogs)

| Doc | Topic |
|-----|--------|
| [01_Attendance_Clock.md](01_Attendance_Clock.md) | Attendance leftover (FieldSales CTE, D-01) |
| [02_Employee_Admin.md](02_Employee_Admin.md) | ERP user leftover (`tbl_login`, not `admin/`) |
| [03_Role_Permissions.md](03_Role_Permissions.md) | Dual role systems; SecurePage is a gate |
| [04_Department_Designation.md](04_Department_Designation.md) | No dept CRUD; `Update_Designation` = UserRoles |
| [05_Customer_Vendor.md](05_Customer_Vendor.md) | `tbl_Client` / `tbl_Vendor`; visit name is free text |
| [06_Sales_Visit_Planner.md](06_Sales_Visit_Planner.md) | Calendar GPS + D-06 ParentVisitId |
| [07_Sales_Visit_Reporting.md](07_Sales_Visit_Reporting.md) | Visit leftovers; D-03 live; D-01 historical rows |
| [08_Expense_Management.md](08_Expense_Management.md) | Visit `tbl_Expenses` ≠ GL expenses |
| [09_Quotation_Generation.md](09_Quotation_Generation.md) | Confirmed `tbl_Quotation`; visit prefill D-01 |
| [10_Purchase_Order.md](10_Purchase_Order.md) | Two PO stacks (vendor vs client) |
| [11_Communications.md](11_Communications.md) | Gateway vs direct SmtpClient |
| [12_Home_Dashboard.md](12_Home_Dashboard.md) | `home.aspx` KPIs + QuickAction |
| [13_Invoice_Search_View_PO_Discovery.md](13_Invoice_Search_View_PO_Discovery.md) | Dated discovery snapshot (catalogs win) |
| [sales-visit-workflow-audit/00_SNAPSHOT_STATUS.md](sales-visit-workflow-audit/00_SNAPSHOT_STATUS.md) | Visit audit vs current code |
| [sales-visit-workflow-audit/](sales-visit-workflow-audit/) | Dated visit architecture snapshot |
| [08_Cursor_Change_Audit.md](08_Cursor_Change_Audit.md) | Historical agent-change audit (not a module) |
| [14](14_Authentication_Authorization_Architecture.md)–[21](21_Phase3_Infrastructure_Hardening.md) | AuthZ phases (history) |
| [22_Security_Baseline.md](22_Security_Baseline.md) | Canonical security contract |
| [ADR-001](ADR-001_Administrator_Impersonation.md) | Impersonation stays off until flag + grant |
| [29](29_Impersonation_Governance.md)–[36](36_Impersonation_UAT_Activation.md) | Impersonation governance, runtime, UAT activation |
| [37_SwitchUser_UAT_Completion.md](37_SwitchUser_UAT_Completion.md) | Phase 2A Switch User UAT completion |
| [34_CrossTenant_Duplication_Architecture.md](34_CrossTenant_Duplication_Architecture.md) | Cross-tenant vendor/customer duplication architecture (distinct from impersonation `docs/34`) |
| [35_PR1_Validation_Report.md](35_PR1_Validation_Report.md) | PR-1 duplication validation checklist |
| [36_PR1_Implementation_Readiness.md](36_PR1_Implementation_Readiness.md) | PR-1 file inventory and DAL contract |
| [37_CrossTenant_Duplication_Completion.md](37_CrossTenant_Duplication_Completion.md) | Duplication completion report (distinct from Switch User `docs/37`) |
| [41_PR2_VendorHardening_UAT.md](41_PR2_VendorHardening_UAT.md) | PR-2 vendor hardening UAT |
| [42_PR3_CustomerDuplication_UAT.md](42_PR3_CustomerDuplication_UAT.md) | PR-3 customer duplication UAT |
| [43_PR4_BulkDuplication_UAT.md](43_PR4_BulkDuplication_UAT.md) | PR-4 bulk duplication UAT |
| [44_CrossTenant_Final_Integration.md](44_CrossTenant_Final_Integration.md) | Final integration of PR-1–PR-4 onto `July_to_Sept26_DevNSupport` |
| [45_SkipExisting_BulkDuplication.md](45_SkipExisting_BulkDuplication.md) | PR-4.1 Skip Already Duplicated (v1.1; merged at `88f9d0f`) |
| [46_CrossTenant_Release_v1.1.md](46_CrossTenant_Release_v1.1.md) | Cross-Tenant Duplication v1.1 release record (tag `cross-tenant-v1.1`) |
| [47_CrossTenant_Duplication_Relationship_Architecture.md](47_CrossTenant_Duplication_Relationship_Architecture.md) | Persistent Vendor / Customer duplication relationships (`tbl_CrossTenantDuplication`; published at `282cfce`) |

## Database Migrations

- [`user_company_access_seed.sql`](../db/user_company_access_seed.sql) — Seeds missing home-tenant memberships after Phase 2A rollout.
- [`SwitchUser_permission.sql`](../Bill_Software/corporate/business/sql/SwitchUser_permission.sql) — Catalog-only `SwitchUser` permission (no grant).
- [`SwitchUser_superadmin_grant_uat.sql`](../Bill_Software/corporate/business/sql/SwitchUser_superadmin_grant_uat.sql) — UAT Super Admin grant only (DBA; do not execute from the app).
- [`admin_attendance_dashboard_superadmin_grant_uat.sql`](../Bill_Software/corporate/business/sql/admin_attendance_dashboard_superadmin_grant_uat.sql) — UAT Super Admin grant for `AdminAttendanceDashboard` only (DBA; inert; not auto-run).
- [`live_superadmin_nav_grant.sql`](../Bill_Software/corporate/business/sql/live_superadmin_nav_grant.sql) — **LIVE grant script (PR [#114](https://github.com/Aminrup-Technologies/Bill_Software/pull/114) merge `2412dfd8a6e3cefc16f5366a9e4bd66f9777fe04`).** Catalog `AdminAttendanceDashboard` by PermissionKey + Super Admin `RolePermissions` for the **114** approved-nav `#TargetKeys` (`flamex_live` only; not all legacy pages/objects). Never auto-run from the app. **PR merge ≠ DB deploy.** User-confirmed LIVE DBA run: grant committed **114/114**. Read-only postflight (store `docs/sql/live_rbac_readonly_postflight.sql`) **PASS**: 114 keys/catalog/grants; zero missing/dup keys/grants/mappings; `@@TRANCOUNT` 0; concurrent marker = limited aggregate-count only (not proof of no concurrent change); `AdminAttendanceDashboard` reported separately. Working status: [`HANDOFF.md`](HANDOFF.md).
- [`employee_config_permissions.sql`](../Bill_Software/corporate/business/sql/employee_config_permissions.sql) — **Parked. Not approved for UAT.** Draft catalog insert for `AdminLeaveSetup`, `AdminShiftSetup`, `AdminOverride`. `PermissionKey` uniqueness is not defined by repository DDL, and the three inserts are not one transaction. No `RolePermissions` or `UserRoles` grant.
- [`empconfig_override_shift_live_catalog_seed.sql`](../Bill_Software/corporate/business/sql/empconfig_override_shift_live_catalog_seed.sql) — **LIVE EmpConfig catalog seed (PR [#115](https://github.com/Aminrup-Technologies/Bill_Software/pull/115) merge `0ab39827fe76008abf2da8b3a674838e645474bb`).** Catalog-only `AdminOverride` + `AdminShiftAssignment` for `flamex_live` (metadata from parked `employee_config_permissions.sql`). Omits `AdminAttendanceDashboard` (grant script). No `RolePermissions`. **PR merge ≠ DB deploy.** User-confirmed LIVE seed execution counts: `AdminShiftAssignmentCount=1`, `AdminOverrideCount=1`. Working status: [`HANDOFF.md`](HANDOFF.md).
- [`live_nav_28_catalog_seed.sql`](../Bill_Software/corporate/business/sql/live_nav_28_catalog_seed.sql) — **LIVE 28-key catalog seed (PR [#116](https://github.com/Aminrup-Technologies/Bill_Software/pull/116) merge `2b292e2ee3dba44cb75ac4ac91c79085523531b3`).** Catalog-only insert of the **28** unresolved nav PermissionKeys with **newly derived** Module/SubModule/Feature/Description from Bill.Master + page evidence (not historical recovery). Evidence: [`live_28_catalog_seed_evidence.md`](live_28_catalog_seed_evidence.md). Excludes AAD / Override / ShiftAssignment. `flamex_live` guard; conflict = THROW; no grants. **PR merge ≠ DB deploy.** **Gap:** standalone PR #116 seed execution output is **not independently confirmed**; final LIVE 114/114 postflight is the confirmed catalog closure evidence (do not invent a #116 run transcript). Working status: [`HANDOFF.md`](HANDOFF.md).
- [`user_company_access_admin_aa_associates.sql`](../Bill_Software/corporate/business/sql/user_company_access_admin_aa_associates.sql) — Optional UAT membership helper for duplication target-company access.

## Invoice lineage (specialist, not page catalogs)

- [invoice_export_data_inventory.md](invoice_export_data_inventory.md)
- [invoice_insert_data_lineage.md](invoice_insert_data_lineage.md)
