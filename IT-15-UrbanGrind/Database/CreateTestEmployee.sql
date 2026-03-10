-- Quick Setup: Create Test Employee Account with Schedule

-- ============================================
-- STEP 1: Create an Employee Record
-- ============================================
INSERT INTO Employee (FirstName, LastName, Email, Position, Status, HireDate, ContactNumber)
VALUES ('John', 'Barista', 'john.barista@urbangrin.com', 'Barista', 'Active', GETDATE(), '555-0100');

-- Store the EmployeeID (it's auto-generated)
-- You'll see it in the results - note it down!
-- SELECT SCOPE_IDENTITY() as NewEmployeeID;

-- ============================================
-- STEP 2: Create SystemUser Account
-- ============================================
-- IMPORTANT: Replace the EmployeeID with the one from Step 1
DECLARE @EmployeeID INT = 1;  -- CHANGE THIS if needed

INSERT INTO SystemUser (Username, Password, Role, EmployeeID, Status, CreatedAt, UpdatedAt)
VALUES ('john', '12345678', 'Employee', @EmployeeID, 'Active', GETDATE(), GETDATE());

-- ============================================
-- STEP 3: Add Test Schedules for This Week
-- ============================================
DECLARE @UserID INT;
DECLARE @EmployeeID2 INT = 1;  -- CHANGE THIS to match the EmployeeID from Step 1

-- Get the UserID we just created
SELECT @UserID = UserID 
FROM SystemUser 
WHERE EmployeeID = @EmployeeID2 
ORDER BY UserID DESC 
LIMIT 1;

-- Get this week's dates
DECLARE @Today DATE = CAST(GETDATE() AS DATE);
DECLARE @MondayOfWeek DATE = @Today - ((DATEPART(dw, @Today) - 2 + 7) % 7);

-- Add schedules
IF @UserID > 0
BEGIN
    INSERT INTO Schedule (UserID_FK, ScheduleDate, TimeStart, TimeOut, Status, CreatedAt, UpdatedAt, Notes)
    VALUES 
        (@UserID, @MondayOfWeek, '06:00:00', '14:00:00', 'Active', GETDATE(), GETDATE(), 'Morning shift'),
        (@UserID, @MondayOfWeek + 2, '08:00:00', '16:00:00', 'Active', GETDATE(), GETDATE(), 'Afternoon shift'),
        (@UserID, @MondayOfWeek + 4, '10:00:00', '18:00:00', 'Active', GETDATE(), GETDATE(), 'Evening shift');
    
    PRINT 'Schedules created successfully!';
END
ELSE
BEGIN
    PRINT 'ERROR: Could not find UserID. Check if Employee was created correctly.';
END

-- ============================================
-- STEP 4: Verify Everything Was Created
-- ============================================
PRINT '';
PRINT '=== VERIFICATION ===';
PRINT '';

-- Check Employee
SELECT 'EMPLOYEE' as Item, COUNT(*) as Count FROM Employee WHERE FirstName = 'John';

-- Check SystemUser
SELECT 'SYSTEMUSER' as Item, COUNT(*) as Count FROM SystemUser WHERE Username = 'john';

-- Check Schedules
SELECT 'SCHEDULES' as Item, COUNT(*) as Count FROM Schedule WHERE UserID_FK = (SELECT UserID FROM SystemUser WHERE Username = 'john');

PRINT '';
PRINT '=== LOGIN CREDENTIALS ===';
PRINT '';
PRINT 'Username: john';
PRINT 'Password: 12345678';
PRINT 'Role: Employee';

PRINT '';
PRINT '=== NEXT STEPS ===';
PRINT '';
PRINT '1. Go to login page';
PRINT '2. Enter username: john';
PRINT '3. Enter password: 12345678';
PRINT '4. Click Login';
PRINT '5. Should see Employee Dashboard with 3 schedules';
PRINT '6. Check the blue debug box - should show UserID and schedule counts';
