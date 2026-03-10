CREATE TABLE [Schedule] (
    [ScheduleID_PK] INT PRIMARY KEY IDENTITY(1,1),
    [UserID_FK] INT NOT NULL,
    [ScheduleDate] DATE NOT NULL,
    [TimeStart] TIME NOT NULL,
    [TimeOut] TIME NOT NULL,
    [Notes] VARCHAR(20) NULL,
    [CreatedAt] DATETIME DEFAULT GETDATE(),
    [UpdatedAt] DATETIME DEFAULT GETDATE(),
    [Status] VARCHAR(20) NOT NULL DEFAULT 'Active',
    CONSTRAINT [FK_Schedule_SystemUser] FOREIGN KEY ([UserID_FK]) REFERENCES [SystemUser]([UserID])
);
