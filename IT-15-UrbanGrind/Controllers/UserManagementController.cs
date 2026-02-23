using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IT_15_UrbanGrind.Controllers
{
    public class UserManagementController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UserManagementController(ApplicationDbContext context)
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

        public IActionResult Index(string? searchTerm, string? roleFilter, string? statusFilter)
        {
            // Admin, SuperAdmin
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var query = _context.SystemUsers.Include(u => u.Employee).AsQueryable();

            // Apply search filter
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = searchTerm.ToLower();
                query = query.Where(u =>
                    u.Username.ToLower().Contains(searchTerm) ||
                    (u.Employee != null && (
                        u.Employee.FirstName.ToLower().Contains(searchTerm) ||
                        u.Employee.LastName.ToLower().Contains(searchTerm) ||
                        u.Employee.Email.ToLower().Contains(searchTerm)
                    )));
            }

            // Apply role filter
            if (!string.IsNullOrEmpty(roleFilter) && roleFilter != "All Roles")
            {
                query = query.Where(u => u.Role == roleFilter);
            }

            // Apply status filter (default to Active)
            if (string.IsNullOrEmpty(statusFilter) || statusFilter == "Active")
            {
                query = query.Where(u => u.Status == "Active");
            }
            else if (statusFilter == "Inactive")
            {
                query = query.Where(u => u.Status == "Inactive");
            }
            // "All Status" shows everything, so no filter applied

            var users = query.OrderBy(u => u.Username).ToList();

            // Get employees who don't have a user account yet
            var employeesWithAccounts = _context.SystemUsers.Where(u => u.EmployeeID != null).Select(u => u.EmployeeID).ToList();
            var availableEmployees = _context.Employees
                .Where(e => e.Status == "Active" && !employeesWithAccounts.Contains(e.EmployeeID))
                .OrderBy(e => e.LastName)
                .ThenBy(e => e.FirstName)
                .ToList();

            // Stats
            var allUsers = _context.SystemUsers.ToList();
            ViewBag.TotalUsers = allUsers.Count;
            ViewBag.ActiveUsers = allUsers.Count(u => u.Status == "Active");
            ViewBag.ManagerCount = allUsers.Count(u => u.Role == "Manager");
            ViewBag.EmployeeCount = allUsers.Count(u => u.Role == "Emp");

            ViewBag.SearchTerm = searchTerm;
            ViewBag.RoleFilter = roleFilter;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.AvailableEmployees = availableEmployees;

            return View(users);
        }

        [HttpPost]
        public IActionResult CreateUser(SystemUser user)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            // Check if username already exists (case-insensitive)
            if (_context.SystemUsers.Any(u => u.Username.ToLower() == user.Username.ToLower()))
            {
                TempData["Error"] = "Username already exists. Please choose a different username.";
                return RedirectToAction("Index");
            }

            // Hash the password
            var passwordHasher = new Microsoft.AspNetCore.Identity.PasswordHasher<SystemUser>();
            user.Password = passwordHasher.HashPassword(user, user.Password);

            user.Status = "Active";
            user.CreatedAt = DateTime.Now;
            _context.SystemUsers.Add(user);
            _context.SaveChanges();
            TempData["Success"] = "User created successfully!";

            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult GetUser(int id)
        {
            var user = _context.SystemUsers.Include(u => u.Employee).FirstOrDefault(u => u.UserID == id);
            if (user == null)
            {
                return NotFound();
            }
            return Json(new
            {
                user.UserID,
                user.EmployeeID,
                user.Username,
                user.Role,
                user.Status,
                EmployeeName = user.Employee != null ? $"{user.Employee.LastName}, {user.Employee.FirstName}" : "N/A"
            });
        }

        [HttpPost]
        public IActionResult UpdateUser(SystemUser user)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var existingUser = _context.SystemUsers.Find(user.UserID);
            if (existingUser == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction("Index");
            }

            // Check if username already exists (exclude current user, case-insensitive)
            if (_context.SystemUsers.Any(u => u.Username.ToLower() == user.Username.ToLower() && u.UserID != user.UserID))
            {
                TempData["Error"] = "Username already exists. Please choose a different username.";
                return RedirectToAction("Index");
            }

            existingUser.Username = user.Username;
            existingUser.Role = user.Role;
            existingUser.UpdatedAt = DateTime.Now;

            // Only update password if provided
            if (!string.IsNullOrEmpty(user.Password))
            {
                var passwordHasher = new Microsoft.AspNetCore.Identity.PasswordHasher<SystemUser>();
                existingUser.Password = passwordHasher.HashPassword(existingUser, user.Password);
            }

            _context.SaveChanges();
            TempData["Success"] = "User updated successfully!";

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult DeactivateUser(int id)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var user = _context.SystemUsers.Find(id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction("Index");
            }

            user.Status = "Inactive";
            user.UpdatedAt = DateTime.Now;
            _context.SaveChanges();
            TempData["Success"] = "User deactivated successfully!";

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ActivateUser(int id)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var user = _context.SystemUsers.Find(id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction("Index");
            }

            user.Status = "Active";
            user.UpdatedAt = DateTime.Now;
            _context.SaveChanges();
            TempData["Success"] = "User activated successfully!";

            return RedirectToAction("Index");
        }
    }
}
