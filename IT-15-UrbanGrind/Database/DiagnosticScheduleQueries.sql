-- Diagnostic Query to Check Schedule Data
-- Run this to see what schedule data exists in your database

-- 1. Check all active schedules
SELECT 
    s.[ScheduleID_PK],
    s.[UserID_FK],
    u.[Username],
    e.[FullName],
    s.[ScheduleDate],
    s.[TimeStart],
    s.[TimeOut],
    s.[Status],
    s.[CreatedAt],
    s.[UpdatedAt]
FROM [Schedule] s
LEFT JOIN [SystemUser] u ON s.[UserID_FK] = u.[UserID]
LEFT JOIN [Employee] e ON u.[EmployeeID] = e.[EmployeeID]
ORDER BY s.[ScheduleDate] DESC;

-- 2. Check current week's date range
SELECT 
    CAST(GETDATE() AS DATE) as [TodayDate],
    DATEPART(dw, GETDATE()) as [DayOfWeekNumber],
    DATENAME(dw, GETDATE()) as [DayOfWeekName],
    CAST(GETDATE() AS DATE) - ((DATEPART(dw, GETDATE()) - 2 + 7) % 7) as [MondayOfWeek],
    CAST(GETDATE() AS DATE) - ((DATEPART(dw, GETDATE()) - 2 + 7) % 7) + 6 as [SundayOfWeek];

-- 3. Check schedules for current week ONLY
DECLARE @WeekStart DATE = CAST(GETDATE() AS DATE) - ((DATEPART(dw, GETDATE()) - 2 + 7) % 7)
DECLARE @WeekEnd DATE = @WeekStart + 6

SELECT 
    s.[ScheduleID_PK],
    s.[UserID_FK],
    u.[Username],
    e.[FullName],
    s.[ScheduleDate],
    s.[TimeStart],
    s.[TimeOut],
    s.[Status]
FROM [Schedule] s
LEFT JOIN [SystemUser] u ON s.[UserID_FK] = u.[UserID]
LEFT JOIN [Employee] e ON u.[EmployeeID] = e.[EmployeeID]
WHERE s.[ScheduleDate] >= @WeekStart 
AND s.[ScheduleDate] <= @WeekEnd
AND s.[Status] = 'Active'
ORDER BY s.[ScheduleDate];

-- 4. Check Active schedules by user
SELECT 
    u.[UserID],
    u.[Username],
    e.[FullName],
    COUNT(s.[ScheduleID_PK]) as [ScheduleCount],
    MIN(s.[ScheduleDate]) as [EarliestSchedule],
    MAX(s.[ScheduleDate]) as [LatestSchedule]
FROM [SystemUser] u
LEFT JOIN [Employee] e ON u.[EmployeeID] = e.[EmployeeID]
LEFT JOIN [Schedule] s ON u.[UserID] = s.[UserID_FK] AND s.[Status] = 'Active'
WHERE u.[Status] = 'Active'
GROUP BY u.[UserID], u.[Username], e.[FullName]
ORDER BY [ScheduleCount] DESC;

-- 5. Check SystemUser and Employee relationship
SELECT 
    u.[UserID],
    u.[Username],
    u.[EmployeeID],
    u.[Role],
    u.[Status],
    e.[EmployeeID],
    e.[FullName],
    e.[Branch]
FROM [SystemUser] u
LEFT JOIN [Employee] e ON u.[EmployeeID] = e.[EmployeeID]
WHERE u.[Status] = 'Active' AND (u.[Role] = 'Employee' OR u.[Role] = 'Staff' OR u.[Role] = 'Emp')
ORDER BY u.[Username];
