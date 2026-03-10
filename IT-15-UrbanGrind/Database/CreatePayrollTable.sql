-- Create Payroll Table
CREATE TABLE Payroll (
    PayrollID INT IDENTITY(1,1) PRIMARY KEY,
    EmployeeID INT NOT NULL,
    SalesID INT NULL,
    TaxID INT NULL,
    AttendanceID INT NULL,
    PayrollScheduleID INT NOT NULL,
    TotalHours DECIMAL(5, 2) NOT NULL,
    TotalPayment DECIMAL(10, 2) NOT NULL,
    PeriodStart DATE NOT NULL,
    PeriodEnd DATE NOT NULL,
    PayStatus VARCHAR(10) DEFAULT 'Unpaid',
    CreatedAt DATETIME DEFAULT GETDATE(),
    
    FOREIGN KEY (EmployeeID) REFERENCES Employee(EmployeeID),
    FOREIGN KEY (SalesID) REFERENCES Sales(SalesID),
    FOREIGN KEY (TaxID) REFERENCES Taxes(TaxID),
    FOREIGN KEY (AttendanceID) REFERENCES Attendance(AttendanceID_PK),
    FOREIGN KEY (PayrollScheduleID) REFERENCES PayrollSchedule(PayrollScheduleID_PK)
);

-- Example Insert for Manual Data Addition
-- INSERT INTO Payroll (EmployeeID, SalesID, TaxID, AttendanceID, PayrollScheduleID, TotalHours, TotalPayment, PeriodStart, PeriodEnd, PayStatus)
-- VALUES (1, NULL, 1, NULL, 1, 160.00, 15000.00, '2026-02-01', '2026-02-15', 'Unpaid');
