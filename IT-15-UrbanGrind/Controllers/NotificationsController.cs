using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace IT_15_UrbanGrind.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NotificationsController(ApplicationDbContext context)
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

        public IActionResult Index()
        {
            var check = CheckAccess("Admin", "Manager", "Employee");
            if (check != null) return check;

            var currentUserId = HttpContext.Session.GetInt32("UserID");
            var currentRole = HttpContext.Session.GetString("Role");

            var notifications = _context.Notifications
                .Include(n => n.Sender)
                .Include(n => n.Recipient)
                .Include(n => n.Branch)
                .Where(n => n.IsActive == true)
                .OrderByDescending(n => n.CreatedAt)
                .ToList();

            if (currentRole != "SuperAdmin" && currentRole != "Admin")
            {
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
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var senderId = HttpContext.Session.GetInt32("UserID");
            var senderRole = HttpContext.Session.GetString("Role");

            try
            {
                var query = _context.SystemUsers.Include(u => u.Employee).AsQueryable();

                if (targetRole == "Managers Only")
                    query = query.Where(u => u.Role == "Manager" || u.Role == "Mgr");
                else if (targetRole == "All Employees")
                    query = query.Where(u => u.Role == "Employee" || u.Role == "Staff" || u.Role == "Emp");
                else if (targetRole == "All")
                    query = query.Where(u => u.Role == "Manager" || u.Role == "Mgr" || u.Role == "Employee" || u.Role == "Staff" || u.Role == "Emp");

                if (senderRole == "Manager")
                {
                    query = query.Where(u => u.Role == "Employee" || u.Role == "Staff" || u.Role == "Emp");
                }

                if (targetBranches != null && targetBranches.Any())
                {
                    query = query.Where(u => u.Employee != null && u.Employee.Branch.HasValue && targetBranches.Contains(u.Employee.Branch.Value));
                }

                var recipients = query.ToList();

                if (!recipients.Any())
                {
                    TempData["Error"] = "No matching recipients found.";
                    return RedirectToAction("Index");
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
                        BranchID = recipient.Employee?.Branch,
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

            return RedirectToAction("Index");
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

            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult GetUnreadNotifications()
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue) return Json(new { count = 0, items = new List<object>() });

            var unread = _context.Notifications
                .Where(n => n.UserID == userId && n.Status == "Unread" && n.IsActive == true)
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
    }
}
