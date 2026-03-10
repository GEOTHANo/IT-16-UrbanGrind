using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using IT_15_UrbanGrind.Services;
using Microsoft.EntityFrameworkCore;

namespace IT_15_UrbanGrind.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public AccountController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public IActionResult Login()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var role = HttpContext.Session.GetString("Role");
                if (!string.IsNullOrEmpty(role))
                {
                    if (role == "Employee" || role == "Staff" || role == "Emp")
                        return RedirectToAction("EmployeeDashboard", "Dashboard");
                    return RedirectToAction("Dashboard", "Dashboard");
                }
            }
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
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
                        await SignInUser("SuperAdmin", "SuperAdmin", null);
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
                await SignInUser(user.Username, displayRole, user.EmployeeID);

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

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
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

        private async Task SignInUser(string username, string role, int? employeeId)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, role)
            };

            var user = _context.SystemUsers.FirstOrDefault(u => u.Username.ToLower() == username.ToLower());
            if (user != null)
            {
                claims.Add(new Claim("UserID", user.UserID.ToString()));
                HttpContext.Session.SetInt32("UserID", user.UserID);
            }

            HttpContext.Session.SetString("Username", username);
            HttpContext.Session.SetString("Role", role);

            if (employeeId.HasValue)
            {
                var employee = _context.Employees.Find(employeeId.Value);
                if (employee != null)
                {
                    claims.Add(new Claim("EmployeeID", employee.EmployeeID.ToString()));
                    claims.Add(new Claim("FullName", $"{employee.FirstName} {employee.LastName}"));
                    
                    HttpContext.Session.SetString("EmployeeID", employee.EmployeeID.ToString());
                    HttpContext.Session.SetInt32("EmployeeID_Int", employee.EmployeeID);
                    HttpContext.Session.SetString("FullName", $"{employee.FirstName} {employee.LastName}");
                    HttpContext.Session.SetString("FirstName", employee.FirstName ?? "");
                    HttpContext.Session.SetString("Position", employee.Position ?? role);
                    HttpContext.Session.SetString("Email", employee.Email ?? "");
                    HttpContext.Session.SetString("ContactNumber", employee.ContactNumber ?? "N/A");
                    HttpContext.Session.SetString("Address", employee.Address ?? "N/A");
                    
                    int? finalBranchId = employee.Branch;

                    // If Manager, check if they are explicitly assigned to a branch in the Branch table
                    if (role == "Manager" && user != null)
                    {
                        var managedBranch = _context.Branches.FirstOrDefault(b => b.Manager == user.UserID);
                        if (managedBranch != null)
                        {
                            finalBranchId = managedBranch.BranchID;
                        }
                    }

                    if (finalBranchId.HasValue)
                    {
                        HttpContext.Session.SetInt32("BranchID", finalBranchId.Value);
                        claims.Add(new Claim("BranchID", finalBranchId.Value.ToString()));
                    }
                }
            }
            else
            {
                HttpContext.Session.SetString("FullName", username);
                HttpContext.Session.SetString("Position", role);
                claims.Add(new Claim("FullName", username));
            }

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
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

        [HttpPost]
        public IActionResult CheckUsername(string username)
        {
            if (string.IsNullOrEmpty(username)) return Json(new { success = false, message = "Username is required." });

            var user = _context.SystemUsers.Include(u => u.Employee).FirstOrDefault(u => u.Username.ToLower() == username.ToLower());
            if (user == null || user.EmployeeID == null)
            {
                return Json(new { success = false, message = "Username not found in our system." });
            }

            return Json(new { success = true });
        }

        [HttpPost]
        public IActionResult VerifyAnswers(string username, string q1, string q2, string q3, string q4, string q5)
        {
            var user = _context.SystemUsers.Include(u => u.Employee).FirstOrDefault(u => u.Username.ToLower() == username.ToLower());
            if (user == null || user.Employee == null) return Json(new { success = false, message = "User not found." });

            var emp = user.Employee;
            int correctCount = 0;

            // Q1: First Name
            if (string.Equals(emp.FirstName?.Trim(), q1?.Trim(), StringComparison.OrdinalIgnoreCase)) correctCount++;
            // Q2: Last Name
            if (string.Equals(emp.LastName?.Trim(), q2?.Trim(), StringComparison.OrdinalIgnoreCase)) correctCount++;
            // Q3: Date of Birth
            if (emp.BirthDate.HasValue)
            {
                var inputDate = q3?.Trim() ?? "";
                var empDate = emp.BirthDate.Value;
                if (TryParseFlexibleDate(inputDate, empDate)) correctCount++;
            }
            // Q4: Email Address
            if (string.Equals(emp.Email?.Trim(), q4?.Trim(), StringComparison.OrdinalIgnoreCase)) correctCount++;
            // Q5: Birth Year
            if (emp.BirthDate.HasValue && string.Equals(emp.BirthDate.Value.Year.ToString(), q5?.Trim())) correctCount++;

            if (correctCount >= 4)
            {
                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Verification failed. Please check your answers or contact admin." });
        }

        private bool TryParseFlexibleDate(string input, DateTime target)
        {
            // Accept MM/DD/YYYY, MM-DD-YYYY
            string[] formats = { "MM/dd/yyyy", "MM-dd-yyyy", "yyyy-MM-dd", "M/d/yyyy", "M-d-yyyy" };
            if (DateTime.TryParseExact(input, formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var date))
            {
                return date.Date == target.Date;
            }
            // Fallback to general parsing
            if (DateTime.TryParse(input, out var date2))
            {
                return date2.Date == target.Date;
            }
            return false;
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(string username, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword) return Json(new { success = false, message = "New password and confirm password do not match." });
            
            // Basic strength check
            if (newPassword.Length < 8 || !newPassword.Any(char.IsDigit) || !newPassword.Any(c => !char.IsLetterOrDigit(c)))
            {
                 return Json(new { success = false, message = "Password must be at least 8 characters with 1 number and 1 special character." });
            }

            var user = _context.SystemUsers.Include(u => u.Employee).FirstOrDefault(u => u.Username.ToLower() == username.ToLower());
            if (user == null) return Json(new { success = false, message = "User not found." });

            var passwordHasher = new PasswordHasher<SystemUser>();
            user.Password = passwordHasher.HashPassword(user, newPassword);
            user.UpdatedAt = DateTime.Now;

            try
            {
                _context.SaveChanges();

                if (user.Employee != null && !string.IsNullOrEmpty(user.Employee.Email))
                {
                    await _emailService.SendPasswordResetConfirmation(user.Employee.Email, user.Employee.FirstName ?? "Employee");
                }

                return Json(new { success = true, message = "Password reset successful!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error updating password: " + ex.Message });
            }
        }
    }
}
