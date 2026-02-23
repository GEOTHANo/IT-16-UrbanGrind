using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IT_15_UrbanGrind.Controllers
{
    public class StoreManagementController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StoreManagementController(ApplicationDbContext context)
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

        public IActionResult Index(string? searchTerm, string? statusFilter)
        {
            // SuperAdmin, Admin
            var check = CheckAccess("SuperAdmin", "Admin");
            if (check != null) return check;

            var query = _context.Branches.Include(b => b.ManagerNavigation).AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = searchTerm.ToLower();
                query = query.Where(b => b.BranchName.ToLower().Contains(searchTerm) || (b.Address != null && b.Address.ToLower().Contains(searchTerm)));
            }

            if (string.IsNullOrEmpty(statusFilter) || statusFilter == "Active")
            {
                query = query.Where(b => b.Status == "Active");
            }
            else if (statusFilter == "Inactive")
            {
                query = query.Where(b => b.Status == "Inactive");
            }

            var branches = query.OrderBy(b => b.BranchName).ToList();

            // Stats
            var allBranches = _context.Branches.ToList();
            ViewBag.TotalStores = allBranches.Count;
            ViewBag.ActiveStores = allBranches.Count(b => b.Status == "Active");
            ViewBag.InactiveStores = allBranches.Count(b => b.Status == "Inactive");
            ViewBag.TotalEmployees = _context.Employees.Count(e => e.Status == "Active");

            // Managers for dropdown (Only users with Role 'Manager')
            ViewBag.AvailableManagers = _context.SystemUsers
                .Where(u => u.Role == "Manager" && u.EmployeeID != null && u.Status == "Active")
                .Include(u => u.Employee)
                .Select(u => u.Employee)
                .Where(e => e != null && e.Status == "Active")
                .OrderBy(e => e.LastName)
                .ToList();

            ViewBag.SearchTerm = searchTerm;
            ViewBag.StatusFilter = statusFilter;

            return View(branches);
        }

        [HttpPost]
        public IActionResult CreateStore(Branch branch)
        {
            var check = CheckAccess("SuperAdmin", "Admin");
            if (check != null) return check;

            try
            {
                // Ensure 0 is treated as null for the Manager foreign key
                if (branch.Manager == 0) branch.Manager = null;

                branch.CreatedAt = DateTime.Now;
                branch.Status = "Active";
                
                _context.Branches.Add(branch);
                _context.SaveChanges();
                TempData["Success"] = "Store created successfully!";
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException?.Message ?? ex.Message;
                TempData["Error"] = $"Error creating store: {innerMessage}";
                System.Diagnostics.Debug.WriteLine($"Error creating store: {ex.ToString()}");
            }
            
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult GetStore(int id)
        {
            var store = _context.Branches.Find(id);
            if (store == null) return NotFound();

            return Json(new
            {
                store.BranchID,
                store.BranchName,
                store.Address,
                store.Manager,
                store.Status
            });
        }

        [HttpPost]
        public IActionResult UpdateStore(Branch branch)
        {
            var check = CheckAccess("SuperAdmin", "Admin");
            if (check != null) return check;

            try
            {
                var existingStore = _context.Branches.Find(branch.BranchID);
                if (existingStore == null)
                {
                    TempData["Error"] = "Store not found.";
                    return RedirectToAction("Index");
                }

                // Ensure 0 is treated as null for the Manager foreign key
                if (branch.Manager == 0) branch.Manager = null;

                existingStore.BranchName = branch.BranchName;
                existingStore.Address = branch.Address;
                existingStore.Manager = branch.Manager;
                existingStore.Status = branch.Status;
                existingStore.UpdatedAt = DateTime.Now;

                _context.SaveChanges();
                TempData["Success"] = "Store updated successfully!";
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException?.Message ?? ex.Message;
                TempData["Error"] = $"Error updating store: {innerMessage}";
                System.Diagnostics.Debug.WriteLine($"Error updating store: {ex.ToString()}");
            }
            
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult DeactivateStore(int id)
        {
            var check = CheckAccess("SuperAdmin", "Admin");
            if (check != null) return check;

            var store = _context.Branches.Find(id);
            if (store != null)
            {
                store.Status = "Inactive";
                store.UpdatedAt = DateTime.Now;
                _context.SaveChanges();
                TempData["Success"] = "Store deactivated successfully!";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ActivateStore(int id)
        {
            var check = CheckAccess("SuperAdmin", "Admin");
            if (check != null) return check;

            var store = _context.Branches.Find(id);
            if (store != null)
            {
                store.Status = "Active";
                store.UpdatedAt = DateTime.Now;
                _context.SaveChanges();
                TempData["Success"] = "Store activated successfully!";
            }
            return RedirectToAction("Index");
        }
    }
}
