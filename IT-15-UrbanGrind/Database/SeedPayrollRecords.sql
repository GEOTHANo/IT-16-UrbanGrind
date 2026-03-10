-- Clear recent test history for Payroll
DELETE FROM Payroll WHERE CreatedAt >= DATEADD(DAY, -10, GETDATE());

DECLARE @StartDate DATETIME = DATEADD(DAY, -15, GETDATE());
DECLARE @EndDate DATETIME = GETDATE();

DECLARE @CurrentEmployeeID INT;
DECLARE @Counter INT = 1;

DECLARE EmployeeCursor CURSOR FOR 
SELECT EmployeeID FROM Employee WHERE Status = 'Active';

OPEN EmployeeCursor;
FETCH NEXT FROM EmployeeCursor INTO @CurrentEmployeeID;

WHILE @@FETCH_STATUS = 0
BEGIN
    -- Only Every 2nd employee get a payroll record for this period
    IF (@CurrentEmployeeID % 2 = 0)
    BEGIN
        -- Pick a ScheduleID (Assuming 1 or 2 exist)
        DECLARE @ScheduleID INT = (@CurrentEmployeeID % 2) + 1;
        
        -- Calculate some rough totals for testing
        DECLARE @BaseSalary DECIMAL(10,2) = 0;
        SELECT @BaseSalary = ISNULL(BaseSalary, 300) FROM Employee WHERE EmployeeID = @CurrentEmployeeID;
        
        DECLARE @TotalHours DECIMAL(5,2) = 80 + (ABS(CHECKSUM(NEWID())) % 15);
        DECLARE @GrossPay DECIMAL(10,2) = @TotalHours * @BaseSalary;

        DECLARE @Status VARCHAR(10) = CASE 
            WHEN @Counter % 4 = 1 THEN 'Paid'
            WHEN @Counter % 4 = 2 THEN 'Pending'
            WHEN @Counter % 4 = 3 THEN 'Processing'
            ELSE 'Draft'
        END;

        INSERT INTO Payroll (EmployeeID, PayrollScheduleID, PeriodStart, PeriodEnd, TotalHours, TotalPayment, PayStatus, CreatedAt, PaymentDate, PaymentMethod, PaymentReference)
        VALUES (
            @CurrentEmployeeID, 
            @ScheduleID, 
            @StartDate, 
            @EndDate, 
            @TotalHours, 
            @GrossPay, 
            @Status, 
            DATEADD(MINUTE, -ABS(CHECKSUM(NEWID())) % 1000, GETDATE()),
            CASE WHEN @Status = 'Paid' THEN GETDATE() ELSE NULL END,
            CASE WHEN @Status = 'Paid' THEN 'Bank Transfer' ELSE NULL END,
            CASE WHEN @Status = 'Paid' THEN 'REF-' + CAST(ABS(CHECKSUM(NEWID())) % 1000000 AS VARCHAR(10)) ELSE NULL END
        );

        SET @Counter = @Counter + 1;
    END

    FETCH NEXT FROM EmployeeCursor INTO @CurrentEmployeeID;
END

CLOSE EmployeeCursor;
DEALLOCATE EmployeeCursor;
