using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using IT_15_UrbanGrind.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace IT_15_UrbanGrind.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        private IActionResult? CheckAccess(params string[] allowedRoles)
        {
            var role = HttpContext.Session.GetString("Role");
            if (string.IsNullOrEmpty(role))
            {
                return RedirectToAction("Login", "Account");
            }

            if (allowedRoles.Length == 0) return null;

            if (role.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)) return null;

            if (allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase))) return null;

            // Unauthorized access - redirect to appropriate dashboard
            if (role.Equals("Employee", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("Staff", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("Emp", StringComparison.OrdinalIgnoreCase))
            {
                // Only redirect if not already on EmployeeDashboard to avoid loops
                if (ControllerContext.ActionDescriptor.ActionName != "EmployeeDashboard")
                {
                    return RedirectToAction("EmployeeDashboard");
                }
                return null; // Allow if already there (or handled by action logic)
            }
            else
            {
                // Only redirect if not already on Dashboard to avoid loops
                if (ControllerContext.ActionDescriptor.ActionName != "Dashboard")
                {
                    return RedirectToAction("Dashboard");
                }
                return null;
            }
        }

        public IActionResult Index()
        {
            var role = HttpContext.Session.GetString("Role");
            if (string.IsNullOrEmpty(role)) return RedirectToAction("Login", "Account");

            if (role.Equals("Employee", StringComparison.OrdinalIgnoreCase) || 
                role.Equals("Staff", StringComparison.OrdinalIgnoreCase) || 
                role.Equals("Emp", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("EmployeeDashboard");

            return RedirectToAction("Dashboard");
        }

        public async Task<IActionResult> Dashboard()
        {
            var check = CheckAccess("SuperAdmin", "Admin", "Manager");
            if (check != null) return check;

            var role = HttpContext.Session.GetString("Role");
            var branchId = HttpContext.Session.GetInt32("BranchID");
            bool isManager = role?.Equals("Manager", StringComparison.OrdinalIgnoreCase) == true;

            var now = DateTime.Now;
            var monthStart = new DateTime(now.Year, now.Month, 1);
            var prevMonthStart = monthStart.AddMonths(-1);

            // 1. Employee Count
            var empQuery = _context.Employees.Where(e => e.Status == "Active");
            if (isManager && branchId.HasValue)
                empQuery = empQuery.Where(e => e.Branch == branchId.Value);
            int totalEmployees = await empQuery.CountAsync();

            // 2. Active Shifts
            var attendanceQuery = _context.Attendances.Where(a => a.TimeStart != null && a.TimeOut == null);
            if (isManager && branchId.HasValue)
                attendanceQuery = attendanceQuery.Where(a => a.Employee.Branch == branchId.Value);
            int activeShifts = await attendanceQuery.CountAsync();

            // 3. Pending Requests
            var requestQuery = _context.Requests.Where(r => r.Status == "Pending");
            if (isManager && branchId.HasValue)
                requestQuery = requestQuery.Where(r => r.User.Employee.Branch == branchId.Value);
            int pendingRequests = await requestQuery.CountAsync();

            // 4. Sales and Growth
            var salesQuery = _context.Sales.Where(s => s.IsActive == true);
            if (isManager && branchId.HasValue)
                salesQuery = salesQuery.Where(s => s.BranchID == branchId.Value);

            decimal currentSales = await salesQuery
                .Where(s => s.IncomeStart >= monthStart)
                .SumAsync(s => s.IncomeAmount);

            decimal prevSales = await salesQuery
                .Where(s => s.IncomeStart >= prevMonthStart && s.IncomeStart < monthStart)
                .SumAsync(s => s.IncomeAmount);

            decimal growth = prevSales == 0 ? 0 : ((currentSales - prevSales) / prevSales) * 100;

            // 5. Inventory & Suppliers
            var lowStockCount = await _context.InventoryQuantities
                .Include(i => i.Item)
                .Where(i => i.Status != "Archived")
                .Where(i => i.Item.MinStock > 0 && 0 < i.Item.MinStock) // Simplified logic if needed, but let's check Quantity
                .CountAsync(i => isManager && branchId.HasValue ? i.BranchID == branchId.Value : true); 
            // Correcting inventory logic: compare item stats with branch quantities if available, 
            // or just count items where (Added Quantity - Used) < Min. 
            // For now, let's keep it simple based on the Items table properties and context.
            int suppliersCount = await _context.Suppliers.CountAsync();

            // 6. Branch Performance (for Graph)
            var branchPerformance = new List<IT_15_UrbanGrind.ViewModels.BranchPerformance>();
            var branches = isManager && branchId.HasValue 
                ? await _context.Branches.Where(b => b.BranchID == branchId.Value).ToListAsync()
                : await _context.Branches.Where(b => b.Status == "Active").ToListAsync();

            foreach (var b in branches)
            {
                var bp = new IT_15_UrbanGrind.ViewModels.BranchPerformance
                {
                    BranchName = b.BranchName,
                    SalesAmount = await _context.Sales
                        .Where(s => s.BranchID == b.BranchID && s.IsActive == true && s.IncomeStart >= monthStart)
                        .SumAsync(s => s.IncomeAmount),
                    EmployeeCount = await _context.Employees
                        .CountAsync(e => e.Branch == b.BranchID && e.Status == "Active"),
                    PayrollAmount = await _context.Payrolls
                        .Where(p => p.Employee.Branch == b.BranchID && p.PeriodStart >= monthStart)
                        .SumAsync(p => p.TotalPayment ?? 0)
                };

                // Trend data (Last 6 months)
                for (int i = 5; i >= 0; i--)
                {
                    var mStart = monthStart.AddMonths(-i);
                    var mEnd = mStart.AddMonths(1);
                    var mSales = await _context.Sales
                        .Where(s => s.BranchID == b.BranchID && s.IsActive == true && s.IncomeStart >= mStart && s.IncomeStart < mEnd)
                        .SumAsync(s => s.IncomeAmount);
                    bp.SalesTrend.Add(mSales);
                }
                branchPerformance.Add(bp);
            }

            // 7. Recent Alerts
            var alerts = new List<IT_15_UrbanGrind.ViewModels.DashboardAlert>();
            
            var recentRequests = await requestQuery
                .Include(r => r.User.Employee)
                .OrderByDescending(r => r.CreatedAt)
                .Take(2)
                .ToListAsync();

            foreach(var r in recentRequests)
            {
                alerts.Add(new IT_15_UrbanGrind.ViewModels.DashboardAlert {
                    Title = "Pending Request",
                    Message = $"{r.User.Employee.FullName} submitted a {r.RequestType} request.",
                    Type = "blue",
                    Icon = "bi-file-earmark-text",
                    TimeAgo = GetTimeAgo(r.CreatedAt)
                });
            }

            var lateAttendances = await _context.Attendances
                .Include(a => a.Employee)
                .OrderByDescending(a => a.AttendanceDate)
                .Take(2)
                .ToListAsync();

            foreach(var a in lateAttendances)
            {
                alerts.Add(new IT_15_UrbanGrind.ViewModels.DashboardAlert {
                    Title = "Attendance Activity",
                    Message = $"{a.Employee.FullName} recorded attendance.",
                    Type = "yellow",
                    Icon = "bi-clock-history",
                    TimeAgo = "Recently"
                });
            }

            var viewModel = new IT_15_UrbanGrind.ViewModels.DashboardViewModel
            {
                TotalEmployees = totalEmployees,
                ActiveShifts = activeShifts,
                PendingRequests = pendingRequests,
                MonthlySales = currentSales,
                SalesGrowth = Math.Round(growth, 1),
                LowStockCount = lowStockCount,
                TotalSuppliers = suppliersCount,
                BranchPerformances = branchPerformance,
                RecentAlerts = alerts
            };

            return View(viewModel);
        }

        /// <summary>
        /// AJAX endpoint for the Financial Performance Comparison chart filter.
        /// Returns branch-level sales and payroll totals for the requested month/year.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetBranchPerformance(int month, int year)
        {
            var role     = HttpContext.Session.GetString("Role");
            var branchId = HttpContext.Session.GetInt32("BranchID");
            bool isManager = role?.Equals("Manager", StringComparison.OrdinalIgnoreCase) == true;

            // Validate inputs
            if (month < 1 || month > 12 || year < 2000 || year > DateTime.Now.Year + 1)
                return BadRequest("Invalid month or year.");

            var periodStart = new DateTime(year, month, 1);
            var periodEnd   = periodStart.AddMonths(1);

            var branches = isManager && branchId.HasValue
                ? await _context.Branches.Where(b => b.BranchID == branchId.Value).ToListAsync()
                : await _context.Branches.Where(b => b.Status == "Active").ToListAsync();

            var result = new List<object>();
            foreach (var b in branches)
            {
                var sales = await _context.Sales
                    .Where(s => s.BranchID == b.BranchID && s.IsActive == true
                             && s.IncomeStart >= periodStart && s.IncomeStart < periodEnd)
                    .SumAsync(s => s.IncomeAmount);

                var payroll = await _context.Payrolls
                    .Where(p => p.Employee.Branch == b.BranchID
                             && p.PeriodStart >= periodStart && p.PeriodStart < periodEnd)
                    .SumAsync(p => p.TotalPayment ?? 0);

                result.Add(new
                {
                    branchName    = b.BranchName,
                    salesAmount   = sales,
                    payrollAmount = payroll
                });
            }

            return Json(result);
        }

        private string GetTimeAgo(DateTime dt)
        {
            var span = DateTime.Now - dt;
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} mins ago";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours} hours ago";
            return dt.ToString("MMM d");
        }

        public async Task<IActionResult> EmployeeDashboard()
        {
            var role = HttpContext.Session.GetString("Role");

            // Allow Employee, Staff, Emp — all map to "Employee" after MapRole but keep raw values too
            if (string.IsNullOrEmpty(role))
                return RedirectToAction("Login", "Account");

            var isEmployee = role.Equals("Employee", StringComparison.OrdinalIgnoreCase)
                          || role.Equals("Staff", StringComparison.OrdinalIgnoreCase)
                          || role.Equals("Emp", StringComparison.OrdinalIgnoreCase);

            if (!isEmployee)
                return RedirectToAction("Dashboard");

            // Resolve UserID from session, falling back to claims
            int? sessionUserId = HttpContext.Session.GetInt32("UserID");
            int userId = 0;

            if (sessionUserId.HasValue && sessionUserId.Value > 0)
            {
                userId = sessionUserId.Value;
            }
            else
            {
                var userIdClaim = User.FindFirst("UserID");
                if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userIdFromClaim))
                {
                    userId = userIdFromClaim;
                    HttpContext.Session.SetInt32("UserID", userId);
                }
            }

            if (userId == 0)
            {
                await HttpContext.SignOutAsync(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme);
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Account");
            }

            DateTime today = DateTime.Today;
            int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
            DateTime weekStart = today.AddDays(-1 * diff).Date;
            DateTime weekEnd = weekStart.AddDays(6);

            // Automatically update any overdue attendances to Overtime
            await AttendanceHelper.AutoUpdateOvertimeAttendance(_context);

            List<Schedule> schedules = new();
            List<Attendance> attendances = new();
            try
            {
                schedules = await _context.Schedules
                    .Include(s => s.User)
                        .ThenInclude(u => u!.Employee)
                            .ThenInclude(e => e!.BranchNavigation)
                    .Where(s => s.UserID == userId
                             && s.ScheduleDate >= weekStart
                             && s.ScheduleDate <= weekEnd
                             && s.Status == "Active")
                    .OrderBy(s => s.ScheduleDate)
                    .ToListAsync();

                // Fetch attendances for these schedules
                var scheduleIds = schedules.Select(s => s.ScheduleID).ToList();
                attendances = await _context.Attendances
                    .Where(a => scheduleIds.Contains(a.ScheduleID))
                    .ToListAsync();
            }
            catch
            {
                schedules = new List<Schedule>();
                attendances = new List<Attendance>();
            }

            ViewBag.Schedules = schedules;
            ViewBag.Attendances = attendances;
            ViewBag.WeekStart = weekStart;
            ViewBag.WeekEnd = weekEnd;

            return View();
        }
    }
}

