using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using IT_15_UrbanGrind.ViewModels;

namespace IT_15_UrbanGrind.Controllers
{
    [Authorize]
    public class PayrollController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PayrollController(ApplicationDbContext context)
        {
            _context = context;
        }

        private IActionResult? CheckAccess(params string[] allowedRoles)
        {
            var role = HttpContext.Session.GetString("Role");
            if (string.IsNullOrEmpty(role)) return RedirectToAction("Login", "Account");
            if (allowedRoles.Length == 0) return null;
            if (role.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)) return null;
            if (allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase))) return null;
            if (role.Equals("Employee", StringComparison.OrdinalIgnoreCase)) return RedirectToAction("EmployeeDashboard", "Dashboard");
            return RedirectToAction("Dashboard", "Dashboard");
        }

        public async Task<IActionResult> Index(string status, string dateRange = "All", string search = null)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var role = HttpContext.Session.GetString("Role");
            var branchId = HttpContext.Session.GetInt32("BranchID");

            (DateTime start, DateTime end) = GetDateRange(dateRange);

            var query = _context.Payrolls
                .Include(p => p.Employee)
                .ThenInclude(e => e.BranchNavigation)
                .Where(p => p.PeriodStart >= start && p.PeriodEnd <= end)
                .AsQueryable();

            // Role-based visibility filtering
            if (role != null && role.Equals("Manager", StringComparison.OrdinalIgnoreCase) && branchId.HasValue)
            {
                query = query.Where(p => p.Employee.Branch == branchId.Value);
            }

            if (!string.IsNullOrEmpty(status))
                query = query.Where(p => p.PayStatus == status);

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Employee.FirstName.Contains(search) || 
                                       p.Employee.LastName.Contains(search) || 
                                       p.PayrollID.ToString().Contains(search));
            }

            var payrolls = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();

            // Filter employee and schedule selections for Manager
            var employeeQuery = _context.Employees.Where(e => e.Status == "Active");
            if (role != null && role.Equals("Manager", StringComparison.OrdinalIgnoreCase) && branchId.HasValue)
            {
                employeeQuery = employeeQuery.Where(e => e.Branch == branchId.Value);
            }

            var viewModel = new PayrollManagementViewModel
            {
                Payrolls = payrolls.Select(p => new PayrollRowViewModel
                {
                    PayrollId = p.PayrollID,
                    EmployeeName = p.Employee.FullName,
                    Position = p.Employee.Position ?? "Staff",
                    Branch = p.Employee.BranchNavigation?.BranchName ?? "N/A",
                    Period = $"{p.PeriodStart?.ToString("MMM d")}-{p.PeriodEnd?.ToString("d, yyyy")}",
                    TotalHours = p.TotalHours ?? 0m,
                    GrossPay = p.TotalPayment ?? 0m,
                    PayStatus = p.PayStatus,
                    CreatedAt = p.CreatedAt ?? DateTime.Now
                }).ToList(),
                SelectedStatus = status,
                SelectedDateRange = dateRange,
                SearchQuery = search,
                TotalPayable = payrolls.Where(p => p.PayStatus != "Paid").Sum(p => p.TotalPayment ?? 0m),
                PaidCount = payrolls.Count(p => p.PayStatus == "Paid"),
                PendingCount = payrolls.Count(p => p.PayStatus == "Pending" || p.PayStatus == "Processing"),
                Employees = await employeeQuery.ToListAsync(),
                Schedules = await _context.PayrollSchedules.Where(s => s.Status == "Active").ToListAsync()
            };

            return View("~/Views/HR/Payroll.cshtml", viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> GetPayrollDetails(int id)
        {
            var p = await _context.Payrolls
                .Include(p => p.Employee)
                .ThenInclude(e => e.BranchNavigation)
                .Include(p => p.PayrollSchedule)
                .Include(p => p.Tax)
                .FirstOrDefaultAsync(py => py.PayrollID == id);

            if (p == null) return NotFound();

            var viewModel = new PaymentConfirmationViewModel
            {
                PayrollId = p.PayrollID,
                EmployeeName = p.Employee.FullName,
                Position = p.Employee.Position ?? "Staff",
                Branch = p.Employee.BranchNavigation?.BranchName ?? "N/A",
                PeriodStart = p.PeriodStart ?? DateTime.Now,
                PeriodEnd = p.PeriodEnd ?? DateTime.Now,
                TotalHours = p.TotalHours ?? 0m,
                GrossPay = p.TotalPayment ?? 0m,
                CurrentStatus = p.PayStatus,
                CreatedAt = p.CreatedAt ?? DateTime.Now
            };

            // Add deductions based on the linked Tax record if it exists
            if (p.Tax != null)
            {
                viewModel.Deductions.Add(new DeductionViewModel 
                { 
                    TaxName = p.Tax.TaxName, 
                    Rate = p.Tax.TaxPercentage, 
                    Amount = viewModel.GrossPay * (p.Tax.TaxPercentage / 100)
                });
            }

            ViewBag.IsModalRequest = true;
            return PartialView("~/Views/HR/Payroll.cshtml", viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmPayment(int payrollId)
        {
            var p = await _context.Payrolls.FindAsync(payrollId);
            if (p == null) return Json(new { success = false, message = "Payroll record not found." });

            p.PayStatus = "Paid";
            // NO update to Notes, PaymentMethod, PaymentReference, or PaymentDate as per user request
            
            await _context.SaveChangesAsync();

            var uidStr = HttpContext.Session.GetString("UserID");
            int? uid = int.TryParse(uidStr, out int parsedId) ? parsedId : null;
            await IT_15_UrbanGrind.Controllers.Settings.UserLogsController.AddLog(_context, uid, "Confirm Payment", $"Confirmed payment for Payroll ID {payrollId}.", HttpContext.Connection.RemoteIpAddress?.ToString());

            return Json(new { success = true, payrollId = p.PayrollID });
        }

        [HttpPost]
        public async Task<IActionResult> ProcessPayroll(int employeeId, int scheduleId, DateTime periodStart, DateTime periodEnd)
        {
            try
            {
                var emp = await _context.Employees.FindAsync(employeeId);
                if (emp == null) return Json(new { success = false, message = "Employee not found." });

                var overlapping = await _context.Payrolls
                    .AnyAsync(p => p.EmployeeID == employeeId && 
                                  ((periodStart >= p.PeriodStart && periodStart <= p.PeriodEnd) ||
                                   (periodEnd >= p.PeriodStart && periodEnd <= p.PeriodEnd)));

                if (overlapping)
                    return Json(new { success = false, message = "Error: Overlapping payroll period detected for this employee." });

                var hours = await _context.Attendances
                    .Where(a => a.EmployeeID == employeeId && a.AttendanceDate >= periodStart && a.AttendanceDate <= periodEnd)
                    .ToListAsync();
                
                decimal totalHours = 0;
                foreach(var a in hours)
                {
                    if (a.TimeStart.HasValue && a.TimeOut.HasValue)
                        totalHours += (decimal)(a.TimeOut.Value - a.TimeStart.Value).TotalHours;
                }

                if (totalHours == 0) totalHours = 40; 

                decimal gross = totalHours * (emp.BaseSalary ?? 0m);

                var payroll = new Payroll
                {
                    EmployeeID = employeeId,
                    PayrollScheduleID = scheduleId,
                    PeriodStart = periodStart,
                    PeriodEnd = periodEnd,
                    TotalHours = totalHours,
                    TotalPayment = gross,
                    PayStatus = "Pending",
                    CreatedAt = DateTime.Now
                };

                _context.Payrolls.Add(payroll);
                await _context.SaveChangesAsync();

                var uidStr = HttpContext.Session.GetString("UserID");
                int? uid = int.TryParse(uidStr, out int parsedId) ? parsedId : null;
                await IT_15_UrbanGrind.Controllers.Settings.UserLogsController.AddLog(_context, uid, "Process Payroll", $"Processed payroll for Employee ID {employeeId}.", HttpContext.Connection.RemoteIpAddress?.ToString());

                return Json(new { success = true, payrollId = payroll.PayrollID });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private (DateTime, DateTime) GetDateRange(string range)
        {
            DateTime now = DateTime.Now;
            switch (range)
            {
                case "Today":
                    return (now.Date, now.Date.AddHours(23).AddMinutes(59));
                case "This Week":
                    int diff = (7 + (now.DayOfWeek - DayOfWeek.Monday)) % 7;
                    return (now.AddDays(-1 * diff).Date, now.AddDays(-1 * diff + 6).Date.AddHours(23));
                case "This Year":
                    return (new DateTime(now.Year, 1, 1), new DateTime(now.Year, 12, 31, 23, 59, 59));
                case "All":
                    return (DateTime.MinValue, DateTime.MaxValue);
                case "This Month":
                default:
                    return (new DateTime(now.Year, now.Month, 1), new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)).AddHours(23));
            }
        }
    }
}
