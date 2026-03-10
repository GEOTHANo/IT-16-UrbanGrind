using System;
using System.Collections.Generic;
using IT_15_UrbanGrind.Models;

namespace IT_15_UrbanGrind.ViewModels
{
    public class PayrollManagementViewModel
    {
        public List<PayrollRowViewModel> Payrolls { get; set; } = new();
        public string SelectedStatus { get; set; }
        public string SelectedDateRange { get; set; }
        public string SearchQuery { get; set; }
        
        // Stats
        public decimal TotalPayable { get; set; }
        public int PaidCount { get; set; }
        public int PendingCount { get; set; }

        // For the generation form if still needed
        public List<Employee> Employees { get; set; } = new();
        public List<PayrollSchedule> Schedules { get; set; } = new();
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
        // NO Notes, PaymentDate, PaymentMethod, PaymentReference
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
        // NO PaymentMethod, PaymentReference, Notes
    }

    public class DeductionViewModel
    {
        public string TaxName { get; set; }
        public decimal Rate { get; set; }
        public decimal Amount { get; set; }
    }
}
