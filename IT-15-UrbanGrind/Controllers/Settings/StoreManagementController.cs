using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace IT_15_UrbanGrind.Controllers.Settings
{
    [Authorize]
    [Route("Settings/[action]/{id?}")]
    public class StoreManagementController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StoreManagementController(ApplicationDbContext context)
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
                return RedirectToAction("EmployeeDashboard", "Dashboard");
            }

            return RedirectToAction("Dashboard", "Dashboard");
        }

        private int? GetSystemUserIdFromEmployeeId(int? employeeId)
        {
            if (employeeId == null || employeeId == 0) return null;
            return _context.SystemUsers.FirstOrDefault(u => u.EmployeeID == employeeId)?.UserID;
        }

        public IActionResult StoreManagement(string? searchTerm, string? statusFilter)
        {

            var check = CheckAccess("SuperAdmin", "Admin");
            if (check != null) return check;

            var query = _context.Branches
                .Include(b => b.ManagerNavigation)
                    .ThenInclude(u => u.Employee)
                .AsQueryable();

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

            var allBranches = _context.Branches.ToList();
            ViewBag.TotalStores = allBranches.Count;
            ViewBag.ActiveStores = allBranches.Count(b => b.Status == "Active");
            ViewBag.InactiveStores = allBranches.Count(b => b.Status == "Inactive");
            ViewBag.TotalEmployees = _context.Employees.Count(e => e.Status == "Active");

            ViewBag.AvailableManagers = _context.SystemUsers
                .Where(u => u.Role == "Manager" && u.EmployeeID != null && u.Status == "Active")
                .Include(u => u.Employee)
                .Select(u => u.Employee)
                .Where(e => e != null && e.Status == "Active")
                .OrderBy(e => e.LastName)
                .ToList();

            ViewBag.SearchTerm = searchTerm;
            ViewBag.StatusFilter = statusFilter;

            return View("~/Views/Settings/StoreManagement.cshtml", branches);
        }

        [HttpPost]
        public IActionResult CreateStore(Branch branch)
        {
            var check = CheckAccess("SuperAdmin", "Admin");
            if (check != null) return check;

            try
            {

                var managerUserId = GetSystemUserIdFromEmployeeId(branch.Manager);
                if (branch.Manager != null && branch.Manager != 0 && managerUserId == null)
                {
                    ModelState.AddModelError("Manager", "The selected employee does not have a system account.");
                    throw new Exception("The selected employee does not have a system account.");
                }

                branch.Manager = managerUserId;

                branch.CreatedAt = DateTime.Now;
                branch.Status = "Active";
                // Latitude and Longitude come directly from the hidden form fields (set by AJAX geocoding)
                _context.Branches.Add(branch);
                _context.SaveChanges();

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Create Store",
                        Details = $"Created new branch: {branch.BranchName}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "Store created successfully!";
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException?.Message ?? ex.Message;
                TempData["Error"] = $"Error creating store: {innerMessage}";
                System.Diagnostics.Debug.WriteLine($"Error creating store: {ex.ToString()}");
            }
            
            return RedirectToAction("StoreManagement");
        }

        [HttpGet]
        public IActionResult GetStore(int id)
        {
            try
            {
                var store = _context.Branches.Find(id);
                if (store == null) return NotFound();

                int? employeeId = null;
                if (store.Manager != null)
                {
                    employeeId = _context.SystemUsers.FirstOrDefault(u => u.UserID == store.Manager)?.EmployeeID;
                }

                return Json(new
                {
                    store.BranchID,
                    store.BranchName,
                    store.Address,
                    store.Latitude,
                    store.Longitude,
                    Manager = employeeId,
                    store.Status
                });
            }
            catch (Exception ex)
            {
                // Return the real error so we can diagnose it
                return StatusCode(500, new { error = ex.Message, inner = ex.InnerException?.Message });
            }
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
                    return RedirectToAction("StoreManagement");
                }

                var managerUserId = GetSystemUserIdFromEmployeeId(branch.Manager);
                if (branch.Manager != null && branch.Manager != 0 && managerUserId == null)
                {
                    ModelState.AddModelError("Manager", "The selected employee does not have a system account.");
                    throw new Exception("The selected employee does not have a system account.");
                }

                existingStore.Manager = managerUserId;

                existingStore.BranchName = branch.BranchName;
                existingStore.Address = branch.Address;
                existingStore.Status = branch.Status;
                existingStore.UpdatedAt = DateTime.Now;
                // Only update coordinates if the form submitted new ones
                if (branch.Latitude.HasValue) existingStore.Latitude = branch.Latitude;
                if (branch.Longitude.HasValue) existingStore.Longitude = branch.Longitude;

                _context.SaveChanges();

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Update Store",
                        Details = $"Updated branch: {existingStore.BranchName}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "Store updated successfully!";
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException?.Message ?? ex.Message;
                TempData["Error"] = $"Error updating store: {innerMessage}";
                System.Diagnostics.Debug.WriteLine($"Error updating store: {ex.ToString()}");
            }
            
            return RedirectToAction("StoreManagement");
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

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Deactivate Store",
                        Details = $"Deactivated branch ID: {store.BranchID}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "Store deactivated successfully!";
            }
            return RedirectToAction("StoreManagement");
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

                var currentUserId = HttpContext.Session.GetInt32("UserID");
                if (currentUserId.HasValue)
                {
                    _context.UserLogs.Add(new UserLog
                    {
                        UserID = currentUserId.Value,
                        Action = "Activate Store",
                        Details = $"Activated branch ID: {store.BranchID}",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    _context.SaveChanges();
                }

                TempData["Success"] = "Store activated successfully!";
            }
            return RedirectToAction("StoreManagement");
        }
    }
}
