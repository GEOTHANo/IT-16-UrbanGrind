using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace IT_15_UrbanGrind.Controllers
{
    [Authorize]
    public class EmployeeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IT_15_UrbanGrind.Services.IQrCodeService _qrCodeService;
        private readonly IWebHostEnvironment _env;

        public EmployeeController(ApplicationDbContext context, IT_15_UrbanGrind.Services.IQrCodeService qrCodeService, IWebHostEnvironment env)
        {
            _context = context;
            _qrCodeService = qrCodeService;
            _env = env;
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

        public IActionResult Index(string? searchTerm, int? branchFilter, string? statusFilter)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var userRole = HttpContext.Session.GetString("Role");
            var userId = HttpContext.Session.GetInt32("UserID");
            var userBranchId = HttpContext.Session.GetInt32("BranchID");

            var query = _context.Employees.Include(e => e.BranchNavigation).AsQueryable();

            // Role-based filtering
            if (userRole == "Manager")
            {
                var managedBranch = _context.Branches.FirstOrDefault(b => b.Manager == userId);
                int? finalBranchId = managedBranch?.BranchID ?? userBranchId;
                
                if (finalBranchId.HasValue)
                {
                    query = query.Where(e => e.Branch == finalBranchId.Value);
                    userBranchId = finalBranchId; // Update local variable for later use in logic
                }
            }

            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = searchTerm.ToLower();
                query = query.Where(e =>
                    e.FirstName.ToLower().Contains(searchTerm) ||
                    e.LastName.ToLower().Contains(searchTerm) ||
                    e.Email.ToLower().Contains(searchTerm) ||
                    (e.Position != null && e.Position.ToLower().Contains(searchTerm)));
            }

            if (branchFilter.HasValue && branchFilter.Value > 0)
            {
                // If Manager tries to filter for another branch, they shouldn't see anything or it should be overridden
                if (userRole == "Admin" || userRole == "SuperAdmin" || (userRole == "Manager" && branchFilter.Value == userBranchId))
                {
                    query = query.Where(e => e.Branch == branchFilter.Value);
                }
                else if (userRole == "Manager" && branchFilter.Value != userBranchId)
                {
                    // Manager can only see their branch
                    query = query.Where(e => false); 
                }
            }

            if (string.IsNullOrEmpty(statusFilter) || statusFilter == "Active")
            {
                query = query.Where(e => e.Status == "Active");
            }
            else if (statusFilter == "Inactive")
            {
                query = query.Where(e => e.Status == "Inactive");
            }

            var employees = query.OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ToList();

            ViewBag.SearchTerm = searchTerm;
            ViewBag.BranchFilter = branchFilter;
            ViewBag.StatusFilter = statusFilter;
            
            // Only admins should see all branches in the filter dropdown
            if (userRole == "Manager")
            {
                ViewBag.Branches = _context.Branches.Where(b => b.Status == "Active" && b.BranchID == userBranchId).ToList();
            }
            else
            {
                ViewBag.Branches = _context.Branches.Where(b => b.Status == "Active").ToList();
            }

            return View("~/Views/HR/Employee.cshtml", employees);
        }

        [HttpPost]
        public IActionResult CreateEmployee(Employee employee)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            if (ModelState.IsValid)
            {
                
                if (employee.BirthDate.HasValue)
                {
                    var today = DateTime.Today;
                    var minBirthDate = today.AddYears(-18);
                    if (employee.BirthDate.Value > minBirthDate)
                    {
                        TempData["Error"] = "Employee must be at least 18 years old.";
                        return RedirectToAction("Index");
                    }
                }

                
                if (employee.HireDate.HasValue && employee.HireDate.Value > DateTime.Now)
                {
                    TempData["Error"] = "Hire date cannot be in the future.";
                    return RedirectToAction("Index");
                }

                employee.Status = "Active";
                _context.Employees.Add(employee);
                _context.SaveChanges();

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Add Employee",
                        Details = $"Added new employee: {employee.FirstName} {employee.LastName}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "Employee added successfully!";
            }
            else
            {
                var errors = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["Error"] = "Failed to add employee. " + errors;
            }

            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult GetEmployee(int id)
        {
            var employee = _context.Employees.Find(id);
            if (employee == null)
            {
                return NotFound();
            }
            return Json(employee);
        }

        [HttpPost]
        public IActionResult UpdateEmployee(Employee employee)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var existingEmployee = _context.Employees.Find(employee.EmployeeID);
            if (existingEmployee == null)
            {
                TempData["Error"] = "Employee not found.";
                return RedirectToAction("Index");
            }

            
            if (employee.BirthDate.HasValue)
            {
                var today = DateTime.Today;
                var minBirthDate = today.AddYears(-18);
                if (employee.BirthDate.Value > minBirthDate)
                {
                    TempData["Error"] = "Employee must be at least 18 years old.";
                    return RedirectToAction("Index");
                }
            }

            
            if (employee.HireDate.HasValue && employee.HireDate.Value > DateTime.Now)
            {
                TempData["Error"] = "Hire date cannot be in the future.";
                return RedirectToAction("Index");
            }

            existingEmployee.FirstName = employee.FirstName;
            existingEmployee.LastName = employee.LastName;
            existingEmployee.MiddleName = employee.MiddleName;
            existingEmployee.Email = employee.Email;
            existingEmployee.ContactNumber = employee.ContactNumber;
            existingEmployee.Address = employee.Address;
            existingEmployee.BirthDate = employee.BirthDate;
            existingEmployee.BaseSalary = employee.BaseSalary;
            existingEmployee.Position = employee.Position;
            existingEmployee.Branch = employee.Branch;
            existingEmployee.HireDate = employee.HireDate;

            _context.SaveChanges();

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            if (currentUserId.HasValue)
            {
                _context.UserLogs.Add(new UserLog
                {
                    UserID = currentUserId.Value,
                    Action = "Update Employee",
                    Details = $"Updated employee ID: {existingEmployee.EmployeeID}",
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });
                _context.SaveChanges();
            }

            TempData["Success"] = "Employee updated successfully!";

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ArchiveEmployee(int id)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var employee = _context.Employees.Find(id);
            if (employee == null)
            {
                TempData["Error"] = "Employee not found.";
                return RedirectToAction("Index");
            }

            employee.Status = "Inactive";

            var connectedUser = _context.SystemUsers.FirstOrDefault(u => u.EmployeeID == id);
            if (connectedUser != null)
            {
                connectedUser.Status = "Inactive";
                connectedUser.UpdatedAt = DateTime.Now;
                _context.SystemUsers.Update(connectedUser);
            }

            _context.SaveChanges();

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            if (currentUserId.HasValue)
            {
                _context.UserLogs.Add(new UserLog
                {
                    UserID = currentUserId.Value,
                    Action = "Archive Employee",
                    Details = $"Archived employee ID: {employee.EmployeeID}",
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });
                _context.SaveChanges();
            }

            TempData["Success"] = "Employee and connected user account archived successfully!";

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult RestoreEmployee(int id)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var employee = _context.Employees.Find(id);
            if (employee == null)
            {
                TempData["Error"] = "Employee not found.";
                return RedirectToAction("Index");
            }

            employee.Status = "Active";

            var connectedUser = _context.SystemUsers.FirstOrDefault(u => u.EmployeeID == id);
            if (connectedUser != null)
            {
                connectedUser.Status = "Active";
                connectedUser.UpdatedAt = DateTime.Now;
                _context.SystemUsers.Update(connectedUser);
            }

            _context.SaveChanges();

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            if (currentUserId.HasValue)
            {
                _context.UserLogs.Add(new UserLog
                {
                    UserID = currentUserId.Value,
                    Action = "Restore Employee",
                    Details = $"Restored employee ID: {employee.EmployeeID}",
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });
                _context.SaveChanges();
            }

            TempData["Success"] = "Employee and connected user account restored successfully!";

            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> GetMyQrCode()
        {
            try 
            {
                var employeeId = HttpContext.Session.GetInt32("EmployeeID_Int");
                if (!employeeId.HasValue) 
                {
                    // Fallback to string if Int not set yet (before logout)
                    var empIdStr = HttpContext.Session.GetString("EmployeeID");
                    if (int.TryParse(empIdStr, out var id)) employeeId = id;
                }
                
                if (!employeeId.HasValue) return Json(new { success = false, message = "Employee ID not found in session. Please logout and login again." });

                var employee = await _context.Employees.FindAsync(employeeId.Value);
                if (employee == null) return Json(new { success = false, message = $"Employee with ID {employeeId.Value} not found." });

                if (string.IsNullOrEmpty(employee.QRCodePath))
                {
                    try 
                    {
                        employee.QRCodePath = await _qrCodeService.GenerateAndSaveQrCodeAsync(employeeId.Value);
                        employee.QRCodeGeneratedDate = DateTime.Now;
                        await _context.SaveChangesAsync();
                    }
                    catch (Exception ex)
                    {
                        return Json(new { success = false, message = $"QR Generation failed: {ex.Message}" });
                    }
                }

                var qrBase64 = await _qrCodeService.GetQrCodeBase64Async(employeeId.Value);
                if (string.IsNullOrEmpty(qrBase64)) return Json(new { success = false, message = "Failed to retrieve QR code as Base64 image." });

                return Json(new { success = true, qrCode = qrBase64, employeeId = employee.EmployeeID, name = employee.FullName });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Server error: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> GenerateBranch2QrCodes()
        {
            var check = CheckAccess("Admin", "SuperAdmin");
            if (check != null) return check;

            try 
            {
                var employees = await _context.Employees
                    .Where(e => e.Branch == 2 && e.EmployeeID >= 65 && e.EmployeeID <= 89)
                    .ToListAsync();

                int successCount = 0;
                foreach (var emp in employees)
                {
                    try
                    {
                        emp.QRCodePath = await _qrCodeService.GenerateAndSaveQrCodeAsync(emp.EmployeeID);
                        emp.QRCodeGeneratedDate = DateTime.Now;
                        successCount++;
                    }
                    catch (Exception) { /* Skip failures for bulk */ }
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = $"Generated {successCount} QR codes for Branch 2 employees";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Bulk generation failed: " + ex.Message;
            }
            
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> DownloadQrCode(int employeeId)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            var currentEmpId = HttpContext.Session.GetInt32("EmployeeID_Int");
            if (!currentEmpId.HasValue) 
            {
                var idStr = HttpContext.Session.GetString("EmployeeID");
                if (int.TryParse(idStr, out var id)) currentEmpId = id;
            }
            var role = HttpContext.Session.GetString("Role");

            // Allow if it's the own employee or an admin
            if (currentEmpId != employeeId && role != "Admin" && role != "SuperAdmin" && role != "Manager")
            {
                return Forbid();
            }

            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null || string.IsNullOrEmpty(employee.QRCodePath)) return NotFound();

            var filePath = Path.Combine(_env.WebRootPath, employee.QRCodePath.TrimStart('/'));
            if (!System.IO.File.Exists(filePath)) 
            {
                // Try regenerating if file missing
                employee.QRCodePath = await _qrCodeService.GenerateAndSaveQrCodeAsync(employeeId);
                await _context.SaveChangesAsync();
                filePath = Path.Combine(_env.WebRootPath, employee.QRCodePath.TrimStart('/'));
            }

            var bytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(bytes, "image/png", $"Employee_{employeeId}_QR.png");
        }
    }
}
