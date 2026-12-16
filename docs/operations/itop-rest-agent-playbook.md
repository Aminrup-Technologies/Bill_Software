# iTop REST agent playbook — Project_FLMX (Bill_Software)

Short helper for agents. Credentials stay in repo-root `.itop.local.env` (template: `.itop.local.env.example`). Never print `ITOP_AUTH_PWD`. Never put the password in Windows User or Machine environment variables.

Confirmed for this workspace (`AT012`, org Flame-ex only):

- `org_id` 7, `caller_id` 10
- Reads and writes stay on Flame-ex. `AT012` can also see ATS (`org_id` 6). Do not return or change those tickets.
- Every `UserRequest` OQL key includes `org_id = 7`. Create sets `org_id` to 7.
- IR `service_id` 2 + subcategory 52; SR 2 + 53; CR 4 + 54
- Assign only when asked: `team_id` 8, `agent_id` 13 (CR may use 6). Those rows are not readable by `AT012`.

Service mapping:

| Type | service_id | servicesubcategory_id |
|------|------------|------------------------|
| IR | 2 | 52 |
| SR | 2 | 53 |
| CR | 4 | 54 |

Team on assign: `team_id` 8 (IT Support).

Gates: create only after the user confirms type + title; assign only when asked; resolve when the git work for that ticket is done or the user says resolve; never `ev_close` unless that turn explicitly asks.

## Load `.itop.local.env` into the process

Run from the git root. This sets `Env:ITOP_*` for the current PowerShell process only.

```powershell
$root = git rev-parse --show-toplevel
$envFile = Join-Path $root ".itop.local.env"
if (-not (Test-Path $envFile)) { throw "Missing $envFile — copy .itop.local.env.example and fill it." }
Get-Content $envFile | ForEach-Object {
  $line = $_.Trim()
  if ($line -eq "" -or $line.StartsWith("#")) { return }
  $eq = $line.IndexOf("=")
  if ($eq -lt 1) { return }
  $name = $line.Substring(0, $eq).Trim()
  $value = $line.Substring($eq + 1).Trim()
  Set-Item -Path "Env:$name" -Value $value
}
```

## POST helper

```powershell
function Invoke-ItopRest {
  param([Parameter(Mandatory)][hashtable]$Payload)
  $uri = "$($env:ITOP_BASE_URL.TrimEnd('/'))/webservices/rest.php"
  $body = @{
    version    = "1.3"
    auth_user  = $env:ITOP_AUTH_USER
    auth_pwd   = $env:ITOP_AUTH_PWD
    json_data  = ($Payload | ConvertTo-Json -Compress -Depth 8)
  }
  Invoke-RestMethod -Method Post -Uri $uri -Body $body
}
```

## Smoke (`list_operations`)

Expect `code` 0. Do not write the password to the host or the transcript.

```powershell
$smoke = Invoke-ItopRest -Payload @{ operation = "list_operations" }
"code=$($smoke.code) message=$($smoke.message)"
```

## Read UserRequests

Scope the key to Flame-ex. Open tickets:

```powershell
Invoke-ItopRest -Payload @{
  operation     = "core/get"
  class         = "UserRequest"
  key           = "SELECT UserRequest WHERE org_id = 7 AND status NOT IN ('resolved', 'closed')"
  output_fields = "id,ref,title,status,priority,start_date,last_update,caller_id_friendlyname,agent_id_friendlyname"
}
```

## Create UserRequest

Only after the user confirms the proposed ticket. Set `service_id` and `servicesubcategory_id` in this same create. `AT012` cannot pass a numeric service id (`Invalid object Service::2`). Use an OQL key. A later update does not replay `Ticket - New Trigger`, so the team mail (`lnkContactToService`) never gets a recipient.

```powershell
$created = Invoke-ItopRest -Payload @{
  operation     = "core/create"
  class         = "UserRequest"
  comment       = "Created from Project_FLMX ticket register"
  output_fields = "id,ref"
  fields        = @{
    org_id                 = 7
    caller_id              = 10
    title                  = "<title>"
    description            = "<description>"
    service_id             = "SELECT Service WHERE id = 2"
    servicesubcategory_id  = "SELECT ServiceSubcategory WHERE id = 52"
  }
}
"code=$($created.code) ref=$($created.objects.PSObject.Properties.Value.fields.ref)"
```

Put the local register id at the start of `title`. When the new request follows an existing Flame-ex ticket, set `parent_request_id` in the same create to `SELECT UserRequest WHERE ref = '<R-xxxxx>' AND org_id = 7`. A description sentence is not the parent link.

## Assign (`ev_assign`)

Only when the user asks. Prefer `core/apply_stimulus`.

```powershell
Invoke-ItopRest -Payload @{
  operation = "core/apply_stimulus"
  class     = "UserRequest"
  key       = "SELECT UserRequest WHERE ref = '<R-xxxxx>'"
  stimulus  = "ev_assign"
  comment   = "Assign requested in chat"
  fields    = @{
    team_id  = "SELECT Team WHERE id = 8"
    agent_id = "SELECT Person WHERE id = 13"
  }
}
```

`ev_assign` is valid from `new` and from `pending`. On an already assigned ticket use `ev_reassign`.

## Pending (`ev_pending`)

Only when the user asks, and only from `assigned`. `pending_reason` is required. Returning to work is `ev_assign` again.

```powershell
Invoke-ItopRest -Payload @{
  operation = "core/apply_stimulus"
  class     = "UserRequest"
  key       = "SELECT UserRequest WHERE ref = '<R-xxxxx>'"
  stimulus  = "ev_pending"
  comment   = "Pending requested in chat"
  fields    = @{
    pending_reason = "<why it is waiting>"
  }
}
```

## Reassign (`ev_reassign`)

Only when the user asks, and only while the ticket is `assigned`.

```powershell
Invoke-ItopRest -Payload @{
  operation = "core/apply_stimulus"
  class     = "UserRequest"
  key       = "SELECT UserRequest WHERE ref = '<R-xxxxx>'"
  stimulus  = "ev_reassign"
  comment   = "Reassign requested in chat"
  fields    = @{
    team_id  = "SELECT Team WHERE id = 8"
    agent_id = "SELECT Person WHERE id = 6"
  }
}
```

## Resolve (`ev_resolve`)

When the git work for that ticket is done, or the user says resolve. Solution is HTML.

```powershell
Invoke-ItopRest -Payload @{
  operation = "core/apply_stimulus"
  class     = "UserRequest"
  key       = "SELECT UserRequest WHERE ref = '<R-xxxxx>'"
  stimulus  = "ev_resolve"
  comment   = "Resolved from Project_FLMX git work"
  fields    = @{
    resolution_code = "assistance"
    solution        = "<p>Register id, root cause, outcome, and PR URL.</p>"
  }
}
```

Do not call `ev_close` from these samples.
