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
