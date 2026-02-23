-- Drop the existing Sales table if it exists
IF OBJECT_ID('dbo.Sales', 'U') IS NOT NULL
DROP TABLE dbo.Sales;
GO

-- Recreate the Sales table with BranchID connection
CREATE TABLE dbo.Sales (
    SalesID INT IDENTITY(1,1) NOT NULL,
    BranchID INT NULL,
    IncomeDetails TEXT NOT NULL,
    IncomeAmount DECIMAL(18, 2) NOT NULL,
    IncomeStart DATE NOT NULL,
    IncomeEnd DATE NOT NULL,
    CreatedAt DATETIME DEFAULT GETDATE() NOT NULL,
    UpdatedAt DATETIME DEFAULT GETDATE() NOT NULL,
    IsActive BIT DEFAULT 1 NOT NULL,
    
    PRIMARY KEY CLUSTERED (SalesID ASC),
    CONSTRAINT FK_Sales_Branch FOREIGN KEY (BranchID) REFERENCES dbo.Branch(BranchID) ON DELETE SET NULL
);
GO
