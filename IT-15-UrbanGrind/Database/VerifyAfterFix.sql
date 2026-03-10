-- Verification Queries After Fix
-- Run these to confirm everything is working

-- 1. Check the schedule data
SELECT 
    ScheduleID_PK,
    UserID_FK,
    ScheduleDate,
    TimeStart,
    TimeOut,
    Status
FROM Schedule
WHERE UserID_FK = 2
ORDER BY ScheduleDate;

-- Expected result:
-- ScheduleID_PK | UserID_FK | ScheduleDate | TimeStart | TimeOut | Status
-- 1             | 2         | 2026-02-25   | 05:30     | 12:00   | Active
-- 2             | 2         | 2026-02-26   | 05:29     | 12:00   | Active

-- 2. Check if user with ID 2 exists
SELECT 
    UserID,
    Username,
    EmployeeID,
    Role,
    Status
FROM SystemUser
WHERE UserID = 2;

-- Expected result:
-- UserID | Username | EmployeeID | Role | Status
-- 2      | john     | 1          | Emp  | Active
-- (or similar - depends on your data)

-- 3. Check if employee is linked properly
SELECT 
    u.UserID,
    u.Username,
    e.EmployeeID,
    e.FirstName,
    e.LastName,
    e.FullName,
    b.BranchName
FROM SystemUser u
JOIN Employee e ON u.EmployeeID = e.EmployeeID
LEFT JOIN Branch b ON e.Branch = b.BranchID
WHERE u.UserID = 2;

-- Expected result:
-- UserID | Username | EmployeeID | FirstName | LastName | FullName | BranchName
-- 2      | john     | 1          | John      | Doe      | Doe, John | Matina
-- (or similar - just verify employee data shows)

-- 4. Check this week's schedule count
DECLARE @Today DATE = CAST(GETDATE() AS DATE);
DECLARE @MonStart DATE = @Today - ((DATEPART(dw, @Today) - 2 + 7) % 7);
DECLARE @SunEnd DATE = @MonStart + 6;

SELECT 
    COUNT(*) as ScheduleCount,
    MIN(s.ScheduleDate) as FirstScheduleDate,
    MAX(s.ScheduleDate) as LastScheduleDate
FROM Schedule s
WHERE s.UserID_FK = 2
AND s.ScheduleDate >= @MonStart
AND s.ScheduleDate <= @SunEnd
AND s.Status = 'Active';

-- Expected result:
-- ScheduleCount | FirstScheduleDate | LastScheduleDate
-- 2             | 2026-02-25        | 2026-02-26

-- 5. Full query with all details (like the code does)
DECLARE @Today DATE = CAST(GETDATE() AS DATE);
DECLARE @MonStart DATE = @Today - ((DATEPART(dw, @Today) - 2 + 7) % 7);
DECLARE @SunEnd DATE = @MonStart + 6;

SELECT 
    s.ScheduleID_PK,
    s.UserID_FK,
    u.Username,
    e.FullName,
    s.ScheduleDate,
    s.TimeStart,
    s.TimeOut,
    s.Notes,
    s.Status,
    b.BranchName,
    @MonStart as WeekStart,
    @SunEnd as WeekEnd
FROM Schedule s
JOIN SystemUser u ON s.UserID_FK = u.UserID
JOIN Employee e ON u.EmployeeID = e.EmployeeID
LEFT JOIN Branch b ON e.Branch = b.BranchID
WHERE s.UserID_FK = 2
AND s.ScheduleDate >= @MonStart
AND s.ScheduleDate <= @SunEnd
AND s.Status = 'Active'
ORDER BY s.ScheduleDate;

-- Expected result:
-- ScheduleID_PK | UserID_FK | Username | FullName  | ScheduleDate | TimeStart | TimeOut | Notes    | Status | BranchName | WeekStart  | WeekEnd
-- 1             | 2         | john     | Doe, John | 2026-02-25   | 05:30     | 12:00   | day shift| Active | Matina     | 2026-02-23 | 2026-03-01
-- 2             | 2         | john     | Doe, John | 2026-02-26   | 05:29     | 12:00   | NULL     | Active | Matina     | 2026-02-23 | 2026-03-01

-- If you get 0 rows from the last query, run this to debug:
DECLARE @Today DATE = CAST(GETDATE() AS DATE);
DECLARE @MonStart DATE = @Today - ((DATEPART(dw, @Today) - 2 + 7) % 7);
DECLARE @SunEnd DATE = @MonStart + 6;

SELECT 
    'Total Schedules' as CheckPoint,
    COUNT(*) as Count
FROM Schedule

UNION ALL

SELECT 
    'Active Schedules',
    COUNT(*)
FROM Schedule
WHERE Status = 'Active'

UNION ALL

SELECT 
    'Schedules for UserID 2',
    COUNT(*)
FROM Schedule
WHERE UserID_FK = 2

UNION ALL

SELECT 
    'Active for UserID 2',
    COUNT(*)
FROM Schedule
WHERE UserID_FK = 2 AND Status = 'Active'

UNION ALL

SELECT 
    'This Week for UserID 2',
    COUNT(*)
FROM Schedule
WHERE UserID_FK = 2 
AND Status = 'Active'
AND ScheduleDate >= @MonStart 
AND ScheduleDate <= @SunEnd;

-- This shows you the filtering at each step
