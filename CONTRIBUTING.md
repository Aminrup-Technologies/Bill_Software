# Contributing to Project_FLMX

Canonical security contract: [`docs/22_Security_Baseline.md`](docs/22_Security_Baseline.md).  
Release baseline: `v2.1-security-foundation`.

> New modules inherit `AuthGuard` and `SecurePage`; they do not implement parallel authentication or authorization.

---

## 1. Branch Strategy

- **`Oct_to_Dec26_DevNSupport`** is the current GitHub default and the quarter trunk.
- **`Oct_to_Dec26_Support`** is the support and bug-fix integration line.
- **`Oct_to_Dec26_Development`** is the new-development and enhancement integration line.
- **`Oct_to_Dec26_Deployment`** is the standing working branch, the committed-and-merged baseline, and the release line. Stay on Deployment between tasks. Switch to Support or Development for the work, then return to Deployment. Publish UAT and LIVE from Deployment. Cut the next quarter branch from the final Deployment tip.
- **`master`** is the production record after a successful LIVE publish.
- Create a support ticket branch from Support. Create a development ticket branch from Development.
- Do not rewrite `v2.1-security-foundation` history.
- Do not change `AuthGuard`, `SecurePage`, `UserRoleAssignment`, or `UserCompanyAccess` without architectural review (see `.github/CODEOWNERS`).
- Operating map: [`docs/operations/branch-pipelines.md`](docs/operations/branch-pipelines.md).

## 2. PR Process

1. Open a PR against the matching pipeline branch, using the repository pull-request template. Support and bug fixes target `Oct_to_Dec26_Support`. Development and enhancements target `Oct_to_Dec26_Development`. Release merges target `Oct_to_Dec26_Deployment`.
2. Complete all four gates: **Security**, **Data**, **Regression**, **Scope**.
3. Keep the change scoped. List modules you intentionally did not touch.
4. Include test evidence and rollback impact.
5. Merge with a **merge commit** unless a later program says otherwise. Do not squash the Security Foundation history.

## 3. Security Baseline Requirement

Every PR that touches pages, WebMethods, print, SQL, session, or configuration must satisfy [`docs/22_Security_Baseline.md`](docs/22_Security_Baseline.md):

- Authentication → ActiveSessions → company membership → page permission → resource authorization → business operation.
- Menu visibility is not authorization.
- `CompanyID` is never trusted from client input.
- Kiosk (`tbl_card_login`) stays isolated from ERP auth.

Protected assets: `AuthGuard.cs`, `SecurePage.cs`, `UserRoleAssignment.cs`, `UserCompanyAccess.sql`, `docs/22_Security_Baseline.md`.

## 4. Data Access Standard

- Parameterize all SQL. No concatenation of identifiers or tenant values.
- Use `using` blocks for `SqlConnection`, `SqlCommand`, and `SqlDataReader`.
- Do not introduce a second data-access stack alongside existing ADO.NET.
- Preserve transaction and `tbl_SystemNotification` behavior.
- Filter tenant data with validated `Session["CompanyID"]` / `CompanyContext.CurrentCompanyID` (or the documented ownership predicate).

## 5. Regression Rule

Do not change business rules unless the PR states that change explicitly.

Do not migrate to ASP.NET Identity or JWT. Do not start another AuthN/AuthZ rewrite. Decision #8 (`ReportingManagerId`), Decision #9 (HQ cross-company), kiosk isolation, `machineKey` rotation, and secret cutover remain documented boundaries.
