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

        public async Task<IActionResult> Index(
            string status,
            string dateRange = "All",
            string search = null,
            DateTime? periodStart = null,
            DateTime? periodEnd = null)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var role = HttpContext.Session.GetString("Role");
            var branchId = HttpContext.Session.GetInt32("BranchID");

            // Default pay period to current month
            var pStart = periodStart ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var pEnd = periodEnd ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month,
                           DateTime.DaysInMonth(DateTime.Now.Year, DateTime.Now.Month));

            (DateTime start, DateTime end) = GetDateRange(dateRange);

            // === EXISTING PAYROLL RECORDS ===
            var query = _context.Payrolls
                .Include(p => p.Employee)
                .ThenInclude(e => e.BranchNavigation)
                .Where(p => p.PeriodStart >= start && p.PeriodEnd <= end)
                .AsQueryable();

            if (role != null && role.Equals("Manager", StringComparison.OrdinalIgnoreCase) && branchId.HasValue)
                query = query.Where(p => p.Employee.Branch == branchId.Value);

            if (!string.IsNullOrEmpty(status))
                query = query.Where(p => p.PayStatus == status);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(p =>
                    p.Employee.FirstName.Contains(search) ||
                    p.Employee.LastName.Contains(search) ||
                    p.PayrollID.ToString().Contains(search));

            var payrolls = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();

            // === PENDING CALCULATIONS (attendance-based, not yet in Payroll table) ===
            IQueryable<Employee> employeeQuery = _context.Employees
                .Where(e => e.Status == "Active")
                .Include(e => e.BranchNavigation);

            if (role != null && role.Equals("Manager", StringComparison.OrdinalIgnoreCase) && branchId.HasValue)
                employeeQuery = employeeQuery.Where(e => e.Branch == branchId.Value);

            var activeEmployees = await employeeQuery.ToListAsync();

            // Load attendance for the selected period
            var attendanceData = await _context.Attendances
                .Where(a => a.AttendanceDate >= pStart.Date && a.AttendanceDate <= pEnd.Date)
                .ToListAsync();

            // Employees already processed in this period (any overlap)
            var alreadyProcessedIds = await _context.Payrolls
                .Where(p =>
                    (p.PeriodStart.HasValue && p.PeriodStart.Value <= pEnd) &&
                    (p.PeriodEnd.HasValue && p.PeriodEnd.Value >= pStart))
                .Select(p => p.EmployeeID)
                .Distinct()
                .ToListAsync();

            // Active Taxes
            var activeTaxes = await _context.Taxes.Where(t => t.IsActive == true).ToListAsync();
            decimal totalTaxPercentage = activeTaxes.Sum(t => t.TaxPercentage);

            // Available Sales
            var availableSalesQuery = _context.Sales.Where(s => s.IsActive == true);
            if (role != null && role.Equals("Manager", StringComparison.OrdinalIgnoreCase) && branchId.HasValue)
                availableSalesQuery = availableSalesQuery.Where(s => s.BranchID == branchId.Value);
            var availableSales = await availableSalesQuery.OrderByDescending(s => s.CreatedAt).ToListAsync();

            var pendingCalcs = new List<PendingPayrollRowViewModel>();

            foreach (var emp in activeEmployees)
            {
                if (alreadyProcessedIds.Contains(emp.EmployeeID)) continue;

                var empAttendance = attendanceData.Where(a => a.EmployeeID == emp.EmployeeID).ToList();
                if (!empAttendance.Any()) continue;

                int attendanceDays = empAttendance.Select(a => a.AttendanceDate.Date).Distinct().Count();
                decimal basePay = Math.Round(attendanceDays * (emp.BaseSalary ?? 0m), 2);

                int overtimeCount = empAttendance.Count(a => a.StatusEnd == "Overtime");
                decimal overtimePay = overtimeCount * 100m;

                decimal subtotal = basePay + overtimePay;
                decimal taxAmount = Math.Round(subtotal * (totalTaxPercentage / 100m), 2);
                decimal finalPay = subtotal - taxAmount;

                int? firstAttendanceId = empAttendance.OrderBy(a => a.AttendanceID).Select(a => a.AttendanceID).FirstOrDefault();
                if (firstAttendanceId == 0) firstAttendanceId = null;

                pendingCalcs.Add(new PendingPayrollRowViewModel
                {
                    EmployeeID = emp.EmployeeID,
                    EmployeeName = emp.FullName,
                    Position = emp.Position ?? "Staff",
                    Branch = emp.BranchNavigation?.BranchName ?? "N/A",
                    BaseSalary = emp.BaseSalary ?? 0m,
                    AttendanceDays = attendanceDays,
                    BasePay = basePay,
                    OvertimeCount = overtimeCount,
                    OvertimePay = overtimePay,
                    Subtotal = subtotal,
                    TotalTaxPercentage = totalTaxPercentage,
                    TaxAmount = taxAmount,
                    FinalPay = finalPay,
                    FirstAttendanceID = firstAttendanceId
                });
            }

            // Apply search to pending list too
            if (!string.IsNullOrEmpty(search))
            {
                pendingCalcs = pendingCalcs
                    .Where(p => p.EmployeeName.Contains(search, StringComparison.OrdinalIgnoreCase))
                    .ToList();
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
                PendingCalculations = pendingCalcs,
                SelectedStatus = status,
                SelectedDateRange = dateRange,
                SearchQuery = search,
                TotalPayable = payrolls.Where(p => p.PayStatus != "Paid").Sum(p => p.TotalPayment ?? 0m),
                PaidCount = payrolls.Count(p => p.PayStatus == "Paid"),
                PendingCount = payrolls.Count(p => p.PayStatus == "Pending" || p.PayStatus == "Processing"),
                TotalGrossPayPending = pendingCalcs.Sum(p => p.FinalPay),
                TotalHoursPending = pendingCalcs.Sum(p => (decimal)p.AttendanceDays),
                Employees = activeEmployees,
                Schedules = await _context.PayrollSchedules.Where(s => s.Status == "Active").ToListAsync(),
                AllSchedules = await _context.PayrollSchedules.ToListAsync(),
                ActiveTaxes = activeTaxes,
                AvailableSales = availableSales,
                PeriodStart = pStart,
                PeriodEnd = pEnd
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
            await _context.SaveChangesAsync();

            var uidStr = HttpContext.Session.GetString("UserID");
            int? uid = int.TryParse(uidStr, out int parsedId) ? parsedId : null;
            await IT_15_UrbanGrind.Controllers.Settings.UserLogsController.AddLog(
                _context, uid, "Confirm Payment",
                $"Confirmed payment for Payroll ID {payrollId}.",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Json(new { success = true, payrollId = p.PayrollID });
        }

        [HttpPost]
        public async Task<IActionResult> ProcessPayroll(int employeeId, int scheduleId, DateTime periodStart, DateTime periodEnd, int? salesId)
        {
            try
            {
                var emp = await _context.Employees.FindAsync(employeeId);
                if (emp == null) return Json(new { success = false, message = "Employee not found." });

                var overlapping = await _context.Payrolls
                    .AnyAsync(p => p.EmployeeID == employeeId &&
                                   p.PeriodStart.HasValue && p.PeriodEnd.HasValue &&
                                   p.PeriodStart.Value <= periodEnd &&
                                   p.PeriodEnd.Value >= periodStart);

                if (overlapping)
                    return Json(new { success = false, message = "Error: Overlapping payroll period detected for this employee." });

                var hours = await _context.Attendances
                    .Where(a => a.EmployeeID == employeeId &&
                                a.AttendanceDate >= periodStart.Date &&
                                a.AttendanceDate <= periodEnd.Date)
                    .ToListAsync();

                int attendanceDays = hours.Select(a => a.AttendanceDate.Date).Distinct().Count();
                decimal basePay = Math.Round(attendanceDays * (emp.BaseSalary ?? 0m), 2);

                int overtimeCount = hours.Count(a => a.StatusEnd == "Overtime");
                decimal overtimePay = overtimeCount * 100m;

                decimal subtotal = basePay + overtimePay;

                var activeTaxes = await _context.Taxes.Where(t => t.IsActive == true).ToListAsync();
                decimal totalTaxPercentage = activeTaxes.Sum(t => t.TaxPercentage);
                decimal taxAmount = Math.Round(subtotal * (totalTaxPercentage / 100m), 2);

                decimal finalPay = subtotal - taxAmount;

                int? firstAttendanceId = hours.OrderBy(a => a.AttendanceID).Select(a => a.AttendanceID).FirstOrDefault();
                if (firstAttendanceId == 0) firstAttendanceId = null;

                int? firstTaxId = activeTaxes.OrderByDescending(t => t.TaxPercentage).Select(t => t.TaxID).FirstOrDefault();
                if (firstTaxId == 0) firstTaxId = null;

                var payroll = new Payroll
                {
                    EmployeeID = employeeId,
                    PayrollScheduleID = scheduleId,
                    PeriodStart = periodStart,
                    PeriodEnd = periodEnd,
                    TotalHours = attendanceDays,
                    TotalPayment = finalPay,
                    PayStatus = "Pending",
                    CreatedAt = DateTime.Now,
                    AttendanceID = firstAttendanceId,
                    TaxID = firstTaxId,
                    SalesID = salesId
                };

                _context.Payrolls.Add(payroll);
                await _context.SaveChangesAsync();

                var uidStr = HttpContext.Session.GetString("UserID");
                int? uid = int.TryParse(uidStr, out int parsedId) ? parsedId : null;
                await IT_15_UrbanGrind.Controllers.Settings.UserLogsController.AddLog(
                    _context, uid, "Process Payroll",
                    $"Processed payroll for Employee ID {employeeId}.",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Json(new { success = true, payrollId = payroll.PayrollID });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // === PAYROLL SCHEDULE CRUD ===

        [HttpGet]
        public async Task<IActionResult> GetSchedules()
        {
            var schedules = await _context.PayrollSchedules.ToListAsync();
            return Json(schedules.Select(s => new
            {
                s.PayrollScheduleID,
                s.ScheduleName,
                s.PayFrequency,
                s.Status
            }));
        }

        [HttpPost]
        public async Task<IActionResult> SaveSchedule(int? id, string scheduleName, int payFrequency, string schedStatus)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return Json(new { success = false, message = "Unauthorized." });

            if (string.IsNullOrWhiteSpace(scheduleName))
                return Json(new { success = false, message = "Schedule name is required." });

            try
            {
                if (id.HasValue && id.Value > 0)
                {
                    var existing = await _context.PayrollSchedules.FindAsync(id.Value);
                    if (existing == null) return Json(new { success = false, message = "Schedule not found." });
                    existing.ScheduleName = scheduleName.Trim();
                    existing.PayFrequency = payFrequency;
                    existing.Status = schedStatus;
                }
                else
                {
                    _context.PayrollSchedules.Add(new PayrollSchedule
                    {
                        ScheduleName = scheduleName.Trim(),
                        PayFrequency = payFrequency,
                        Status = schedStatus
                    });
                }

                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteSchedule(int id)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return Json(new { success = false, message = "Unauthorized." });

            try
            {
                var schedule = await _context.PayrollSchedules.FindAsync(id);
                if (schedule == null) return Json(new { success = false, message = "Schedule not found." });

                var isUsed = await _context.Payrolls.AnyAsync(p => p.PayrollScheduleID == id);
                if (isUsed)
                {
                    // Soft-delete: deactivate so FK constraint is preserved
                    schedule.Status = "Inactive";
                }
                else
                {
                    _context.PayrollSchedules.Remove(schedule);
                }

                await _context.SaveChangesAsync();
                return Json(new { success = true });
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
                    return (new DateTime(now.Year, now.Month, 1),
                            new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)).AddHours(23));
            }
        }
    }
}
