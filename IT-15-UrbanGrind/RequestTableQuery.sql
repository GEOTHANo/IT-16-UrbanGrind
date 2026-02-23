-- SQL Query to manually create the Requests table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Requests]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Requests] (
        [RequestID] INT IDENTITY(1,1) NOT NULL,
        [UserID] INT NOT NULL,                          -- The user making the request
        [RequestType] NVARCHAR(50) NOT NULL,           -- Leave, Document, Schedule, etc.
        [Description] TEXT NOT NULL,                   -- Details
        [From] DATE NOT NULL,                          -- Start date
        [To] DATE NOT NULL,                            -- End date
        [Attachment] NVARCHAR(255) NULL,               -- File path or name
        [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending', -- Pending, Approved, Disapproved
        [CreatedAt] DATETIME NOT NULL DEFAULT GETDATE(),
        [UpdatedAt] DATETIME NOT NULL DEFAULT GETDATE(),
        [ProcessedBy] INT NULL,                        -- Admin/Manager who approved/disapproved
        
        CONSTRAINT [PK_Requests] PRIMARY KEY CLUSTERED ([RequestID] ASC),
        
        CONSTRAINT [FK_Requests_SystemUser_UserID] FOREIGN KEY ([UserID]) 
            REFERENCES [dbo].[SystemUser] ([UserID]),
            
        CONSTRAINT [FK_Requests_SystemUser_ProcessedBy] FOREIGN KEY ([ProcessedBy]) 
            REFERENCES [dbo].[SystemUser] ([UserID])
    );
END
GO
