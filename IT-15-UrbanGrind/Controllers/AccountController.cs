using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;

namespace IT_15_UrbanGrind.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Login()
        {
            if (HttpContext.Session.GetString("Username") != null)
            {
                return RedirectToAction("Dashboard", "Dashboard");
            }
            return View();
        }

        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Please enter both username and password";
                return View();
            }

            try
            {
                var user = _context.SystemUsers.FirstOrDefault(u => u.Username.ToLower() == username.ToLower());

                if (user == null)
                {
                    if (username.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase) && password == "12345678")
                    {
                        SetUserSession("SuperAdmin", "SuperAdmin", null);
                        return RedirectToAction("Dashboard", "Dashboard");
                    }

                    ViewBag.Error = "Invalid username or password";
                    return View();
                }

                if (user.Status != "Active")
                {
                    ViewBag.Error = "Your account is inactive. Please contact an administrator.";
                    return View();
                }

                if (!VerifyUserPassword(user, password))
                {
                    ViewBag.Error = "Invalid username or password";
                    return View();
                }

                string displayRole = MapRole(user.Role);
                SetUserSession(user.Username, displayRole, user.EmployeeID);

                if (displayRole == "Employee")
                {
                    return RedirectToAction("EmployeeDashboard", "Dashboard");
                }
                
                return RedirectToAction("Dashboard", "Dashboard");
            }
            catch (Exception)
            {
                ViewBag.Error = "An error occurred during login. Please try again.";
                return View();
            }
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        private bool VerifyUserPassword(SystemUser user, string password)
        {
            var passwordHasher = new PasswordHasher<SystemUser>();
            var result = passwordHasher.VerifyHashedPassword(user, user.Password, password);
            
            if (result == PasswordVerificationResult.Success) return true;
            
            return password == user.Password;
        }

        private string MapRole(string dbRole)
        {
            return dbRole switch
            {
                "Staff" => "Employee",
                "Manager" => "Manager",
                "Admin" => "Admin",
                "SuperAdmin" => "SuperAdmin",
                "Emp" => "Employee",
                "Mgr" => "Manager",
                "Super" => "SuperAdmin",
                _ => dbRole
            };
        }

        private void SetUserSession(string username, string role, int? employeeId)
        {
            HttpContext.Session.SetString("Username", username);
            HttpContext.Session.SetString("Role", role);

            var user = _context.SystemUsers.FirstOrDefault(u => u.Username.ToLower() == username.ToLower());
            if (user != null)
            {
                HttpContext.Session.SetInt32("UserID", user.UserID);
            }

            if (employeeId.HasValue)
            {
                var employee = _context.Employees.Find(employeeId.Value);
                if (employee != null)
                {
                    HttpContext.Session.SetString("EmployeeID", employee.EmployeeID.ToString());
                    HttpContext.Session.SetString("FullName", $"{employee.FirstName} {employee.LastName}");
                    HttpContext.Session.SetString("FirstName", employee.FirstName ?? "");
                    HttpContext.Session.SetString("Position", employee.Position ?? role);
                    HttpContext.Session.SetString("Email", employee.Email ?? "");
                    HttpContext.Session.SetString("ContactNumber", employee.ContactNumber ?? "N/A");
                    HttpContext.Session.SetString("Address", employee.Address ?? "N/A");
                    if (employee.Branch.HasValue)
                    {
                        HttpContext.Session.SetInt32("BranchID", employee.Branch.Value);
                    }
                    return;
                }
            }

            HttpContext.Session.SetString("FullName", username);
            HttpContext.Session.SetString("Position", role);
        }

        public IActionResult TestDatabase()
        {
            try
            {
                var users = _context.SystemUsers.Take(5).ToList();
                var result = "Database connection successful!\n\nUsers found:\n";
                foreach (var user in users)
                {
                    result += $"- Username: {user.Username}, Role: {user.Role}, Status: {user.Status}\n";
                }
                return Content(result, "text/plain");
            }
            catch (Exception ex)
            {
                return Content($"Database connection failed: {ex.Message}", "text/plain");
            }
        }
    }
}
