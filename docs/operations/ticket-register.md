# Ticket register — Project_FLMX (Bill_Software)

Local mirror of iTop UserRequests for this repo only. One local ticket maps to one iTop UserRequest. Do not reuse IDs.

Scheme: `FLMX-{IR|SR|CR}-nnn` (example `FLMX-IR-001`). Status moves Proposed → Confirmed → Done. iTop itself stays at resolved until a person closes it.

Support branch: `Oct_to_Dec26_DevNSupport`.

iTop: `https://support.aminruptechnologies.co.in`. Account `AT012`. Credentials: repo-root `.itop.local.env` (gitignored). Org 7 (Flame-ex), caller 10.

| Local ID | Type | Title | Status | iTop ref | Notes |
|----------|------|-------|--------|----------|-------|
| FLMX-SR-001 | SR | REST smoke test — confirm email trigger | new | R-000330 | id 325. Trigger 4 fired. Caller mail sent. Team action 6 was `No recipient` because `service_id` was still 0. |
| FLMX-SR-002 | SR | REST smoke test — iTop new-ticket trigger | resolved | R-000331 | id 326. Create, assign (team 8 / agent 13), pending, assign again, reassign (agent 6), resolve. Each iTop trigger mailed. Not closed. |
| FLMX-SR-003 | SR | List non-resolved iTop UserRequests | Proposed | | Read-only pull of portal tickets whose status is not resolved or closed. Not created in iTop until confirmed. |
| FLMX-SR-004 | SR | Restrict iTop rules to Flame-ex | Done | | No iTop UserRequest. User declined create. Flame-ex org scope is in the rules and the REST playbook. |
