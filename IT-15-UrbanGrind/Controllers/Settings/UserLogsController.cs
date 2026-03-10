using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace IT_15_UrbanGrind.Controllers.Settings
{
    [Authorize]
    [Route("Settings/[action]")]
    public class UserLogsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UserLogsController(ApplicationDbContext context)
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

            if (allowedRoles.Length == 0)
            {
                return null;
            }

            if (role == "SuperAdmin")
            {
                return null;
            }

            if (allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            if (role == "Employee")
            {
                return RedirectToAction("EmployeeDashboard", "Dashboard");
            }

            return RedirectToAction("Dashboard", "Dashboard");
        }

        public IActionResult UserLogs(string roleFilter = "All", string dateFilter = "All")
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var query = _context.UserLogs
                .Include(l => l.User)
                .ThenInclude(u => u.Employee)
                .AsQueryable();

            // Role Filtering
            if (roleFilter != "All")
            {
                query = query.Where(l => l.User.Role == roleFilter);
            }

            // Date Filtering
            var now = DateTime.Now;
            if (dateFilter == "Day")
            {
                query = query.Where(l => l.Timestamp.Date == now.Date);
            }
            else if (dateFilter == "Week")
            {
                var startOfWeek = now.AddDays(-(int)now.DayOfWeek);
                query = query.Where(l => l.Timestamp >= startOfWeek);
            }
            else if (dateFilter == "Month")
            {
                query = query.Where(l => l.Timestamp.Month == now.Month && l.Timestamp.Year == now.Year);
            }
            else if (dateFilter == "Year")
            {
                query = query.Where(l => l.Timestamp.Year == now.Year);
            }

            var logs = query.OrderByDescending(l => l.Timestamp).ToList();

            ViewBag.CurrentRoleFilter = roleFilter;
            ViewBag.CurrentDateFilter = dateFilter;

            return View("~/Views/Settings/UserLogs.cshtml", logs);
        }

        public static async Task AddLog(ApplicationDbContext context, int? userId, string action, string details = null, string ip = null)
        {
            var log = new UserLog
            {
                UserID = userId,
                Action = action,
                Details = details,
                Timestamp = DateTime.Now,
                IPAddress = ip
            };
            context.UserLogs.Add(log);
            await context.SaveChangesAsync();
        }
    }
}
