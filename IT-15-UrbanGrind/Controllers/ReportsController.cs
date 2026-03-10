using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;

namespace IT_15_UrbanGrind.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;

        public ReportsController(ApplicationDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        private string? GetUserRole() => HttpContext.Session.GetString("Role");
        private int? GetUserBranchId() => HttpContext.Session.GetInt32("BranchID");
        private int? GetUserId() => HttpContext.Session.GetInt32("UserID");

        private bool IsAuthorized(params string[] allowedRoles)
        {
            var role = GetUserRole();
            if (string.IsNullOrEmpty(role)) return false;
            if (role == "SuperAdmin") return true;
            return allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase));
        }

        [HttpGet]
        public async Task<IActionResult> GenerateReport(string type, DateTime? startDate, DateTime? endDate)
        {
            try
            {
                var start = startDate ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                var end = endDate ?? DateTime.Now;
                
                var payload = await GetReportPayload(type, start, end);
                if (payload == null) return NotFound("Report type not supported or data error.");

                // Instead of PDFMonkey, we provide a printable URL
                return Json(new { 
                    print_url = Url.Action("PrintReport", new { type, startDate = start.ToString("yyyy-MM-dd"), endDate = end.ToString("yyyy-MM-dd") }) 
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal Error: {ex.Message}");
            }
        }

        [HttpGet]
        public async Task<IActionResult> PrintReport(string type, DateTime? startDate, DateTime? endDate)
        {
            var start = startDate ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var end = endDate ?? DateTime.Now;
            var payload = await GetReportPayload(type, start, end);
            
            if (payload == null) return Content("Report not found");

            ViewBag.ReportType = type;
            ViewBag.StartDate = start;
            ViewBag.EndDate = end;

            return View(payload);
        }

        private async Task<object?> GetReportPayload(string type, DateTime start, DateTime end)
        {
            var branchId = GetUserBranchId();
            var role = GetUserRole();
            bool isManager = role == "Manager";

            switch (type.ToLower())
            {
                case "dashboard":
                    if (!IsAuthorized("Admin", "Manager")) return null;
                    var activeEmployees = await _context.Employees.Where(e => e.Status == "Active").ToListAsync();
                    var branches = await _context.Branches.Where(b => b.Status == "Active").ToListAsync();
                    if (isManager && branchId.HasValue) branches = branches.Where(b => b.BranchID == branchId.Value).ToList();
                    var empStats = branches.Select(b => new DashboardEmpStat {
                        branch = b.BranchName,
                        location = b.Address ?? "N/A",
                        count = activeEmployees.Count(e => e.Branch == b.BranchID),
                        percentage = ""
                    }).ToList();
                    int totalEmpGlobal = empStats.Sum(s => s.count);
                    foreach(var s in empStats) {
                        s.percentage = totalEmpGlobal == 0 ? "0%" : $"{(double)s.count / totalEmpGlobal * 100:N1}%";
                    }
                    var branchSales = await _context.Sales.Where(s => s.IsActive == true && s.IncomeStart >= start && s.IncomeEnd <= end)
                        .Include(s => s.Branch).GroupBy(s => s.Branch.BranchName)
                        .Select(g => new DashboardSalesStat { name = g.Key, total = g.Sum(s => s.IncomeAmount) }).ToListAsync();
                    return new PayloadRecord {
                        report_title = "Dashboard Summary Report",
                        period = $"{start:MMM dd, yyyy} - {end:MMM dd, yyyy}",
                        generated_at = DateTime.Now.ToString("F"),
                        employee_stats = empStats,
                        sales_stats = branchSales,
                        suppliers = await _context.Suppliers.Select(s => new PrintSupplierStat { name = s.FirstName + " " + s.LastName }).ToListAsync()
                    };

                case "employees":
                    if (!IsAuthorized("Admin")) return null;
                    var emps = await _context.Employees.Include(e => e.BranchNavigation).OrderBy(e => e.LastName).ToListAsync();
                    return new PayloadRecord {
                        report_title = "Complete Employee List",
                        period = "All Active Personnel",
                        generated_at = DateTime.Now.ToString("F"),
                        employees = emps.Select(e => new PrintEmpStat {
                            name = $"{e.FirstName} {e.LastName}", email = e.Email, position = e.Position ?? "Staff",
                            branch = e.BranchNavigation?.BranchName ?? "Unassigned", status = e.Status
                        }).ToList()
                    };

                case "attendance":
                    if (!IsAuthorized("Admin", "Manager")) return null;
                    var attQuery = _context.Attendances.Include(a => a.Employee).Where(a => a.AttendanceDate >= start && a.AttendanceDate <= end);
                    if (isManager && branchId.HasValue) attQuery = attQuery.Where(a => a.Employee.Branch == branchId.Value);
                    var attResults = await attQuery.ToListAsync();
                    int present = attResults.Count(a => a.TimeStart != null);
                    return new PayloadRecord {
                        report_title = "Attendance Summary Report",
                        period = $"{start:MMM dd} - {end:MMM dd}",
                        generated_at = DateTime.Now.ToString("F"),
                        present = present, absent = attResults.Count - present,
                        stats = new { late = attResults.Count(a => a.StatusStart == "Late"), overtime = attResults.Count(a => a.StatusEnd == "Overtime") }
                    };

                case "payroll":
                    if (!IsAuthorized("Admin", "Manager")) return null;
                    var prQuery = _context.Payrolls.Include(p => p.Employee).Where(p => p.PeriodStart >= start && p.PeriodEnd <= end);
                    if (isManager && branchId.HasValue) prQuery = prQuery.Where(p => p.Employee.Branch == branchId.Value);
                    var payrolls = await prQuery.ToListAsync();
                    return new PayloadRecord {
                        report_title = "Payroll Summary Report",
                        period = $"{start:MMM dd} - {end:MMM dd}",
                        generated_at = DateTime.Now.ToString("F"),
                        total_amount = payrolls.Sum(p => p.TotalPayment ?? 0),
                        payrolls = payrolls.Select(p => new { employee = p.Employee?.FullName, status = p.PayStatus, amount = p.TotalPayment }).ToList()
                    };

                case "suppliers":
                    if (!IsAuthorized("Admin", "Manager")) return null;
                    var suppliers = await _context.Suppliers.Select(s => new { name = s.FirstName + " " + s.LastName, id = s.SupplierID, email = s.Email }).ToListAsync();
                    var items = await _context.Items.ToListAsync();
                    return new PayloadRecord {
                        report_title = "Supplier & Stock Report",
                        period = "Full Inventory Audit",
                        generated_at = DateTime.Now.ToString("F"),
                        suppliers = suppliers.Select(s => new PrintSupplierStat {
                            name = s.name, email = s.email,
                            items = items.Where(i => i.SupplierID == s.id).Select(i => new PrintSupplierItemStat { name = i.ItemName, stock = i.ItemAmount }).ToList()
                        }).ToList()
                    };

                case "requests":
                    if (!IsAuthorized("Admin")) return null;
                    var reqs = await _context.Requests.Include(r => r.User.Employee)
                        .Where(r => r.CreatedAt >= start && r.CreatedAt <= end).ToListAsync();
                    return new PayloadRecord {
                        report_title = "System Requests Report", 
                        period = $"{start:MMM dd} - {end:MMM dd}",
                        generated_at = DateTime.Now.ToString("F"),
                        requests = reqs.Select(r => new { user = r.User?.Employee?.FullName, type = r.RequestType, status = r.Status }).ToList()
                    };

                case "users":
                    if (!IsAuthorized("Admin")) return null;
                    var systemUsers = await _context.SystemUsers.Include(u => u.Employee).ToListAsync();
                    return new PayloadRecord {
                        report_title = "User Account Inventory", 
                        period = "Active Accounts",
                        generated_at = DateTime.Now.ToString("F"),
                        users = systemUsers.Select(u => new PrintUserStat { name = u.Employee?.FullName, role = u.Role, status = u.Status }).ToList()
                    };

                case "stores":
                    if (!IsAuthorized("Admin")) return null;
                    var branchList = await _context.Branches.Include(b => b.ManagerNavigation.Employee).ToListAsync();
                    return new PayloadRecord {
                        report_title = "Branch Network Report",
                        period = "Full Network Distribution",
                        generated_at = DateTime.Now.ToString("F"),
                        branches = branchList.Select(b => new { name = b.BranchName, manager = b.ManagerNavigation?.Employee?.FullName, status = b.Status }).ToList()
                    };

                case "sales":
                    if (!IsAuthorized("Admin")) return null;
                    var salesData = await _context.Sales.Include(s => s.Branch)
                        .Where(s => s.IsActive == true && s.IncomeStart >= start && s.IncomeEnd <= end).ToListAsync();
                    return new PayloadRecord {
                        report_title = "Consolidated Sales Report", 
                        period = $"{start:MMM dd} - {end:MMM dd}",
                        generated_at = DateTime.Now.ToString("F"),
                        sales = salesData.Select(s => new PrintSalesStat { branch = s.Branch?.BranchName, amount = s.IncomeAmount }).ToList()
                    };

                default:
                    return null;
            }
        }
    }

    public class PayloadRecord
    {
        public string report_title { get; set; }
        public string period { get; set; }
        public string generated_at { get; set; }
        public object employee_stats { get; set; }
        public object sales_stats { get; set; }
        public object employees { get; set; }
        public int present { get; set; }
        public int absent { get; set; }
        public object stats { get; set; }
        public decimal total_amount { get; set; }
        public object payrolls { get; set; }
        public object suppliers { get; set; }
        public object requests { get; set; }
        public object users { get; set; }
        public object branches { get; set; }
        public object sales { get; set; }
    }

    public class DashboardEmpStat { public string branch { get; set; } public string location { get; set; } public int count { get; set; } public string percentage { get; set; } }
    public class DashboardSalesStat { public string name { get; set; } public decimal total { get; set; } }
    public class PrintEmpStat { public string name { get; set; } public string email { get; set; } public string position { get; set; } public string branch { get; set; } public string status { get; set; } }
    public class PrintUserStat { public string name { get; set; } public string role { get; set; } public string status { get; set; } }
    public class PrintSalesStat { public string branch { get; set; } public decimal amount { get; set; } }
    public class PrintSupplierStat { public string name { get; set; } public string email { get; set; } public object items { get; set; } }
    public class PrintSupplierItemStat { public string name { get; set; } public decimal stock { get; set; } }
}
