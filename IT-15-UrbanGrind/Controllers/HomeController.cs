using System.Linq;
using System.Diagnostics;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace IT_15_UrbanGrind.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        [AllowAnonymous]
        public IActionResult Index()
        {
            // If already logged in and have an active session, redirect to Dashboard
            // If we have a cookie but no session, we should stay on landing page
            // to avoid redirect loops between Dashboard and Login.
            if (User.Identity != null && User.Identity.IsAuthenticated && !string.IsNullOrEmpty(HttpContext.Session.GetString("Role")))
            {
                return RedirectToAction("Index", "Dashboard");
            }
            return View("Landing");
        }

        [AllowAnonymous]
        public IActionResult Landing()
        {
            return View();
        }

        [Authorize]
        public IActionResult Dashboard()
        {
            return RedirectToAction("Dashboard", "Dashboard");
        }

        [Authorize]
        public IActionResult EmployeeDashboard()
        {
            return RedirectToAction("EmployeeDashboard", "Dashboard");
        }

        [Authorize]
        public IActionResult Employee()
        {
            return RedirectToAction("Index", "Employee");
        }

        [Authorize]
        public IActionResult Attendance()
        {
            return RedirectToAction("Index", "Attendance");
        }

        [Authorize]
        public IActionResult Payroll()
        {
            return RedirectToAction("Index", "Payroll");
        }

        [Authorize]
        public IActionResult Schedule()
        {
            return RedirectToAction("Index", "Schedule");
        }

        [Authorize]
        public IActionResult Supplier()
        {
            return RedirectToAction("Supplier", "Inventory");
        }

        [Authorize]
        public IActionResult InventoryItems()
        {
            return RedirectToAction("InventoryItems", "Inventory");
        }

        [Authorize]
        public IActionResult Requests()
        {
            return RedirectToAction("Index", "Requests");
        }

        [Authorize]
        public IActionResult Notifications()
        {
            return RedirectToAction("Index", "Notifications");
        }

        [Authorize]
        public IActionResult UserManagement()
        {
            return RedirectToAction("UserManagement", "UserManagement");
        }

        [Authorize]
        public IActionResult StoreManagement()
        {
            return RedirectToAction("StoreManagement", "StoreManagement");
        }

        [Authorize]
        public IActionResult UserLogs()
        {
            return RedirectToAction("UserLogs", "UserLogs");
        }

        [Authorize]
        public IActionResult SalesManagement()
        {
            return RedirectToAction("SalesManagement", "SalesManagement");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
