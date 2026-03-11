using System;
using System.Collections.Generic;
using IT_15_UrbanGrind.Models;

namespace IT_15_UrbanGrind.ViewModels
{
    public class PayrollManagementViewModel
    {
        public List<PayrollRowViewModel> Payrolls { get; set; } = new();
        public List<PendingPayrollRowViewModel> PendingCalculations { get; set; } = new();
        public string SelectedStatus { get; set; }
        public string SelectedDateRange { get; set; }
        public string SearchQuery { get; set; }

        // Stats
        public decimal TotalPayable { get; set; }
        public int PaidCount { get; set; }
        public int PendingCount { get; set; }
        public decimal TotalGrossPayPending { get; set; }
        public decimal TotalHoursPending { get; set; }

        // For dropdowns
        public List<Employee> Employees { get; set; } = new();
        public List<PayrollSchedule> Schedules { get; set; } = new();
        public List<PayrollSchedule> AllSchedules { get; set; } = new();
        public List<Tax> ActiveTaxes { get; set; } = new();
        public List<Sales> AvailableSales { get; set; } = new();

        // Period for pending calculations
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
    }

    public class PendingPayrollRowViewModel
    {
        public int EmployeeID { get; set; }
        public string EmployeeName { get; set; }
        public string Position { get; set; }
        public string Branch { get; set; }
        public decimal BaseSalary { get; set; }
        
        public int AttendanceDays { get; set; }
        public decimal BasePay { get; set; }
        
        public int OvertimeCount { get; set; }
        public decimal OvertimePay { get; set; }
        
        public decimal Subtotal { get; set; }
        
        public decimal TotalTaxPercentage { get; set; }
        public decimal TaxAmount { get; set; }
        
        public decimal FinalPay { get; set; }
        public int? FirstAttendanceID { get; set; }
    }

    public class PayrollRowViewModel
    {
        public int PayrollId { get; set; }
        public string EmployeeName { get; set; }
        public string Position { get; set; }
        public string Branch { get; set; }
        public string Period { get; set; }
        public decimal TotalHours { get; set; }
        public decimal GrossPay { get; set; }
        public string PayStatus { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class PaymentConfirmationViewModel
    {
        public int PayrollId { get; set; }
        public string EmployeeName { get; set; }
        public string Position { get; set; }
        public string Branch { get; set; }
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        public decimal TotalHours { get; set; }
        public decimal GrossPay { get; set; }
        public string CurrentStatus { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<DeductionViewModel> Deductions { get; set; } = new();
    }

    public class DeductionViewModel
    {
        public string TaxName { get; set; }
        public decimal Rate { get; set; }
        public decimal Amount { get; set; }
    }
}
