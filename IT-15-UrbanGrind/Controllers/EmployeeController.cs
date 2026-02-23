using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IT_15_UrbanGrind.Controllers
{
    public class EmployeeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EmployeeController(ApplicationDbContext context)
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

        public IActionResult Index(string? searchTerm, int? branchFilter, string? statusFilter)
        {
            
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var query = _context.Employees.Include(e => e.BranchNavigation).AsQueryable();

          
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
                query = query.Where(e => e.Branch == branchFilter.Value);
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
            ViewBag.Branches = _context.Branches.Where(b => b.Status == "Active").ToList();

            return View(employees);
        }

        [HttpPost]
        public IActionResult CreateEmployee(Employee employee)
        {
            var check = CheckAccess("Admin");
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
            var check = CheckAccess("Admin");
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
            TempData["Success"] = "Employee updated successfully!";

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ArchiveEmployee(int id)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var employee = _context.Employees.Find(id);
            if (employee == null)
            {
                TempData["Error"] = "Employee not found.";
                return RedirectToAction("Index");
            }

            employee.Status = "Inactive";

            // Also archive the connected SystemUser
            var connectedUser = _context.SystemUsers.FirstOrDefault(u => u.EmployeeID == id);
            if (connectedUser != null)
            {
                connectedUser.Status = "Inactive";
                connectedUser.UpdatedAt = DateTime.Now;
                _context.SystemUsers.Update(connectedUser);
            }

            _context.SaveChanges();
            TempData["Success"] = "Employee and connected user account archived successfully!";

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult RestoreEmployee(int id)
        {
            var check = CheckAccess("Admin");
            if (check != null) return check;

            var employee = _context.Employees.Find(id);
            if (employee == null)
            {
                TempData["Error"] = "Employee not found.";
                return RedirectToAction("Index");
            }

            employee.Status = "Active";

            // Also restore the connected SystemUser
            var connectedUser = _context.SystemUsers.FirstOrDefault(u => u.EmployeeID == id);
            if (connectedUser != null)
            {
                connectedUser.Status = "Active";
                connectedUser.UpdatedAt = DateTime.Now;
                _context.SystemUsers.Update(connectedUser);
            }

            _context.SaveChanges();
            TempData["Success"] = "Employee and connected user account restored successfully!";

            return RedirectToAction("Index");
        }
    }
}
