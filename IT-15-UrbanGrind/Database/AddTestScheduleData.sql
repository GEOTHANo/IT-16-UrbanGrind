-- Script to Add Test Schedule Data
-- Run these queries one at a time to test the schedule feature

-- Step 1: Find your employee user ID
-- Run this first and note the UserID
SELECT 
    UserID,
    Username,
    EmployeeID,
    Role,
    Status
FROM SystemUser 
WHERE Role IN ('Employee', 'Staff', 'Emp')
AND Status = 'Active'
ORDER BY Username;

-- Step 2: Get the current week's date range
DECLARE @Today DATE = CAST(GETDATE() AS DATE);
DECLARE @MondayOfWeek DATE = @Today - ((DATEPART(dw, @Today) - 2 + 7) % 7);
DECLARE @SundayOfWeek DATE = @MondayOfWeek + 6;

SELECT 
    @MondayOfWeek as 'Week Start (Monday)',
    @SundayOfWeek as 'Week End (Sunday)',
    DATENAME(dw, @MondayOfWeek) + ' - ' + DATENAME(dw, @SundayOfWeek) as 'Week';

-- Step 3: Add test schedules for this week
-- IMPORTANT: Replace @UserID with the UserID from Step 1
DECLARE @UserID INT = 1;  -- CHANGE THIS TO YOUR USER ID FROM STEP 1
DECLARE @Today DATE = CAST(GETDATE() AS DATE);
DECLARE @MondayOfWeek DATE = @Today - ((DATEPART(dw, @Today) - 2 + 7) % 7);

-- Add schedule for Monday
INSERT INTO Schedule (UserID_FK, ScheduleDate, TimeStart, TimeOut, Status, CreatedAt, UpdatedAt)
VALUES (@UserID, @MondayOfWeek, CAST('06:00:00' AS TIME), CAST('14:00:00' AS TIME), 'Active', GETDATE(), GETDATE());

-- Add schedule for Wednesday
INSERT INTO Schedule (UserID_FK, ScheduleDate, TimeStart, TimeOut, Status, CreatedAt, UpdatedAt)
VALUES (@UserID, @MondayOfWeek + 2, CAST('08:00:00' AS TIME), CAST('16:00:00' AS TIME), 'Active', GETDATE(), GETDATE());

-- Add schedule for Friday
INSERT INTO Schedule (UserID_FK, ScheduleDate, TimeStart, TimeOut, Status, CreatedAt, UpdatedAt)
VALUES (@UserID, @MondayOfWeek + 4, CAST('07:00:00' AS TIME), CAST('15:00:00' AS TIME), 'Active', GETDATE(), GETDATE());

-- Step 4: Verify schedules were added
DECLARE @UserID_Check INT = 1;  -- CHANGE THIS TO YOUR USER ID
SELECT 
    ScheduleID_PK,
    UserID_FK,
    ScheduleDate,
    TimeStart,
    TimeOut,
    Status,
    CreatedAt
FROM Schedule
WHERE UserID_FK = @UserID_Check
ORDER BY ScheduleDate;

-- Step 5: Check full details with employee info
DECLARE @UserID_Check2 INT = 1;  -- CHANGE THIS TO YOUR USER ID
SELECT 
    s.ScheduleID_PK,
    s.UserID_FK,
    u.Username,
    e.FullName,
    s.ScheduleDate,
    s.TimeStart,
    s.TimeOut,
    s.Status,
    b.BranchName
FROM Schedule s
JOIN SystemUser u ON s.UserID_FK = u.UserID
JOIN Employee e ON u.EmployeeID = e.EmployeeID
LEFT JOIN Branch b ON e.Branch = b.BranchID
WHERE s.UserID_FK = @UserID_Check2
ORDER BY s.ScheduleDate;

-- If something goes wrong, you can delete test data with:
-- DELETE FROM Schedule WHERE UserID_FK = @UserID AND Status = 'Active';
