-- 1. Create vw_EmployeePayrollInfo
IF OBJECT_ID('vw_EmployeePayrollInfo', 'V') IS NOT NULL DROP VIEW vw_EmployeePayrollInfo;
GO
CREATE VIEW vw_EmployeePayrollInfo AS
SELECT 
    e.*,
    CONCAT(e.LastName, ', ', e.FirstName) AS Name,
    u.Role,
    u.Status AS UserStatus
FROM Employee e
JOIN SystemUser u ON e.EmployeeID = u.EmployeeID
WHERE e.Status = 'Active';
GO

-- 2. Create vw_EmployeeAttendanceSummary
IF OBJECT_ID('vw_EmployeeAttendanceSummary', 'V') IS NOT NULL DROP VIEW vw_EmployeeAttendanceSummary;
GO
CREATE VIEW vw_EmployeeAttendanceSummary AS
SELECT 
    AttendanceID_PK AS AttendanceID,
    EmployeeID_FK AS EmployeeID,
    AttendanceDate,
    TimeStart,
    TimeOut,
    CASE 
        WHEN TimeStart IS NOT NULL AND TimeOut IS NOT NULL AND TimeOut > TimeStart 
        THEN DATEDIFF(SECOND, CAST(TimeStart AS DATETIME), CAST(TimeOut AS DATETIME)) / 3600.0 
        ELSE 0 
    END AS TotalHours
FROM Attendance;
GO

-- 3. Create vw_ActiveMonthlySales
IF OBJECT_ID('vw_ActiveMonthlySales', 'V') IS NOT NULL DROP VIEW vw_ActiveMonthlySales;
GO
CREATE VIEW vw_ActiveMonthlySales AS
SELECT 
    SalesID, 
    IncomeAmount, 
    IncomeDetails,
    IncomeStart, 
    IncomeEnd, 
    BranchID,
    IsActive
FROM Sales
WHERE IsActive = 1;
GO

-- 4. Create vw_ActiveTaxes
IF OBJECT_ID('vw_ActiveTaxes', 'V') IS NOT NULL DROP VIEW vw_ActiveTaxes;
GO
CREATE VIEW vw_ActiveTaxes AS
SELECT 
    TaxID, 
    TaxName, 
    TaxPercentage
FROM Taxes
WHERE IsActive = 1;
GO

-- 5. Create vw_PayrollDetails
IF OBJECT_ID('vw_PayrollDetails', 'V') IS NOT NULL DROP VIEW vw_PayrollDetails;
GO
CREATE VIEW vw_PayrollDetails AS
SELECT 
    p.PayrollID,
    p.EmployeeID,
    v.Name AS EmployeeName,
    p.TotalHours,
    p.TotalPayment AS GrossPayment,
    p.PeriodStart,
    p.PeriodEnd,
    p.PayStatus,
    p.CreatedAt,
    v.Branch,
    v.Role AS EmployeeRole
FROM Payroll p
JOIN vw_EmployeePayrollInfo v ON p.EmployeeID = v.EmployeeID;
GO
