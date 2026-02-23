-- SQL Query for Manual Addition of Notifications Table in SSMS

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Notifications]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Notifications] (
        [NotificationID] INT IDENTITY(1,1) NOT NULL,
        [UserID] INT NULL,
        [BranchID] INT NULL,
        [Type] NVARCHAR(50) NOT NULL,
        [Priority] NVARCHAR(10) NOT NULL DEFAULT 'Low',
        [Title] NVARCHAR(100) NOT NULL,
        [Message] TEXT NOT NULL,
        [Status] NVARCHAR(10) NOT NULL DEFAULT 'Unread',
        [SenderID] INT NULL,
        [CreatedAt] DATETIME NOT NULL DEFAULT GETDATE(),
        [UpdatedAt] DATETIME NOT NULL DEFAULT GETDATE(),
        [IsActive] BIT NOT NULL DEFAULT 1,
        CONSTRAINT [PK_Notifications] PRIMARY KEY CLUSTERED ([NotificationID] ASC),
        CONSTRAINT [FK_Notifications_SystemUser_UserID] FOREIGN KEY ([UserID]) REFERENCES [dbo].[SystemUser] ([UserID]),
        CONSTRAINT [FK_Notifications_SystemUser_SenderID] FOREIGN KEY ([SenderID]) REFERENCES [dbo].[SystemUser] ([UserID]),
        CONSTRAINT [FK_Notifications_Branch_BranchID] FOREIGN KEY ([BranchID]) REFERENCES [dbo].[Branch] ([BranchID])
    );
END
GO
