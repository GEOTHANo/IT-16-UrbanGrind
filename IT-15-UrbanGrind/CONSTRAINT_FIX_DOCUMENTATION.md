# CHECK Constraint Fix - UrbanGrind SystemUser Role Column

## Problem
The SystemUser Role column has a CHECK constraint that only allows these values:
- `'Staff'`
- `'Manager'`
- `'Admin'`
- `'SuperAdmin'`

The application was trying to insert invalid values like:
- `'Employee'` (UI displays this, should be stored as `'Staff'`)
- `'Super'` (old shortened format)
- `'Mgr'` (old shortened format)
- `'Emp'` (old shortened format)

This caused CHECK constraint violations when creating/updating users.

## Solution Implemented

### 1. Database Role Mapping (Controllers)
**File:** `HomeController.cs`

Added role mapping in both `CreateUser` and `UpdateUser` methods:
```csharp
var roleMapping = new Dictionary<string, string>
{
    { "SuperAdmin", "SuperAdmin" },   // Admin UI → Database
    { "Admin", "Admin" },
    { "Manager", "Manager" },
    { "Employee", "Staff" },          // UI "Employee" → DB "Staff"
    { "Staff", "Staff" },
    // Legacy support
    { "Super", "SuperAdmin" },
    { "Mgr", "Manager" },
    { "Emp", "Staff" }
};
```

### 2. Display Role Mapping (Views)
**File:** `UserManagement.cshtml`

Updated `GetDisplayRole` helper function:
```csharp
string GetDisplayRole(string dbRole) => dbRole switch
{
    "SuperAdmin" => "SuperAdmin",
    "Admin" => "Admin",
    "Manager" => "Manager",
    "Staff" => "Employee",        // DB "Staff" → Display "Employee"
    // Legacy support
    "Super" => "SuperAdmin",
    "Mgr" => "Manager",
    "Emp" => "Employee",
    _ => dbRole
};
```

### 3. UI Dropdowns
**File:** `UserManagement.cshtml`

Updated three role dropdown locations:
1. **Add User Modal** - Role selection for new users
2. **Edit User Modal** - Role selection when editing users
3. **Filter Dropdown** - Role filter in the user list

All dropdowns now display user-friendly labels:
```html
<option value="SuperAdmin">SuperAdmin</option>
<option value="Admin">Admin</option>
<option value="Manager">Manager</option>
<option value="Employee">Employee</option>   <!-- Displays as Employee -->
```

### 4. Statistics
**File:** `HomeController.cs`

Updated the employee count stats to use correct database value:
```csharp
ViewBag.EmployeeCount = allUsers.Count(u => u.Role == "Staff");
```

### 5. Data Migration
**File:** `FixRoleConstraint.sql`

SQL script to fix any existing invalid role values:
```sql
UPDATE [dbo].[SystemUser] SET Role = 'Staff' WHERE Role IN ('Emp', 'Employee');
UPDATE [dbo].[SystemUser] SET Role = 'Manager' WHERE Role IN ('Mgr');
UPDATE [dbo].[SystemUser] SET Role = 'SuperAdmin' WHERE Role IN ('Super');
```

## Role Mapping Summary

| User Sees | Database Stores | Purpose |
|-----------|-----------------|---------|
| SuperAdmin | SuperAdmin | System administrator |
| Admin | Admin | Administrative user |
| Manager | Manager | Manager role |
| Employee | Staff | Employee/Staff role |

## Testing Checklist

✅ Create a new user with role "Employee" → Should save as "Staff"
✅ Create a new user with role "Manager" → Should save as "Manager"
✅ Edit a user and change their role → Should update correctly
✅ Filter users by role "Employee" → Should filter by "Staff" in database
✅ View existing users → Should display "Staff" as "Employee"
✅ No CHECK constraint violations when saving
✅ Stats show correct counts for each role

## Before Running

1. **Backup your database** - Always backup before running SQL migrations
2. **Run the migration** - Execute `FixRoleConstraint.sql` in SQL Server Management Studio on your database to fix existing invalid role values
3. **Test thoroughly** - Test creating, updating, and filtering users with each role

## Files Modified

1. ✅ `IT-15-UrbanGrind\Controllers\HomeController.cs` - Role mapping logic
2. ✅ `IT-15-UrbanGrind\Views\Home\UserManagement.cshtml` - Display helpers and dropdowns
3. ✅ `IT-15-UrbanGrind\Migrations\FixRoleConstraint.sql` - Data migration script

## Notes

- The application now correctly maps between user-friendly names (UI) and constraint-compliant database values
- Legacy short role names (Super, Mgr, Emp) are still supported for backward compatibility
- All new users created will use the correct constraint-compliant values
- Existing data can be migrated using the provided SQL script
