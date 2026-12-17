# Oct–Dec 2026 branch pipelines

GitHub default: `Oct_to_Dec26_DevNSupport`.

Standing working branch: `Oct_to_Dec26_Deployment`.

This file is the operating map for the current quarter. Create one ticket branch per ticket. Open the pull request into the matching pipeline branch. Do not commit directly on the quarter default, Support, Development, or Deployment branches.

## Standing branch and switches

Stay on `Oct_to_Dec26_Deployment` between tasks.

Before a task starts, switch to the pipeline that matches the work:

- Support and bug fixing: `Oct_to_Dec26_Support`
- New development and enhancement: `Oct_to_Dec26_Development`

Do the ticket work on that pipeline. After the task completes, return to `Oct_to_Dec26_Deployment`. Release, UAT publish, and LIVE publish happen from Deployment only.

`Oct_to_Dec26_Deployment` is the baseline of committed and merged work for this quarter. After Support or Development work is accepted and merged, land that result on Deployment. Cut the next quarter branch, and its Support, Development, and Deployment children, from the final Deployment tip.

The agent suggests that switch before the task starts and again when the task completes. Do not start the code or docs change on Deployment. Do not leave the checkout on Support or Development after the task is finished.

## Branches

| Branch | Use |
|---|---|
| `Oct_to_Dec26_DevNSupport` | Quarter default and integration trunk. |
| `Oct_to_Dec26_Support` | Support and bug-fix integration. IR and urgent SR work lands here. |
| `Oct_to_Dec26_Development` | New development and enhancement integration. CR work lands here. |
| `Oct_to_Dec26_Deployment` | Standing working branch, committed-and-merged baseline, release line, and next-quarter base. IIS publishes from this branch only. |
| `support/FLMX-IR-nnn-short` or `support/FLMX-SR-nnn-short` | One support ticket. Branch from Support. PR into Support. |
| `feature/FLMX-CR-nnn-short` | One development ticket. Branch from Development. PR into Development. |
| `master` | Production record after a successful LIVE publish. |

## Current parked work

| Work | Pipeline | Ticket branch | Tip |
|---|---|---|---|
| Published quarter baseline | Deployment | none | `d43523c` |
| Register, freight notes, and governance docs | Support | `support/FLMX-register-and-governance` | `74855bc` |
| FLMX-IR-006 Add Purchase MSL fallback | Support | `support/FLMX-IR-006-add-purchase-msl` | `63b6f46` |
| FLMX-CR-036 Delete Document atomic delete | Development | `feature/FLMX-CR-036-delete-document` | `5db2478` |

Deployment stays on the published Oct tip until a release is accepted. Do not put CR-036 on Deployment until that release decision.

## Daily flow

1. Support ticket: branch from `Oct_to_Dec26_Support`, PR into Support, then merge Support into the quarter default and into Development.
2. Development ticket: first merge Support into Development if Support moved, then branch from Development and PR into Development.
3. Release: merge the accepted Support or Development tip into Deployment, publish that SHA to UAT, then publish the same SHA to LIVE after sign-off. Tag `deploy-YYYYMMDD-nn`. Update `master` after LIVE.
4. LIVE hotfix: branch from Deployment, merge into Support, then Deployment, then merge that hotfix into the quarter default and Development.

## Holds

- `Web.config` and publish profiles stay environment-local.
- Open PRs #90, #91, and #96 still target `master` and stay there until a separate decision.
- Warehouse CR-004 through CR-035 stay without a branch until implementation is authorized.
- `origin/DeploymentPhaseWorks` stays frozen.
