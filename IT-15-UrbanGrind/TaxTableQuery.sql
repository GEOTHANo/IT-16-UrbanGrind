-- SQL Query for Manual Addition in SSMS

-- 1. Add IsActive to Sales table if not exists
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Sales]') AND name = N'IsActive')
BEGIN
    ALTER TABLE [dbo].[Sales] ADD [IsActive] BIT NOT NULL DEFAULT 1;
END
GO

-- 2. Create Tax table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Taxes]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Taxes] (
        [TaxID] INT IDENTITY(1,1) NOT NULL,
        [TaxName] NVARCHAR(50) NOT NULL,
        [TaxPercentage] DECIMAL(3,2) NOT NULL,
        [TaxDescription] TEXT NULL,
        [CreatedAt] DATETIME NOT NULL DEFAULT GETDATE(),
        [UpdatedAt] DATETIME NOT NULL DEFAULT GETDATE(),
        [IsActive] BIT NOT NULL DEFAULT 1,
        CONSTRAINT [PK_Taxes] PRIMARY KEY CLUSTERED ([TaxID] ASC)
    );
END
GO
