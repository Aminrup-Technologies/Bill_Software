-- Product planning values for a later low-stock reminder.
-- MSL_Value and MinTBO_Value live on tbl_NewProduct.
-- tbl_purches_details keeps the values that were set on that voucher.
-- Safe to run more than once. Apply on each catalog before the pages are deployed.
-- This script does not target a live catalog by itself.

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'[dbo].[tbl_NewProduct]')
      AND name = 'MSL_Value'
)
BEGIN
    ALTER TABLE [dbo].[tbl_NewProduct]
    ADD MSL_Value DECIMAL(18, 3) NOT NULL
        CONSTRAINT DF_tbl_NewProduct_MSL_Value DEFAULT (0);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'[dbo].[tbl_NewProduct]')
      AND name = 'MinTBO_Value'
)
BEGIN
    ALTER TABLE [dbo].[tbl_NewProduct]
    ADD MinTBO_Value DECIMAL(18, 3) NOT NULL
        CONSTRAINT DF_tbl_NewProduct_MinTBO_Value DEFAULT (0);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'[dbo].[tbl_purches_details]')
      AND name = 'MSL_Value'
)
BEGIN
    ALTER TABLE [dbo].[tbl_purches_details]
    ADD MSL_Value DECIMAL(18, 3) NOT NULL
        CONSTRAINT DF_tbl_purches_details_MSL_Value DEFAULT (0);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'[dbo].[tbl_purches_details]')
      AND name = 'MinTBO_Value'
)
BEGIN
    ALTER TABLE [dbo].[tbl_purches_details]
    ADD MinTBO_Value DECIMAL(18, 3) NOT NULL
        CONSTRAINT DF_tbl_purches_details_MinTBO_Value DEFAULT (0);
END
GO
