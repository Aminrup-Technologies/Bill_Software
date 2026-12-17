# X-19 — live `flamex_uat` re-verification (2026-12-17)

**Ticket:** FLMX-SR-022 · iTop R-000346 · parent R-000345  
**Mode:** read-only. No schema, data, procedure, or application change.  
**Identity:** server `WIN-8H6JMQBVGP2\MSSQLSERVER2017`, database `flamex_uat`, login `flmxuat`, MCP `user-flamex_uat`.  
**Scope:** Gate 2 §15 item 2. Formal X-18 LIVE census is not a substitute for this UAT re-check.

**Repository state:** recorded evidence included in local commit `101fa879df80b1d192c8091a61376855727f930b`. That file was not in parent `9850cb394d49d2093d219b459797a67cbd97f881`. The SR-040 commit is local and unpushed. This SR-042 working-tree copy is not a new evidence collection.
This record is evidence only. It does **not** approve Gate 2, authorize Gate 3, start X-30 design, or authorize warehouse, stock, or master writes. `list_constraints` UNIQUE returned an empty error; uniqueness was taken from `describe_table`, `list_indexes`, `sys.indexes`, and `sys.key_constraints`.

## CompanyID presence

| Object | CompanyID | Nullability / default | Rows by company |
|--------|-----------|------------------------|-----------------|
| `tbl_State` | present `int` | NOT NULL DEFAULT `(1)` | company 1 = 30 |
| `tbl_City` | present `int` | NOT NULL DEFAULT `(1)` | company 1 = 54 |
| `tbl_Vat_Master` | present `int` | NOT NULL DEFAULT `(1)` | company 1 = 5 |
| `tbl_Factory` | present `int` | NOT NULL DEFAULT `(1)` | company 1 = 2; company 2 = 4 |
| `tbl_representative` | present `int` | NOT NULL DEFAULT `(1)` | company 1 = 3; company 2 = 4 |
| `tbl_ClientRegAddress` | present `int` | NOT NULL DEFAULT `(1)` | company 1 = 31; company 2 = 4 |
| `tbl_Quotaion_details` | present `int` | NOT NULL, **no default** | company 1 = 496; company 2 = 4 |
| `tbl_Invoice_details` | present `int` | NOT NULL DEFAULT `(1)` | company 1 = 38 |
| `tbl_Proforma_Details` | present `int` | NOT NULL DEFAULT `(1)` | company 1 = 15 |
| `tbl_RequisitionNew` | present `int` | NOT NULL DEFAULT `(1)` | company 1 = 37 |
| `tbl_PO_Items` | present `int` | NOT NULL DEFAULT `(1)` | company 1 = 28 |
| `tbl_invoice_payment` | absent | — | 0 rows |
| `tbl_invoice_due` | absent | — | 0 rows |
| `tbl_invoice_payment_tds` | absent | — | 0 rows |
| `tbl_PO_PartySnapshot` | absent | — | 27 rows |
| `tbl_PO_PaymentDetails` | absent | — | 0 rows |
| `tbl_purches_details` | absent | — | 341 rows |
| `tbl_Purchess_payment` | absent | — | 1 row |
| `tbl_purches_due` | absent | — | 166 rows |
| `tbl_SalesVisitResponses` | absent | — | 25 rows |
| `tbl_Expenses` | absent | — | 2 rows |
| `tbl_qsHydrentDetails` | absent | — | 0 rows |
| `tbl_StockAdjustments` | absent | — | 126 rows |
| `Stores` | absent | — | 3 rows |
| `tbl_Product` | absent | — | 0 rows |
| `tbl_parentProduct` | absent | — | 0 rows |

Related 8 Sep root facts also re-checked: `tbl_Chalan` CompanyID NOT NULL DEFAULT `(1)`, 35 rows all company 1; `tbl_Proforma` CompanyID NOT NULL DEFAULT `(1)`, 8 rows all company 1 (8 Sep catalog had 7).

Every §7.2 child listed above exists on this UAT copy. Children without `CompanyID` match the Gate 2 §7.2 “none” column.

## Duplicate reference values

- Cross-company duplicate state names: **0**. Cross-company duplicate city names: **0**. Cross-company duplicate VAT rates: **0**. Those three tables have no company 2 rows on this copy.
- Same-company duplicate: state name `Kerala` appears **2** times in company 1.
- City (`City_Name`, `State_Name`) duplicates: **0**. VAT rate duplicates: **0**.

## `tbl_StockAdjustments.Applied`

UAT object is **present** (LIVE absence remains the separately accepted X-18 fact). 126 rows, all `Applied = false`, all `AppliedAt` NULL. No `StoreID`, no `CompanyID`. `ProductID` is `varchar(50)`.

## `Stores.StoreId` uniqueness

- Rows: 3, all `IsActive = 1`, no blank `StoreId`.
- Current data: 3 distinct `StoreId` values (`STR001`, `STR002`, `STR003`). Zero data duplicates.
- Schema: `StoreId` is `varchar(50) NOT NULL`. Only key/index is PK `Id` (`PK__Stores__3214EC0775D140AB`). No unique constraint or unique index on `StoreId`. Zero data dups is not schema enforcement.
- Names: `STR002` and `STR003` both store `Site Warehouse`.
- No `CompanyID`.

## Legacy product pair

`tbl_Product` **0** rows. `tbl_parentProduct` **0** rows. Neither has `CompanyID`. `tbl_Product` still has `FK_tbl_Product_tbl_parentProduct` CASCADE.

## What this does not close

Gate 2 stays **BLOCKED**. Gate 3 stays **NOT AUTHORIZED**. X-20, X-21, and X-22 are unchanged. X-30 store-key design remains **NOT STARTED**. Repository-owner Gate 2 approval is still pending. Warehouse CRUD, stock repair, opening stock, GRN, transfer, sale-store issue, and low-stock reminder stay unauthorized.
