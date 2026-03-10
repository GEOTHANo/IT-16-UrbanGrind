using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using IT_15_UrbanGrind.Services;

namespace IT_15_UrbanGrind.Controllers.Settings
{
    [Authorize]
    [Route("Settings/[action]/{id?}")]
    public class UserManagementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public UserManagementController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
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

            if (role != null && role.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (role != null && allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            if (role != null && role.Equals("Employee", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("EmployeeDashboard", "Dashboard");
            }

            return RedirectToAction("Dashboard", "Dashboard");
        }

        public IActionResult UserManagement(string? searchTerm, string? roleFilter, string? statusFilter)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var query = _context.SystemUsers.Include(u => u.Employee).AsQueryable();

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

            if (!string.IsNullOrEmpty(roleFilter) && roleFilter != "All Roles")
            {
                query = query.Where(u => u.Role == roleFilter);
            }

            if (string.IsNullOrEmpty(statusFilter) || statusFilter == "Active")
            {
                query = query.Where(u => u.Status == "Active");
                statusFilter = "Active";
            }
            else if (statusFilter == "Inactive")
            {
                query = query.Where(u => u.Status == "Inactive");
            }

            var users = query.OrderBy(u => u.Username).ToList();

            var employeesWithAccounts = _context.SystemUsers
                .Where(u => u.EmployeeID != null)
                .Select(u => u.EmployeeID.Value)
                .Distinct()
                .ToList();

            var availableEmployees = _context.Employees
                .Where(e => !employeesWithAccounts.Contains(e.EmployeeID))
                .OrderBy(e => e.LastName)
                .ThenBy(e => e.FirstName)
                .ToList();

            var allUsers = _context.SystemUsers.ToList();
            ViewBag.TotalUsers = allUsers.Count;
            ViewBag.ActiveUsers = allUsers.Count(u => u.Status == "Active");
            ViewBag.ManagerCount = allUsers.Count(u => u.Role == "Manager");
            ViewBag.EmployeeCount = allUsers.Count(u => u.Role == "Staff");

            ViewBag.SearchTerm = searchTerm;
            ViewBag.RoleFilter = roleFilter;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.AvailableEmployees = availableEmployees;

            return View("~/Views/Settings/UserManagement.cshtml", users);
        }

        [HttpPost]
        public IActionResult CreateUser(SystemUser user)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            try
            {
                if (string.IsNullOrWhiteSpace(user.Username))
                {
                    TempData["Error"] = "Username is required.";
                    return RedirectToAction("UserManagement");
                }

                if (string.IsNullOrWhiteSpace(user.Role))
                {
                    TempData["Error"] = "Role is required.";
                    return RedirectToAction("UserManagement");
                }

                // Role Mapping
                if (user.Role == "Employee") user.Role = "Staff";

                if (_context.SystemUsers.Any(u => u.Username.ToLower() == user.Username.ToLower()))
                {
                    TempData["Error"] = "Username already exists.";
                    return RedirectToAction("UserManagement");
                }

                var passwordHasher = new Microsoft.AspNetCore.Identity.PasswordHasher<SystemUser>();
                user.Password = passwordHasher.HashPassword(user, user.Password);

                user.Status = "Active";
                user.CreatedAt = DateTime.Now;
                user.UpdatedAt = DateTime.Now;

                _context.SystemUsers.Add(user);
                _context.SaveChanges();

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Create User",
                        Details = $"Created new user with username {user.Username}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "User created successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error creating user: " + ex.Message;
            }

            return RedirectToAction("UserManagement");
        }

