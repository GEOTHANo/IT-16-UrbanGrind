using System.Linq;
using IT_15_UrbanGrind.Data;
using Microsoft.AspNetCore.Mvc;

namespace IT_15_UrbanGrind.Controllers
{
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
                return RedirectToAction("EmployeeDashboard");
            }

            return RedirectToAction("Index");
        }

        public IActionResult Index()
        {
            var role = HttpContext.Session.GetString("Role");
            if (role == "Employee") return RedirectToAction("EmployeeDashboard");
            return RedirectToAction("Dashboard");
        }

        public IActionResult Dashboard()
        {
            var check = CheckAccess("SuperAdmin", "Admin", "Manager");
            if (check != null) return check;
            return View();
        }

        public IActionResult EmployeeDashboard()
        {
            var check = CheckAccess("Employee");
            if (check != null) return check;
            return View();
        }
    }
}
