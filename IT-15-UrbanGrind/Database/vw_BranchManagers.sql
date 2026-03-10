CREATE VIEW vw_BranchManagers AS
SELECT 
    b.BranchID,
    b.BranchName,
    b.Address,
    b.Status AS BranchStatus,
    u.UserID AS SystemUserID,
    u.Username,
    e.EmployeeID,
    e.FirstName,
    e.LastName,
    e.FirstName + ' ' + e.LastName AS ManagerFullName,
    e.Email AS ManagerEmail
FROM Branch b
LEFT JOIN SystemUser u ON b.Manager = u.UserID
LEFT JOIN Employee e ON u.EmployeeID = e.EmployeeID;
GO
