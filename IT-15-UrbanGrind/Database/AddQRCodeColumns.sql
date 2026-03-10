-- Add QRCodePath and QRCodeGeneratedDate column to Employee table
IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'[dbo].[Employee]') 
               AND name = 'QRCodePath')
BEGIN
    ALTER TABLE [dbo].[Employee]
    ADD [QRCodePath] NVARCHAR(255) NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'[dbo].[Employee]') 
               AND name = 'QRCodeGeneratedDate')
BEGIN
    ALTER TABLE [dbo].[Employee]
    ADD [QRCodeGeneratedDate] DATETIME NULL;
END
