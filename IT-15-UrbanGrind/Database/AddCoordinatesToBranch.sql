-- Increase Address column length for longer geocoded addresses
ALTER TABLE [dbo].[Branch]
ALTER COLUMN [Address] NVARCHAR(255) NULL;

-- Add Latitude and Longitude columns to Branch table for weather integration
IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'[dbo].[Branch]') 
               AND name = 'Latitude')
BEGIN
    ALTER TABLE [dbo].[Branch]
    ADD [Latitude] DECIMAL(10, 8) NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'[dbo].[Branch]') 
               AND name = 'Longitude')
BEGIN
    ALTER TABLE [dbo].[Branch]
    ADD [Longitude] DECIMAL(11, 8) NULL;
END