        [HttpGet]
        public IActionResult GetUser(int id)
        {
            var user = _context.SystemUsers.Include(u => u.Employee).FirstOrDefault(u => u.UserID == id);
            if (user == null) return NotFound();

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

            try
            {
                var existingUser = _context.SystemUsers.Find(user.UserID);
                if (existingUser == null)
                {
                    TempData["Error"] = "User not found.";
                    return RedirectToAction("UserManagement");
                }

                if (_context.SystemUsers.Any(u => u.Username.ToLower() == user.Username.ToLower() && u.UserID != user.UserID))
                {
                    TempData["Error"] = "Username already exists.";
                    return RedirectToAction("UserManagement");
                }

                if (user.Role == "Employee") user.Role = "Staff";

                existingUser.Username = user.Username;
                existingUser.Role = user.Role;
                existingUser.UpdatedAt = DateTime.Now;

                if (!string.IsNullOrEmpty(user.Password))
                {
                    var passwordHasher = new Microsoft.AspNetCore.Identity.PasswordHasher<SystemUser>();
                    existingUser.Password = passwordHasher.HashPassword(existingUser, user.Password);
                }

                _context.SaveChanges();

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Update User",
                        Details = $"Updated user with username {existingUser.Username}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "User updated successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating user: " + ex.Message;
            }

            return RedirectToAction("UserManagement");
        }

        [HttpPost]
        public IActionResult DeactivateUser(int id)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var user = _context.SystemUsers.Find(id);
            if (user != null)
            {
                user.Status = "Inactive";
                user.UpdatedAt = DateTime.Now;
                _context.SaveChanges();

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Deactivate User",
                        Details = $"Deactivated user ID: {user.UserID}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "User deactivated successfully!";
            }
            return RedirectToAction("UserManagement");
        }

        [HttpPost]
        public IActionResult ActivateUser(int id)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var user = _context.SystemUsers.Find(id);
            if (user != null)
            {
                user.Status = "Active";
                user.UpdatedAt = DateTime.Now;
                _context.SaveChanges();

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Activate User",
                        Details = $"Activated user ID: {user.UserID}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "User activated successfully!";
            }
            return RedirectToAction("UserManagement");
        }

        [HttpPost]
        public async Task<IActionResult> CreateAccountWithEmail(int EmployeeID, string Role)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            if (EmployeeID == 0)
            {
                TempData["Error"] = "Please select an employee.";
                return RedirectToAction("UserManagement");
            }

            try
            {
                var employee = _context.Employees.Find(EmployeeID);
                if (employee == null)
                {
                    TempData["Error"] = "Employee not found.";
                    return RedirectToAction("UserManagement");
                }

                if (_context.SystemUsers.Any(u => u.EmployeeID == EmployeeID))
                {
                    TempData["Error"] = "Account already exists for this employee.";
                    return RedirectToAction("UserManagement");
                }

                string username = employee.Email ?? "";
                if (string.IsNullOrEmpty(username))
                {
                    TempData["Error"] = "Employee does not have an email address.";
                    return RedirectToAction("UserManagement");
                }

                if (_context.SystemUsers.Any(u => u.Username.ToLower() == username.ToLower()))
                {
                    TempData["Error"] = $"A user with username '{username}' already exists.";
                    return RedirectToAction("UserManagement");
                }

                // Generate Password: LastName + YYYYMMDD
                string birthDateStr = employee.BirthDate?.ToString("yyyyMMdd") ?? "00000000";
                string rawPassword = $"{employee.LastName}{birthDateStr}";

                // Filter out spaces if any in LastName
                rawPassword = rawPassword.Replace(" ", "");

                var newUser = new SystemUser
                {
                    EmployeeID = EmployeeID,
                    Username = username,
                    Role = Role == "Employee" ? "Staff" : Role,
                    Status = "Active",
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                var passwordHasher = new Microsoft.AspNetCore.Identity.PasswordHasher<SystemUser>();
                newUser.Password = passwordHasher.HashPassword(newUser, rawPassword);

                _context.SystemUsers.Add(newUser);
                await _context.SaveChangesAsync();

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Create User Account",
                        Details = $"Created account for Employee ID {EmployeeID} with username {username}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    await _context.SaveChangesAsync();
                }

                await _emailService.SendNewAccountEmail(
                    employee.Email, 
                    employee.FirstName ?? "Employee", 
                    username, 
                    rawPassword);

                TempData["Success"] = $"Account created successfully! Email sent to {employee.Email}";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Failed to create account: " + ex.Message;
            }

            return RedirectToAction("UserManagement");
        }
    }
}
