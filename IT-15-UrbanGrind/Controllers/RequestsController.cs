using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;

namespace IT_15_UrbanGrind.Controllers
{
    [Authorize]
    public class RequestsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RequestsController(ApplicationDbContext context)
        {
            _context = context;
        }

        private IActionResult? CheckAccess(params string[] allowedRoles)
        {
            var role = HttpContext.Session.GetString("Role");
            if (string.IsNullOrEmpty(role)) return RedirectToAction("Login", "Account");
            if (role == "SuperAdmin") return null;
            if (allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase))) return null;
            
            return role == "Employee" ? RedirectToAction("EmployeeDashboard", "Dashboard") : RedirectToAction("Dashboard", "Dashboard");
        }

        public IActionResult Index(string? searchTerm, string? roleFilter, int? branchFilter, string? statusFilter)
        {
            var check = CheckAccess("Admin", "Manager", "Employee");
            if (check != null) return check;

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            var currentRole = HttpContext.Session.GetString("Role");
            var currentBranch = HttpContext.Session.GetInt32("BranchID");

            var query = _context.Requests
                .Include(r => r.User)
                .ThenInclude(u => u.Employee)
                .ThenInclude(e => e.BranchNavigation)
                .AsQueryable();

            if (currentRole == "Manager")
            {
                query = query.Where(r => r.UserID == currentUserId || 
                                        (r.User.Employee != null && r.User.Employee.Branch == currentBranch && 
                                         (r.User.Role == "Employee" || r.User.Role == "Staff" || r.User.Role == "Emp")));
                
                if (!string.IsNullOrEmpty(searchTerm))
                {
                    query = query.Where(r => r.User.Username.Contains(searchTerm) || 
                                           (r.User.Employee != null && (r.User.Employee.FirstName.Contains(searchTerm) || r.User.Employee.LastName.Contains(searchTerm))));
                }
            }
            else if (currentRole == "Employee")
            {
                query = query.Where(r => r.UserID == currentUserId);
            }
            else // Admin/SuperAdmin
            {
                if (!string.IsNullOrEmpty(searchTerm))
                {
                    query = query.Where(r => r.User.Username.Contains(searchTerm) || 
                                           (r.User.Employee != null && (r.User.Employee.FirstName.Contains(searchTerm) || r.User.Employee.LastName.Contains(searchTerm))));
                }
                if (!string.IsNullOrEmpty(roleFilter) && roleFilter != "All")
                {
                    if (roleFilter == "Manager") query = query.Where(u => u.User.Role == "Manager" || u.User.Role == "Mgr");
                    else if (roleFilter == "Employee") query = query.Where(u => u.User.Role == "Employee" || u.User.Role == "Staff" || u.User.Role == "Emp");
                    else if (roleFilter == "Admin") query = query.Where(u => u.User.Role == "Admin");
                }
                if (branchFilter.HasValue && branchFilter > 0)
                {
                    query = query.Where(r => r.User.Employee != null && r.User.Employee.Branch == branchFilter);
                }
            }

            if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "All")
            {
                query = query.Where(r => r.Status == statusFilter);
            }

            var requests = query.OrderByDescending(r => r.CreatedAt).ToList();

            ViewBag.Branches = _context.Branches.Where(b => b.Status == "Active").ToList();
            ViewBag.CurrentRole = currentRole;
            ViewBag.SearchTerm = searchTerm;
            ViewBag.RoleFilter = roleFilter;
            ViewBag.BranchFilter = branchFilter;
            ViewBag.StatusFilter = statusFilter;

            return View(requests);
        }

        [HttpPost]
        public async Task<IActionResult> Create(string requestType, string description, DateTime fromDate, DateTime toDate, IFormFile? attachment)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var request = new UserRequest
            {
                UserID = userId.Value,
                RequestType = requestType,
                Description = description,
                From = fromDate,
                To = toDate,
                Status = "Pending",
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            if (attachment != null && attachment.Length > 0)
            {
                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(attachment.FileName);
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads/requests", fileName);
                
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await attachment.CopyToAsync(stream);
                }
                request.Attachment = fileName;
            }

            _context.Requests.Add(request);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Request filed successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            var currentRole = HttpContext.Session.GetString("Role");
            var currentBranch = HttpContext.Session.GetInt32("BranchID");

            var request = _context.Requests
                .Include(r => r.User)
                .ThenInclude(u => u.Employee)
                .FirstOrDefault(r => r.RequestID == id);

            if (request != null)
            {
                // Manager specific restrictions
                if (currentRole == "Manager")
                {
                    if (request.UserID == currentUserId)
                    {
                        TempData["Error"] = "You cannot approve or disapprove your own request.";
                        return RedirectToAction("Index");
                    }

                    bool isEmployee = request.User?.Role == "Employee" || request.User?.Role == "Staff" || request.User?.Role == "Emp";
                    if (!isEmployee)
                    {
                        TempData["Error"] = "Managers can only approve or disapprove Employee requests.";
                        return RedirectToAction("Index");
                    }

                    if (request.User?.Employee?.Branch != currentBranch)
                    {
                        TempData["Error"] = "You can only process requests for employees in your assigned branch.";
                        return RedirectToAction("Index");
                    }
                }

                request.Status = status;
                request.ProcessedBy = currentUserId;
                request.UpdatedAt = DateTime.Now;

                _context.Requests.Update(request);

                var notification = new Notification
                {
                    UserID = request.UserID,
                    SenderID = currentUserId,
                    Type = "Alert",
                    Priority = status == "Approved" ? "Medium" : "High",
                    Title = $"Request {status}",
                    Message = $"Your {request.RequestType} request from {request.From:MMM dd} to {request.To:MMM dd} has been {status.ToLower()}.",
                    Status = "Unread",
                    CreatedAt = DateTime.Now,
                    IsActive = true
                };
                _context.Notifications.Add(notification);

                await _context.SaveChangesAsync();
                TempData["Success"] = $"Request {status.ToLower()} successfully.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, string description, DateTime fromDate, DateTime toDate)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            var request = _context.Requests.FirstOrDefault(r => r.RequestID == id && r.UserID == userId && r.Status == "Pending");

            if (request != null)
            {
                request.Description = description;
                request.From = fromDate;
                request.To = toDate;
                request.UpdatedAt = DateTime.Now;

                _context.Requests.Update(request);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Request updated successfully.";
            }

            return RedirectToAction("Index");
        }
    }
}
