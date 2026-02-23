using System.Linq;
using System.Diagnostics;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IT_15_UrbanGrind.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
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
            if (role != null && role.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            // Check if user has one of the allowed roles
            if (role != null && allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            // Access denied handling
            if (role != null && role.Equals("Employee", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("EmployeeDashboard", "Dashboard");
            }

            return RedirectToAction("Dashboard", "Dashboard");
        }

        // Redirect to Dashboard controller
        public IActionResult Index()
        {
            return RedirectToAction("Index", "Dashboard");
        }

        // Keep for backward compatibility, redirect to Dashboard controller
        public IActionResult Dashboard()
        {
            return RedirectToAction("Dashboard", "Dashboard");
        }

        public IActionResult EmployeeDashboard()
        {
            return RedirectToAction("EmployeeDashboard", "Dashboard");
        }

        // Redirect HR actions to HR controller
        public IActionResult Employee()
        {
            return RedirectToAction("Index", "Employee");
        }

        public IActionResult Attendance()
        {
            return RedirectToAction("Index", "Attendance");
        }

        public IActionResult Payroll()
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;
            return View();
        }

        public IActionResult Schedule()
        {
            return RedirectToAction("Index", "Schedule");
        }

        // Redirect Inventory actions to Inventory controller
        public IActionResult Supplier()
        {
            return RedirectToAction("Supplier", "Inventory");
        }

        public IActionResult InventoryItems()
        {
            return RedirectToAction("InventoryItems", "Inventory");
        }

        // Redirect to Requests controller
        public IActionResult Requests()
        {
            return RedirectToAction("Index", "Requests");
        }

        // Notifications Management
        public IActionResult Notifications()
        {
            var check = CheckAccess("Admin", "Manager", "Employee");
            if (check != null) return check;

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            var currentRole = HttpContext.Session.GetString("Role");
            var currentBranch = HttpContext.Session.GetInt32("BranchID");

            // Fetch notifications where user is either sender or recipient
            // Or if they are SuperAdmin/Admin, show all active ones? 
            // Better: Show relevant ones.
            var notifications = _context.Notifications
                .Include(n => n.Sender)
                .Include(n => n.Recipient)
                .Include(n => n.Branch)
                .Where(n => n.IsActive)
                .OrderByDescending(n => n.CreatedAt)
                .ToList();

            if (currentRole != "SuperAdmin" && currentRole != "Admin")
            {
                // Non-admins see what they sent or what was sent to them (specifically or via branch/role)
                notifications = notifications.Where(n => 
                    n.UserID == currentUserId || 
                    n.SenderID == currentUserId
                ).ToList();
            }

            ViewBag.Branches = _context.Branches.Where(b => b.Status == "Active").ToList();
            return View(notifications);
        }

        [HttpPost]
        public IActionResult CreateNotification(string type, string priority, string title, string message, string targetRole, List<int> targetBranches)
        {
            var check = CheckAccess("Admin", "Manager"); // Only Admin/Manager can send
            if (check != null) return check;

            var senderId = HttpContext.Session.GetInt32("UserID");
            var senderRole = HttpContext.Session.GetString("Role");

            try
            {
                // Find potential recipients
                var query = _context.SystemUsers.Include(u => u.Employee).AsQueryable();

                // Role Filter (Checking for aliases like Staff or Emp)
                if (targetRole == "Managers Only")
                    query = query.Where(u => u.Role == "Manager" || u.Role == "Mgr");
                else if (targetRole == "All Employees")
                    query = query.Where(u => u.Role == "Employee" || u.Role == "Staff" || u.Role == "Emp");
                else if (targetRole == "All")
                    query = query.Where(u => u.Role == "Manager" || u.Role == "Mgr" || u.Role == "Employee" || u.Role == "Staff" || u.Role == "Emp");

                // Manager Restriction: Managers can only send to Employees
                if (senderRole == "Manager")
                {
                    query = query.Where(u => u.Role == "Employee" || u.Role == "Staff" || u.Role == "Emp");
                }

                // Branch Filter
                if (targetBranches != null && targetBranches.Any())
                {
                    query = query.Where(u => u.Employee != null && u.Employee.Branch.HasValue && targetBranches.Contains(u.Employee.Branch.Value));
                }

                var recipients = query.ToList();

                if (!recipients.Any())
                {
                    TempData["Error"] = "No matching recipients found.";
                    return RedirectToAction("Notifications");
                }

                foreach (var recipient in recipients)
                {
                    var notification = new Notification
                    {
                        UserID = recipient.UserID,
                        SenderID = senderId,
                        Type = type.Replace("🔔", "").Replace("📢", "").Replace("⏰", "").Trim(),
                        Priority = priority,
                        Title = title,
                        Message = message,
                        Status = "Unread",
                        BranchID = recipient.Employee?.Branch, // Link to recipient's branch
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now,
                        IsActive = true
                    };
                    _context.Notifications.Add(notification);
                }

                _context.SaveChanges();
                TempData["Success"] = $"Notification sent to {recipients.Count} recipients.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error sending notification: " + ex.Message;
            }

            return RedirectToAction("Notifications");
        }

        [HttpPost]
        public IActionResult ArchiveNotification(int id)
        {
            var check = CheckAccess("Admin", "Manager", "Employee");
            if (check != null) return check;

            try
            {
                var notification = _context.Notifications.Find(id);
                if (notification != null)
                {
                    notification.IsActive = false;
                    _context.Notifications.Update(notification);
                    _context.SaveChanges();
                    TempData["Success"] = "Notification archived.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error archiving: " + ex.Message;
            }

            return RedirectToAction("Notifications");
        }

        [HttpGet]
        public IActionResult GetUnreadNotifications()
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue) return Json(new { count = 0, items = new List<object>() });

            var unread = _context.Notifications
                .Where(n => n.UserID == userId && n.Status == "Unread" && n.IsActive)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new {
                    id = n.NotificationID,
                    title = n.Title,
                    type = n.Type,
                    time = n.CreatedAt.ToString("MMM dd, HH:mm"),
                    message = n.Message
                })
                .ToList();

            return Json(new { count = unread.Count, items = unread });
        }

        [HttpPost]
        public IActionResult MarkAsRead(int id)
        {
            try
            {
                var notification = _context.Notifications.Find(id);
                if (notification != null)
                {
                    notification.Status = "Read";
                    _context.Notifications.Update(notification);
                    _context.SaveChanges();
                    return Json(new { success = true });
                }
            }
            catch { }
            return Json(new { success = false });
        }

        // Redirect Settings actions to Settings controller
        public IActionResult UserManagement(string? searchTerm, string? roleFilter, string? statusFilter)
        {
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

            var users = query.OrderBy(u => u.Username).ToList();

            // Get IDs of employees who already have a user account
            var employeesWithAccounts = _context.SystemUsers
                .Where(u => u.EmployeeID != null)
                .Select(u => u.EmployeeID.Value)
                .Distinct()
                .ToList();

            // Fetch employees who don't have an account (removed Status filter to show all available employees)
            // Changed: Previously filtered by Status == "Active" || Status == null, which excluded employees with other statuses
            var availableEmployees = _context.Employees
                .Where(e => !employeesWithAccounts.Contains(e.EmployeeID))
                .OrderBy(e => e.LastName)
                .ThenBy(e => e.FirstName)
                .ToList();

            // Stats
            var allUsers = _context.SystemUsers.ToList();
            ViewBag.TotalUsers = allUsers.Count;
            ViewBag.ActiveUsers = allUsers.Count(u => u.Status == "Active");
            ViewBag.ManagerCount = allUsers.Count(u => u.Role == "Manager");
            ViewBag.EmployeeCount = allUsers.Count(u => u.Role == "Staff");  // Changed: database stores "Staff"

            ViewBag.SearchTerm = searchTerm;
            ViewBag.RoleFilter = roleFilter;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.AvailableEmployees = availableEmployees;
            ViewBag.Debug_TotalEmployees = _context.Employees.Count();
            ViewBag.Debug_EmployeesWithAccounts = employeesWithAccounts.Count;
            ViewBag.Debug_AvailableCount = availableEmployees.Count;

            return View(users);
        }

        [HttpPost]
        public IActionResult CreateUser(SystemUser user)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            try
            {
                // Debug: Log the received role value
                System.Diagnostics.Debug.WriteLine($"Received role value: '{user.Role}'");

                // Validate required fields
                if (string.IsNullOrWhiteSpace(user.Username))
                {
                    TempData["Error"] = "Username is required.";
                    return RedirectToAction("UserManagement");
                }

                if (string.IsNullOrWhiteSpace(user.Password))
                {
                    TempData["Error"] = "Password is required.";
                    return RedirectToAction("UserManagement");
                }

                if (string.IsNullOrWhiteSpace(user.Role))
                {
                    TempData["Error"] = "Role is required.";
                    return RedirectToAction("UserManagement");
                }

                // Validate that Employee is selected
                if (user.EmployeeID == null || user.EmployeeID == 0)
                {
                    TempData["Error"] = "Employee selection is required.";
                    return RedirectToAction("UserManagement");
                }

                // Validate that the employee exists
                var employee = _context.Employees.Find(user.EmployeeID);
                if (employee == null)
                {
                    TempData["Error"] = "Selected employee does not exist.";
                    return RedirectToAction("UserManagement");
                }

                // Map display roles to database roles (constraint allows: 'Staff', 'Manager', 'Admin', 'SuperAdmin')
                var roleMapping = new Dictionary<string, string>
                {
                    { "SuperAdmin", "SuperAdmin" },
                    { "Admin", "Admin" },
                    { "Manager", "Manager" },
                    { "Employee", "Staff" },  // Display "Employee" but store as "Staff"
                    { "Staff", "Staff" },
                    // Legacy support for old values
                    { "Super", "SuperAdmin" },
                    { "Mgr", "Manager" },
                    { "Emp", "Staff" }
                };

                if (roleMapping.ContainsKey(user.Role))
                {
                    user.Role = roleMapping[user.Role];
                }

                // Check if username already exists
                if (_context.SystemUsers.Any(u => u.Username.ToLower() == user.Username.ToLower()))
                {
                    TempData["Error"] = "Username already exists.";
                    return RedirectToAction("UserManagement");
                }

                // Validate role values (constraint allows: 'Staff', 'Manager', 'Admin', 'SuperAdmin')
                var validRoles = new[] { "SuperAdmin", "Admin", "Manager", "Staff" };
                if (!validRoles.Contains(user.Role))
                {
                    TempData["Error"] = $"Invalid role selected. Received: '{user.Role}'. Valid roles: SuperAdmin, Admin, Manager, Staff";
                    return RedirectToAction("UserManagement");
                }

                // Hash the password
                var passwordHasher = new Microsoft.AspNetCore.Identity.PasswordHasher<SystemUser>();
                user.Password = passwordHasher.HashPassword(user, user.Password);

                // Set required fields with proper values
                user.Status = employee.Status ?? "Active"; // Inherit status from employee
                user.CreatedAt = DateTime.Now;
                user.UpdatedAt = DateTime.Now;

                // EmployeeID is already set from the form selection

                _context.SystemUsers.Add(user);
                _context.SaveChanges();
                TempData["Success"] = "User created successfully!";
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
            {
                // Handle database constraint violations
                var innerException = ex.InnerException;
                var fullError = $"{ex.Message}\n{innerException?.Message}";
                System.Diagnostics.Debug.WriteLine($"DbUpdateException: {fullError}");

                if (fullError.Contains("CHECK constraint"))
                {
                    TempData["Error"] = $"CHECK constraint violation. This might be due to invalid data combinations. Details: {innerException?.Message}";
                }
                else if (fullError.Contains("UNIQUE"))
                {
                    TempData["Error"] = "Username already exists or duplicate data detected.";
                }
                else if (fullError.Contains("FOREIGN KEY"))
                {
                    TempData["Error"] = "Invalid employee reference. Please ensure the selected employee exists.";
                }
                else
                {
                    TempData["Error"] = $"Database error: {innerException?.Message ?? ex.Message}";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Exception: {ex.ToString()}");
                TempData["Error"] = $"An unexpected error occurred: {ex.Message}";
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
                // Debug: Log the received role value
                System.Diagnostics.Debug.WriteLine($"Update User - Received role value: '{user.Role}'");

                var existingUser = _context.SystemUsers.Find(user.UserID);
                if (existingUser == null)
                {
                    TempData["Error"] = "User not found.";
                    return RedirectToAction("UserManagement");
                }

                // Validate required fields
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

                // Map display roles to database roles (constraint allows: 'Staff', 'Manager', 'Admin', 'SuperAdmin')
                var roleMapping = new Dictionary<string, string>
                {
                    { "SuperAdmin", "SuperAdmin" },
                    { "Admin", "Admin" },
                    { "Manager", "Manager" },
                    { "Employee", "Staff" },  // Display "Employee" but store as "Staff"
                    { "Staff", "Staff" },
                    // Legacy support for old values
                    { "Super", "SuperAdmin" },
                    { "Mgr", "Manager" },
                    { "Emp", "Staff" }
                };

                if (roleMapping.ContainsKey(user.Role))
                {
                    user.Role = roleMapping[user.Role];
                }

                // Check if username already exists (excluding current user)
                if (_context.SystemUsers.Any(u => u.Username.ToLower() == user.Username.ToLower() && u.UserID != user.UserID))
                {
                    TempData["Error"] = "Username already exists.";
                    return RedirectToAction("UserManagement");
                }

                // Validate role values (constraint allows: 'Staff', 'Manager', 'Admin', 'SuperAdmin')
                var validRoles = new[] { "SuperAdmin", "Admin", "Manager", "Staff" };
                if (!validRoles.Contains(user.Role))
                {
                    TempData["Error"] = $"Invalid role selected. Received: '{user.Role}'. Valid roles: SuperAdmin, Admin, Manager, Staff";
                    return RedirectToAction("UserManagement");
                }

                existingUser.Username = user.Username;
                existingUser.Role = user.Role;
                existingUser.UpdatedAt = DateTime.Now;

                // Handle EmployeeID - required field, cannot be null
                if (user.EmployeeID == null || user.EmployeeID == 0)
                {
                    TempData["Error"] = "Employee selection is required.";
                    return RedirectToAction("UserManagement");
                }

                // Validate that the employee exists
                var employeeExists = _context.Employees.Any(e => e.EmployeeID == user.EmployeeID.Value);
                if (!employeeExists)
                {
                    TempData["Error"] = "Selected employee does not exist.";
                    return RedirectToAction("UserManagement");
                }

                existingUser.EmployeeID = user.EmployeeID;

                // Sync status with employee
                var currentEmployee = _context.Employees.Find(user.EmployeeID);
                if (currentEmployee != null && currentEmployee.Status == "Inactive")
                {
                    existingUser.Status = "Inactive";
                }

                // Only update password if provided
                if (!string.IsNullOrEmpty(user.Password))
                {
                    var passwordHasher = new Microsoft.AspNetCore.Identity.PasswordHasher<SystemUser>();
                    existingUser.Password = passwordHasher.HashPassword(existingUser, user.Password);
                }

                _context.SaveChanges();
                TempData["Success"] = "User updated successfully!";
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
            {
                var innerException = ex.InnerException;
                var fullError = $"{ex.Message}\n{innerException?.Message}";
                System.Diagnostics.Debug.WriteLine($"DbUpdateException in UpdateUser: {fullError}");

                if (fullError.Contains("CHECK constraint"))
                {
                    TempData["Error"] = $"CHECK constraint violation. This might be due to invalid data combinations. Details: {innerException?.Message}";
                }
                else if (fullError.Contains("UNIQUE"))
                {
                    TempData["Error"] = "Username already exists or duplicate data detected.";
                }
                else if (fullError.Contains("FOREIGN KEY"))
                {
                    TempData["Error"] = "Invalid employee reference. Please ensure the selected employee exists.";
                }
                else
                {
                    TempData["Error"] = $"Database error: {innerException?.Message ?? ex.Message}";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Exception in UpdateUser: {ex.ToString()}");
                TempData["Error"] = $"An unexpected error occurred: {ex.Message}";
            }

            return RedirectToAction("UserManagement");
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
                return RedirectToAction("UserManagement");
            }

            user.Status = "Inactive";
            user.UpdatedAt = DateTime.Now;
            _context.SaveChanges();
            TempData["Success"] = "User deactivated successfully!";

            return RedirectToAction("UserManagement");
        }

        [HttpPost]
        public IActionResult ActivateUser(int id)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var user = _context.SystemUsers.Include(u => u.Employee).FirstOrDefault(u => u.UserID == id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction("UserManagement");
            }

            if (user.Employee != null && user.Employee.Status == "Inactive")
            {
                TempData["Error"] = "Cannot activate user because the connected employee is currently Inactive.";
                return RedirectToAction("UserManagement");
            }

            user.Status = "Active";
            user.UpdatedAt = DateTime.Now;
            _context.SaveChanges();
            TempData["Success"] = "User activated successfully!";

            return RedirectToAction("UserManagement");
        }

        public IActionResult StoreManagement()
        {
            return RedirectToAction("Index", "StoreManagement");
        }

        public IActionResult UserLogs()
        {
            return RedirectToAction("Index", "UserLogs");
        }

        public IActionResult SalesManagement(string? searchTerm, DateTime? startDate, DateTime? endDate)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            ViewBag.SearchTerm = searchTerm;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            var query = _context.Sales.Include(s => s.Branch).AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(s => s.IncomeDetails != null && s.IncomeDetails.Contains(searchTerm));
            }

            if (startDate.HasValue)
            {
                query = query.Where(s => s.IncomeStart >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(s => s.IncomeEnd <= endDate.Value);
            }

            var sales = query.OrderByDescending(s => s.CreatedAt).ToList();
            
            // Fetch branches for the dropdown
            ViewBag.Branches = _context.Branches.Where(b => b.Status == "Active").OrderBy(b => b.BranchName).ToList();

            // Fetch taxes for the Tax Management modal
            ViewBag.Taxes = _context.Taxes.OrderByDescending(t => t.CreatedAt).ToList();

            return View(sales);
        }

        [HttpPost]
        public IActionResult CreateSale(Sales sale)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            if (string.IsNullOrWhiteSpace(sale.IncomeDetails) || sale.IncomeAmount <= 0 || sale.IncomeStart == default || sale.IncomeEnd == default)
            {
                TempData["Error"] = "All fields are required and amount must be positive.";
                return RedirectToAction("SalesManagement");
            }

            try
            {
                _context.Sales.Add(sale);
                _context.SaveChanges();
                TempData["Success"] = "Sale record added successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error adding sale: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpGet]
        public IActionResult GetSale(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return Unauthorized();

            var sale = _context.Sales.Find(id);
            if (sale == null) return NotFound();

            return Json(sale);
        }

        [HttpPost]
        public IActionResult UpdateSale(Sales sale)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            if (string.IsNullOrWhiteSpace(sale.IncomeDetails) || sale.IncomeAmount <= 0 || sale.IncomeStart == default || sale.IncomeEnd == default)
            {
                TempData["Error"] = "All fields are required and amount must be positive.";
                return RedirectToAction("SalesManagement");
            }

            try
            {
                var existingSale = _context.Sales.Find(sale.SalesID);
                if (existingSale != null)
                {
                    existingSale.IncomeDetails = sale.IncomeDetails;
                    existingSale.IncomeAmount = sale.IncomeAmount;
                    existingSale.IncomeStart = sale.IncomeStart;
                    existingSale.IncomeEnd = sale.IncomeEnd;
                    existingSale.BranchID = sale.BranchID;
                    existingSale.UpdatedAt = DateTime.Now;

                    _context.Sales.Update(existingSale);
                    _context.SaveChanges();
                    TempData["Success"] = "Sale record updated successfully!";
                }
                else
                {
                    TempData["Error"] = "Sale record not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating sale: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpPost]
        public IActionResult ArchiveSale(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            try
            {
                var sale = _context.Sales.Find(id);
                if (sale != null)
                {
                    sale.IsActive = false;
                    sale.UpdatedAt = DateTime.Now;
                    _context.Sales.Update(sale);
                    _context.SaveChanges();
                    TempData["Success"] = "Sale record archived successfully!";
                }
                else
                {
                    TempData["Error"] = "Sale record not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error archiving sale: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpPost]
        public IActionResult RestoreSale(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            try
            {
                var sale = _context.Sales.Find(id);
                if (sale != null)
                {
                    sale.IsActive = true;
                    sale.UpdatedAt = DateTime.Now;
                    _context.Sales.Update(sale);
                    _context.SaveChanges();
                    TempData["Success"] = "Sale record restored successfully!";
                }
                else
                {
                    TempData["Error"] = "Sale record not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error restoring sale: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        // --- TAX MANAGEMENT ACTIONS ---

        [HttpPost]
        public IActionResult CreateTax(Tax tax)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            if (string.IsNullOrWhiteSpace(tax.TaxName) || tax.TaxPercentage < 0)
            {
                TempData["Error"] = "Tax name is required and percentage cannot be negative.";
                return RedirectToAction("SalesManagement");
            }

            try
            {
                _context.Taxes.Add(tax);
                _context.SaveChanges();
                TempData["Success"] = "Tax added successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error adding tax: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpGet]
        public IActionResult GetTax(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return Unauthorized();

            var tax = _context.Taxes.Find(id);
            if (tax == null) return NotFound();

            return Json(tax);
        }

        [HttpPost]
        public IActionResult UpdateTax(Tax tax)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            if (string.IsNullOrWhiteSpace(tax.TaxName) || tax.TaxPercentage < 0)
            {
                TempData["Error"] = "Tax name is required and percentage cannot be negative.";
                return RedirectToAction("SalesManagement");
            }

            try
            {
                var existingTax = _context.Taxes.Find(tax.TaxID);
                if (existingTax != null)
                {
                    existingTax.TaxName = tax.TaxName;
                    existingTax.TaxPercentage = tax.TaxPercentage;
                    existingTax.TaxDescription = tax.TaxDescription;
                    existingTax.UpdatedAt = DateTime.Now;

                    _context.Taxes.Update(existingTax);
                    _context.SaveChanges();
                    TempData["Success"] = "Tax updated successfully!";
                }
                else
                {
                    TempData["Error"] = "Tax record not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating tax: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpPost]
        public IActionResult ArchiveTax(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            try
            {
                var tax = _context.Taxes.Find(id);
                if (tax != null)
                {
                    tax.IsActive = false;
                    tax.UpdatedAt = DateTime.Now;
                    _context.Taxes.Update(tax);
                    _context.SaveChanges();
                    TempData["Success"] = "Tax archived successfully!";
                }
                else
                {
                    TempData["Error"] = "Tax not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error archiving tax: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
        }

        [HttpPost]
        public IActionResult RestoreTax(int id)
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            try
            {
                var tax = _context.Taxes.Find(id);
                if (tax != null)
                {
                    tax.IsActive = true;
                    tax.UpdatedAt = DateTime.Now;
                    _context.Taxes.Update(tax);
                    _context.SaveChanges();
                    TempData["Success"] = "Tax restored successfully!";
                }
                else
                {
                    TempData["Error"] = "Tax not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error restoring tax: " + ex.Message;
            }

            return RedirectToAction("SalesManagement");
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
