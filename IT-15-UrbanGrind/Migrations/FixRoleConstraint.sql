-- Fix existing role values to match CHECK constraint
-- Constraint allows: 'Staff', 'Manager', 'Admin', 'SuperAdmin'

BEGIN TRANSACTION;

-- Update old role names to constraint-compliant values
UPDATE [dbo].[SystemUser] SET Role = 'Staff' WHERE Role IN ('Emp', 'Employee');
UPDATE [dbo].[SystemUser] SET Role = 'Manager' WHERE Role IN ('Mgr');
UPDATE [dbo].[SystemUser] SET Role = 'SuperAdmin' WHERE Role IN ('Super');

-- Verify the changes
SELECT DISTINCT Role FROM [dbo].[SystemUser];

-- Check for any invalid values
SELECT UserID, Username, Role FROM [dbo].[SystemUser] 
WHERE Role NOT IN ('Staff', 'Manager', 'Admin', 'SuperAdmin');

COMMIT TRANSACTION;
