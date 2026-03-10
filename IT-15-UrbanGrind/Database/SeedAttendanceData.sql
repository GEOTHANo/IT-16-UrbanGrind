DECLARE @StartDate DATETIME = DATEADD(DAY, -30, GETDATE());
DECLARE @Now DATETIME = GETDATE();

-- Clear recent test history
DELETE FROM Attendance WHERE AttendanceDate >= @StartDate;
DELETE FROM Payroll WHERE PeriodStart >= @StartDate;

DECLARE @CurrentEmployeeID INT;
DECLARE @Counter INT = 0;

DECLARE EmployeeCursor CURSOR FOR 
SELECT EmployeeID FROM Employee WHERE Status = 'Active';

OPEN EmployeeCursor;
FETCH NEXT FROM EmployeeCursor INTO @CurrentEmployeeID;

WHILE @@FETCH_STATUS = 0
BEGIN
    DECLARE @DayCounter INT = 0;
    WHILE @DayCounter < 30
    BEGIN
        DECLARE @AttDate DATE = DATEADD(DAY, @DayCounter, @StartDate);
        
        -- Skips weekends for some, adds for others
        IF (DATEPART(WEEKDAY, @AttDate) != 1 OR @CurrentEmployeeID % 3 = 0)
        BEGIN
            -- Randomized Time In (around 8-9 AM)
            DECLARE @InTime TIME = CAST(DATEADD(MINUTE, ABS(CHECKSUM(NEWID())) % 120, '08:00:00') AS TIME);
            
            -- Randomized Time Out (around 5-7 PM)
            -- Every 15th record will have NULL TimeOut (Simulate current shift or error)
            DECLARE @OutTime TIME = NULL;
            IF (@DayCounter % 15 != 0)
            BEGIN
                SET @OutTime = CAST(DATEADD(MINUTE, 540 + (ABS(CHECKSUM(NEWID())) % 180), CAST(@InTime AS DATETIME)) AS TIME);
            END

            DECLARE @StatusStart VARCHAR(10) = CASE WHEN @InTime > '09:05:00' THEN 'Late' ELSE 'On Time' END;
            
            -- Pick a ScheduleID (Assuming 1 or 2 exist)
            DECLARE @ScheduleID INT = (@CurrentEmployeeID % 2) + 1;

            INSERT INTO Attendance (EmployeeID_FK, ScheduleID_FK, AttendanceDate, TimeStart, TimeOut, StatusStart)
            VALUES (@CurrentEmployeeID, @ScheduleID, @AttDate, @InTime, @OutTime, @StatusStart);
        END

        SET @DayCounter = @DayCounter + 1;
    END

    FETCH NEXT FROM EmployeeCursor INTO @CurrentEmployeeID;
END

CLOSE EmployeeCursor;
DEALLOCATE EmployeeCursor;
