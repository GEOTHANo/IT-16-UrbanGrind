using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;

namespace IT_15_UrbanGrind.Controllers
{
    [Authorize]
    public class ScheduleController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ScheduleController(ApplicationDbContext context)
        {
            _context = context;
        }

        private IActionResult? CheckAccess(params string[] allowedRoles)
        {
            var role = HttpContext.Session.GetString("Role");
            if (string.IsNullOrEmpty(role)) return RedirectToAction("Login", "Account");
            if (role == "SuperAdmin") return null;
            if (allowedRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase))) return null;
            if (role == "Employee" || role == "Staff" || role == "Emp")
                return RedirectToAction("EmployeeDashboard", "Dashboard");
            return RedirectToAction("Dashboard", "Dashboard");
        }

        public async Task<IActionResult> Index(string viewType = "Weekly")
        {
            var role = HttpContext.Session.GetString("Role");
            int userId = HttpContext.Session.GetInt32("UserID") ?? 0;

            // For Employee/Staff, redirect to Employee schedule view
            if (role == "Employee" || role == "Staff" || role == "Emp")
            {
                return await EmployeeSchedule();
            }

            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            DateTime today = DateTime.Today;
            DateTime start = today;
            DateTime end = today;

            if (viewType == "Weekly")
            {
                int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
                start = today.AddDays(-1 * diff).Date;
                end = start.AddDays(6);
            }
            else if (viewType == "Monthly")
            {
                start = new DateTime(today.Year, today.Month, 1);
                end = start.AddMonths(1).AddDays(-1);
            }
            else if (viewType == "All")
            {
                start = new DateTime(2000, 1, 1);
                end = new DateTime(2099, 12, 31);
            }
            // Default "Daily" uses today-today

            // Get current user
            var currentUser = await _context.SystemUsers
                .Include(u => u.Employee)
                .FirstOrDefaultAsync(u => u.UserID == userId);

            IQueryable<Schedule> schedulesQuery = _context.Schedules
                .Include(s => s.User)
                .ThenInclude(u => u!.Employee)
                .ThenInclude(e => e!.BranchNavigation)
                .Where(s => s.ScheduleDate >= start && s.ScheduleDate <= end && s.Status == "Active");

            // If Manager, only show schedules for their managed branch
            if (role == "Manager")
            {
                var managedBranch = await _context.Branches.FirstOrDefaultAsync(b => b.Manager == userId);
                int? managerBranch = managedBranch?.BranchID ?? currentUser?.Employee?.Branch;
                if (managerBranch.HasValue)
                {
                    schedulesQuery = schedulesQuery.Where(s => s.User.Employee.Branch == managerBranch.Value);
                }
            }

            var schedules = await schedulesQuery.OrderBy(s => s.ScheduleDate).ToListAsync();

            // Get users for dropdown
            IQueryable<SystemUser> usersQuery = _context.SystemUsers
                .Include(u => u.Employee)
                .Where(u => u.Status == "Active" && (u.Role == "Employee" || u.Role == "Staff" || u.Role == "Emp"));

            // If Manager, only show employees from their managed branch
            if (role == "Manager")
            {
                var managedBranch = await _context.Branches.FirstOrDefaultAsync(b => b.Manager == userId);
                int? managerBranch = managedBranch?.BranchID ?? currentUser?.Employee?.Branch;
                if (managerBranch.HasValue)
                {
                    usersQuery = usersQuery.Where(u => u.Employee.Branch == managerBranch.Value);
                }
            }

            var users = await usersQuery.ToListAsync();

            ViewBag.ViewType = viewType;
            ViewBag.StartDate = start;
            ViewBag.EndDate = end;
            ViewBag.Users = users;
            ViewBag.UserRole = role;
            ViewBag.ManagerBranch = (role == "Manager") 
                ? (await _context.Branches.FirstOrDefaultAsync(b => b.Manager == userId))?.BranchID ?? currentUser?.Employee?.Branch
                : currentUser?.Employee?.Branch;
            ViewBag.Branches = await _context.Branches.Where(b => b.Status == "Active").ToListAsync();

            return View("~/Views/HR/Schedule.cshtml", schedules);
        }

        public async Task<IActionResult> EmployeeSchedule()
        {
            // UserID is stored with SetInt32 — must read with GetInt32
            int userId = HttpContext.Session.GetInt32("UserID") ?? 0;

            // Fallback: try claims if session is empty
            if (userId == 0)
            {
                var userIdClaim = User.FindFirst("UserID");
                if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int claimId))
                {
                    userId = claimId;
                    HttpContext.Session.SetInt32("UserID", userId);
                }
            }

            if (userId == 0)
                return RedirectToAction("Login", "Account");

            DateTime today = DateTime.Today;
            int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
            DateTime start = today.AddDays(-1 * diff).Date;
            DateTime end = start.AddDays(6);

            // Get all schedules without filters first to debug
            var allSchedules = await _context.Schedules
                .Include(s => s.User)
                .ThenInclude(u => u.Employee)
                .ThenInclude(e => e.BranchNavigation)
                .ToListAsync();

            // Debug: Filter in memory to see what's being filtered out
            var schedulesByStatus = allSchedules.Where(s => s.Status == "Active").ToList();
            var schedulesByUserId = schedulesByStatus.Where(s => s.UserID == userId).ToList();
            var schedulesByDate = schedulesByUserId.Where(s => s.ScheduleDate >= start && s.ScheduleDate <= end).ToList();

            // Final filtered list
            var schedules = schedulesByDate.OrderBy(s => s.ScheduleDate).ToList();
            var scheduleIds = schedules.Select(s => s.ScheduleID).ToList();

            var attendances = await _context.Attendances
                .Where(a => scheduleIds.Contains(a.ScheduleID))
                .ToListAsync();

            var currentUser = await _context.SystemUsers
                .Include(u => u.Employee)
                .FirstOrDefaultAsync(u => u.UserID == userId);

            ViewBag.WeekStart = start;
            ViewBag.WeekEnd = end;
            ViewBag.UserRole = "Employee";
            ViewBag.EmployeeFullName = currentUser?.Employee?.FullName ?? currentUser?.Username;
            ViewBag.EmployeeBranch = currentUser?.Employee?.BranchNavigation?.BranchName;
            ViewBag.Attendances = attendances;

            // Debug info
            ViewBag.CurrentUserID = userId;
            ViewBag.TotalSchedulesInDB = allSchedules.Count;
            ViewBag.ActiveSchedules = schedulesByStatus.Count;
            ViewBag.UserSchedules = schedulesByUserId.Count;
            ViewBag.FilteredSchedules = schedules.Count;
            ViewBag.WeekDateRange = $"{start:yyyy-MM-dd} to {end:yyyy-MM-dd}";

            return View("~/Views/HR/MySchedule.cshtml", schedules);
        }

        [HttpPost]
        public async Task<IActionResult> Upsert(int? scheduleId, int userId, DateTime scheduleDate, string timeStart, string timeOut, string? notes)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            if (!TimeSpan.TryParse(timeStart, out TimeSpan startTimespan) || !TimeSpan.TryParse(timeOut, out TimeSpan endTimespan))
            {
                TempData["Error"] = "Invalid time format.";
                return RedirectToAction("Index");
            }

            if (endTimespan <= startTimespan)
            {
                TempData["Error"] = "Shift end time must be after the start time. Overnight shifts (starting in PM and ending in AM) are not permitted.";
                return RedirectToAction("Index");
            }

            TimeSpan duration = endTimespan - startTimespan;
            if (duration.TotalHours < 5)
            {
                TempData["Error"] = "Shift duration must be at least 5 hours.";
                return RedirectToAction("Index");
            }

            // Validation 2: Only one schedule per day
            var existingDuplicate = await _context.Schedules
                .Where(s => s.UserID == userId && s.ScheduleDate.Date == scheduleDate.Date && (s.Status == "Active" || s.Status == "Inactive"))
                .Where(s => !scheduleId.HasValue || s.ScheduleID != scheduleId.Value)
                .AnyAsync();

            if (existingDuplicate)
            {
                TempData["Error"] = $"Employee already has a schedule for {scheduleDate.ToString("MMMM dd, yyyy")}.";
                return RedirectToAction("Index");
            }

            // Validate user can assign to this employee
            var selectedUser = await _context.SystemUsers
                .Include(u => u.Employee)
                .FirstOrDefaultAsync(u => u.UserID == userId);

            if (selectedUser == null)
            {
                TempData["Error"] = "Selected employee not found.";
                return RedirectToAction("Index");
            }

            var role = HttpContext.Session.GetString("Role");
            int currentUserId = HttpContext.Session.GetInt32("UserID") ?? 0;

            var currentUser = await _context.SystemUsers
                .Include(u => u.Employee)
                .FirstOrDefaultAsync(u => u.UserID == currentUserId);

            // Manager can only assign to employees in their branch
            if (role == "Manager")
            {
                var managedBranch = await _context.Branches.FirstOrDefaultAsync(b => b.Manager == currentUserId);
                int? managerBranch = managedBranch?.BranchID ?? currentUser?.Employee?.Branch;

                if (selectedUser.Employee?.Branch != managerBranch)
                {
                    TempData["Error"] = "You can only assign schedules to employees in your branch.";
                    return RedirectToAction("Index");
                }
            }

            if (scheduleId.HasValue && scheduleId > 0)
            {
                var existing = await _context.Schedules.FindAsync(scheduleId.Value);
                if (existing != null)
                {
                    // Validate that Manager can edit this schedule
                    var existingScheduleEmployee = await _context.SystemUsers
                        .Include(u => u.Employee)
                        .FirstOrDefaultAsync(u => u.UserID == existing.UserID);

                    if (role == "Manager")
                    {
                        var managedBranch = await _context.Branches.FirstOrDefaultAsync(b => b.Manager == currentUserId);
                        int? managerBranch = managedBranch?.BranchID ?? currentUser?.Employee?.Branch;

                        if (existingScheduleEmployee?.Employee?.Branch != managerBranch)
                        {
                            TempData["Error"] = "You can only edit schedules for employees in your branch.";
                            return RedirectToAction("Index");
                        }
                    }

                    existing.UserID = userId;
                    existing.ScheduleDate = scheduleDate;
                    existing.TimeStart = startTimespan;
                    existing.TimeOut = endTimespan;
                    existing.Notes = notes;
                    existing.UpdatedAt = DateTime.Now;
                    _context.Schedules.Update(existing);
                    TempData["Success"] = "Schedule updated successfully.";
                }
            }
            else
            {
                var schedule = new Schedule
                {
                    UserID = userId,
                    ScheduleDate = scheduleDate,
                    TimeStart = startTimespan,
                    TimeOut = endTimespan,
                    Notes = notes,
                    Status = "Active",
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                _context.Schedules.Add(schedule);
                TempData["Success"] = "Schedule assigned successfully.";
            }

            await _context.SaveChangesAsync();
            var uidStr = HttpContext.Session.GetString("UserID");
            int? uid = int.TryParse(uidStr, out int id) ? id : null;
            string actionStr = (scheduleId.HasValue && scheduleId > 0) ? "Update Schedule" : "Add Schedule";
            await IT_15_UrbanGrind.Controllers.Settings.UserLogsController.AddLog(_context, uid, actionStr, $"Managed schedule for User ID {userId} on {scheduleDate.ToShortDateString()}.", HttpContext.Connection.RemoteIpAddress?.ToString());

            return RedirectToAction("Index", new { weekStart = scheduleDate.AddDays(-(int)scheduleDate.DayOfWeek + (int)DayOfWeek.Monday) });
        }

        [HttpPost]
        public async Task<IActionResult> Archive(int id)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var schedule = await _context.Schedules.FindAsync(id);
            if (schedule != null)
            {
                schedule.Status = "Archived";
                schedule.UpdatedAt = DateTime.Now;
                _context.Schedules.Update(schedule);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Schedule archived successfully.";

                var uidStr = HttpContext.Session.GetString("UserID");
                int? uid = int.TryParse(uidStr, out int parsedId) ? parsedId : null;
                await IT_15_UrbanGrind.Controllers.Settings.UserLogsController.AddLog(_context, uid, "Archive Schedule", $"Archived schedule ID {id}.", HttpContext.Connection.RemoteIpAddress?.ToString());
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Drop(int id)
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            var schedule = await _context.Schedules
                .Include(s => s.User)
                .ThenInclude(u => u.Employee)
                .FirstOrDefaultAsync(s => s.ScheduleID == id);

            if (schedule != null)
            {
                var role = HttpContext.Session.GetString("Role");
                int currentUserId = HttpContext.Session.GetInt32("UserID") ?? 0;

                var currentUser = await _context.SystemUsers
                    .Include(u => u.Employee)
                    .FirstOrDefaultAsync(u => u.UserID == currentUserId);

                // Manager can only drop schedules for employees in their branch
                if (role == "Manager")
                {
                    var managedBranch = await _context.Branches.FirstOrDefaultAsync(b => b.Manager == currentUserId);
                    int? managerBranch = managedBranch?.BranchID ?? currentUser?.Employee?.Branch;

                    if (schedule.User?.Employee?.Branch != managerBranch)
                    {
                        TempData["Error"] = "You can only drop schedules for employees in your branch.";
                        return RedirectToAction("Index");
                    }
                }

                schedule.Status = "Inactive";
                schedule.UpdatedAt = DateTime.Now;
                _context.Schedules.Update(schedule);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Schedule dropped successfully.";

                var uidStr = HttpContext.Session.GetString("UserID");
                int? uid = int.TryParse(uidStr, out int parsedId) ? parsedId : null;
                await IT_15_UrbanGrind.Controllers.Settings.UserLogsController.AddLog(_context, uid, "Drop Schedule", $"Dropped schedule ID {id}.", HttpContext.Connection.RemoteIpAddress?.ToString());
            }

            return RedirectToAction("Index");
        }
    }
}
