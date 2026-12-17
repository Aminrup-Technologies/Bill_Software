# M1–M3 remaining master facts (2026-12-17)

**Ticket:** FLMX-SR-023 · iTop R-000347 · parent R-000345  
**Mode:** read-only. No master schema change, no category merge, no product write.

**Repository state:** recorded evidence included in local commit `101fa879df80b1d192c8091a61376855727f930b`. That file was not in parent `9850cb394d49d2093d219b459797a67cbd97f881`. The SR-040 commit is local and unpushed. This SR-042 working-tree copy is not a new evidence collection.
This record is evidence only. It does **not** authorize warehouse CRUD, stock repair, Gate 3, or further category merges.

## M2 category in use versus delete

Live `flamex_uat` (`WIN-8H6JMQBVGP2\MSSQLSERVER2017` / `flmxuat`):

- `tbl_NewparentProduct`: 24 rows, all `CompanyID` 1. Names include duplicate `SUPPLY OF WELDING ACCESSORIES` on id 14 (72 products) and id 20 (0 products). No `[RETIRED-FLM-10]` name on UAT.
- `tbl_NewProduct`: 1441 rows, all company 1. `parentId` null count **0**. Orphan `parentId` (no matching category) **0**. Product category name versus parent name mismatch **0**.
- FK `FK_tbl_NewProduct_tbl_NewparentProduct` (`parentId` → `tbl_NewparentProduct.id`) is `NO_ACTION` / `NO_ACTION`.
- Categories with at least one product `parentId`: **17**. Categories with none: **7** (ids 13, 15, 17, 18, 19, 20, 23).
- `newproductparent.aspx.cs` deletes `tbl_NewparentProduct` by `id` and `CompanyID` and does not query `tbl_NewProduct` first. On this copy, deleting an in-use category would fail at the FK. An empty category can be deleted. The catch shows a generic error.

## M2 FLM-10 retired picker visibility

`flamex_uat` has **0** retired FLM-10 names, so UAT pickers cannot show those retired rows.

`flamex_live` (`flamexliveapp`): 42 category rows; **2** retired keep-rows remain:

| id | Name | Products |
|----|------|----------|
| 20 | `[RETIRED-FLM-10] SUPPLY OF WELDING ACCESSORIES #20` | 0 |
| 43 | `[RETIRED-FLM-10] SUPPLY OF TOOLS #43` | 0 |

No picker query in the files read filters `RETIRED-FLM-10`. Company-scoped lists that would still return those live rows:

- `Create_quotation.aspx.cs` `select ProductOrServiceCat from tbl_NewparentProduct WHERE CompanyID = @CompanyID`
- `Edit_quatation_v2.aspx.cs` and `edit_purchaseorder.aspx.cs` same company filter

Unscoped lists that would also return them:

- `Purches_exting_vendor.aspx.cs` `SELECT DISTINCT ProductOrServiceCat FROM tbl_NewparentProduct`
- `search_products.aspx.cs`, `ImportProducts.aspx.cs`, `EditPurchase.aspx.cs`, `PrimaryServiceTerms.aspx.cs`, `Edit_quatation.aspx.cs`

A7 UI smoke was not run. Code and live rows support the residual risk already recorded on FLM-10: retired names can still appear in pickers.

## M3 orphan product editor

`NewUpdate_product.aspx` exists and uses `Bill.Master`. The class is `SecurePage` with permission key `newproduct_master`. `Bill.Master` links **Product Name** to `newproduct_master.aspx` only. No other `.cs` file in `corporate/business/app` navigates to `NewUpdate_product`. The page can still be opened by URL. Load reads `tbl_NewProduct` with concatenated `Id` and no `CompanyID` predicate. Tax list reads `tbl_New_Vat_Master`, not `tbl_Vat_Master`.

## What this does not start

M4–M10 stay blocked. No warehouse page, stock write, opening-stock change, GRN table, transfer, sale-store issue, or low-stock reminder was started.
