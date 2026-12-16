# Ticket register — Project_FLMX (Bill_Software)

Local mirror of iTop UserRequests for this repo only. One local ticket maps to one iTop UserRequest. Do not reuse IDs.

Scheme: `FLMX-{IR|SR|CR}-nnn` (example `FLMX-IR-001`). Status moves Proposed → Confirmed → Done. iTop itself stays at resolved until a person closes it.

Support branch: `Oct_to_Dec26_DevNSupport`.

iTop: `https://support.aminruptechnologies.co.in`. Account `AT012`. Credentials: repo-root `.itop.local.env` (gitignored). Org 7 (Flame-ex), caller 10.

| Local ID | Type | Title | Status | iTop ref | Notes |
|----------|------|-------|--------|----------|-------|
| FLMX-SR-001 | SR | REST smoke test — confirm email trigger | Done | R-000330 | id 325. Trigger 4 fired. Caller mail sent. Team mail had no recipient because service_id was 0. Assigned team 8 / agent 13, then resolved. Not closed. |
| FLMX-SR-002 | SR | REST smoke test — iTop new-ticket trigger | resolved | R-000331 | id 326. Create, assign (team 8 / agent 13), pending, assign again, reassign (agent 6), resolve. Each iTop trigger mailed. Not closed. |
| FLMX-SR-003 | SR | List non-resolved iTop UserRequests | Proposed | | Read-only pull of portal tickets whose status is not resolved or closed. Not created in iTop until confirmed. |
| FLMX-SR-004 | SR | Restrict iTop rules to Flame-ex | Done | | No iTop UserRequest. User declined create. Flame-ex org scope is in the rules and the REST playbook. |
| FLMX-SR-005 | SR | List Flame-ex tickets excluding resolved | Proposed | | Read-only. org 7, status not resolved. Not created in iTop until confirmed. |
| FLMX-SR-006 | SR | Resolve empty New Client report R-000323 | Done | R-000323 | id 318. Blank New_client.aspx report from FLM037, no screenshot, no code change. Assigned, resolved as assistance, then closed on request. |
| FLMX-SR-007 | SR | Pull context for R-000322 | Proposed | | Read-only context for the existing Flame-ex visit-planner report. Not created in iTop until confirmed. |
| FLMX-IR-001 | IR | Visit planner calendar omits field updates | Done | R-000332 | id 327. Parent R-000322 resolved with it. Calendar loads visits with the page. Confirmed on localhost against flamex_live. Q4 branch Oct_to_Dec26_DevNSupport at 7c6be0d. Not closed. |
| FLMX-SR-008 | SR | Refresh Flame-ex assigned and pending tickets | Proposed | | Read-only. org 7, status assigned or pending. Not created in iTop until confirmed. |
| FLMX-IR-002 | IR | Quotation create and edit workflow R-000321 | Done | R-000321 | id 316. Resolved as assistance. Save rejects a missing unit, a non-whole GST percent, and over-length fields before insert. Service_tax_rate is sent as int. Same checks on Create and Edit. Working copy on Oct_to_Dec26_DevNSupport, not committed. Not closed. |
| FLMX-SR-009 | SR | Inventory discardable worktrees and build output | Done | R-000334 | id 329. org 7. Assigned team 8 / agent 13, then resolved as assistance. Removed wt-pr118, wt-pr119, wt-pr120, and review-stash-0. Cleared main bin, obj, and .vs. Kept identity-hardening worktree, review-stash-1, review-stash-2, stashes, and packages. Debug Any CPU build succeeded locally at 08:19; bin and obj recreated. No pull request. Not closed. |
| FLMX-SR-010 | SR | Recheck whether R-000321 was resolved | Proposed | | Read-only. R-000321 id 316 still assigned. Not created in iTop until confirmed. |
| FLMX-SR-011 | SR | UAT check of quotation save guard | Proposed | | Localhost Create_quotation.aspx against flamex_uat. Create saved QTN/FE/26-27/4. Not created in iTop until confirmed. |
| FLMX-IR-003 | IR | Edit quotation cart crashes on a fractional GST percent | Done | R-000335 | id 330. org 7. Resolved as assistance. Loaded Service_tax_rate is int, so SaveCartToViewState threw before the cart check. Working copy converts tax, rate, and discount to text before that write. Confirmed on flamex_uat QTN/FE/26-27/4. No pull request. Not committed. Not closed. |
| FLMX-CR-001 | CR | Let Edit change the assigned sales person | Done | R-000336 | id 331. org 7. Resolved as assistance. Edit step 1 saves the selected sales person on update and on a new version. flamex_uat QTN/FE/26-27/4 version 3 stores Hira Lal Lodhi (FLM04) with lines 1210 K and 1306. No pull request. Not committed. Not closed. |
