-- Diagnostic: Check Employee Accounts and Login Issues

-- 1. Check all employees in the system
SELECT 
    e.EmployeeID,
    e.FirstName,
    e.LastName,
    e.FullName,
    e.Position,
    e.Status as EmployeeStatus
FROM Employee e
ORDER BY e.EmployeeID;

-- 2. Check all SystemUsers and their roles
SELECT 
    u.UserID,
    u.Username,
    u.EmployeeID,
    u.Role,
    u.Status as UserStatus,
    CASE WHEN e.EmployeeID IS NULL THEN 'NO LINK' ELSE 'LINKED' END as EmployeeLink,
    e.FullName
FROM SystemUser u
LEFT JOIN Employee e ON u.EmployeeID = e.EmployeeID
ORDER BY u.UserID;

-- 3. Check specifically for Employee/Staff/Emp roles
SELECT 
    u.UserID,
    u.Username,
    u.EmployeeID,
    u.Role,
    u.Status,
    e.FullName,
    e.Position
FROM SystemUser u
LEFT JOIN Employee e ON u.EmployeeID = e.EmployeeID
WHERE u.Role IN ('Employee', 'Staff', 'Emp')
ORDER BY u.Username;

-- 4. Count by role
SELECT 
    Role,
    COUNT(*) as Count,
    SUM(CASE WHEN Status = 'Active' THEN 1 ELSE 0 END) as ActiveCount
FROM SystemUser
GROUP BY Role
ORDER BY Count DESC;

-- 5. Check for any users without employee links
SELECT 
    u.UserID,
    u.Username,
    u.Role,
    u.EmployeeID,
    u.Status
FROM SystemUser u
WHERE u.EmployeeID IS NULL OR u.EmployeeID = 0
ORDER BY u.UserID;

-- 6. Get credentials for testing (if available)
-- NOTE: Password is hashed, so you won't see it
-- But you can see username and role
SELECT 
    u.UserID,
    u.Username,
    u.Role,
    u.Status,
    CASE 
        WHEN u.Status = 'Active' THEN 'CAN LOGIN'
        ELSE 'CANNOT LOGIN - ' + u.Status
    END as CanLogin
FROM SystemUser u
WHERE u.Role IN ('Employee', 'Staff', 'Emp')
AND u.Status = 'Active';
