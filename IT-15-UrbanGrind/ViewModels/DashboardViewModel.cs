using System;
using System.Collections.Generic;

namespace IT_15_UrbanGrind.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalEmployees { get; set; }
        public int ActiveShifts { get; set; }
        public int PendingRequests { get; set; }
        public decimal MonthlySales { get; set; }
        public decimal SalesGrowth { get; set; } // Percentage
        public int LowStockCount { get; set; }
        public int TotalSuppliers { get; set; }
        
        // For the graph
        public List<BranchPerformance> BranchPerformances { get; set; } = new();
        
        // Notifications/Alerts
        public List<DashboardAlert> RecentAlerts { get; set; } = new();
    }

    public class BranchPerformance
    {
        public string BranchName { get; set; }
        public decimal SalesAmount { get; set; }
        public decimal PayrollAmount { get; set; }
        public int EmployeeCount { get; set; }
        public List<decimal> SalesTrend { get; set; } = new(); // Recent 7 days/months sales
    }

    public class DashboardAlert
    {
        public string Title { get; set; }
        public string Message { get; set; }
        public string TimeAgo { get; set; }
        public string Type { get; set; } // red, blue, yellow, green
        public string Icon { get; set; }
    }
}
