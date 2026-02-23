using System.Linq;
using IT_15_UrbanGrind.Data;
using Microsoft.AspNetCore.Mvc;

namespace IT_15_UrbanGrind.Controllers
{
    public class NotificationsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NotificationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Check access based on roles
        private IActionResult? CheckAccess(params string[] allowedRoles)
        {
            var role = HttpContext.Session.GetString("Role");
            if (string.IsNullOrEmpty(role))
            {
                return RedirectToAction("Login", "Account");
            }

            // If no specific roles are required, just being logged in is enough
            if (allowedRoles.Length == 0)
            {
                return null;
            }

            // SuperAdmin has access to everything
            if (role == "SuperAdmin")
            {
                return null;
            }

            // Check if user has one of the allowed roles
            if (allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            // Access denied handling
            if (role == "Employee")
            {
                return RedirectToAction("EmployeeDashboard", "Dashboard");
            }

            return RedirectToAction("Dashboard", "Dashboard");
        }

        public IActionResult Index()
        {
            // Admin, Manager, Employee
            var check = CheckAccess("Admin", "Manager", "Employee");
            if (check != null) return check;
            return View();
        }
    }
}
