using System.Linq;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using IT_15_UrbanGrind.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace IT_15_UrbanGrind.Controllers
{
    [Authorize]
    public class AttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AttendanceController(ApplicationDbContext context)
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

        public async Task<IActionResult> Index(string viewType = "Daily")
        {
            var check = CheckAccess("Admin", "Manager");
            if (check != null) return check;

            // Automatically update any overdue attendances to Overtime
            await AttendanceHelper.AutoUpdateOvertimeAttendance(_context);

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

            var role = HttpContext.Session.GetString("Role");
            int userId = HttpContext.Session.GetInt32("UserID") ?? 0;

            // Get all schedules for the period
            var scheduledQuery = _context.Schedules
                .Include(s => s.User)
                    .ThenInclude(u => u!.Employee)
                .Where(s => s.ScheduleDate >= start && s.ScheduleDate <= end && s.Status == "Active");

            // Filter by branch for Managers
            if (role == "Manager")
            {
                var managedBranch = await _context.Branches.FirstOrDefaultAsync(b => b.Manager == userId);
                if (managedBranch != null)
                {
                    scheduledQuery = scheduledQuery.Where(s => s.User.Employee.Branch == managedBranch.BranchID);
                }
                else
                {
                    var userBranchId = HttpContext.Session.GetInt32("BranchID");
                    if (userBranchId.HasValue)
                    {
                        scheduledQuery = scheduledQuery.Where(s => s.User.Employee.Branch == userBranchId.Value);
                    }
                }
            }

            var scheduled = await scheduledQuery.ToListAsync();

            // Get attendances for the period
            var attendanceQuery = _context.Attendances.AsQueryable();
            attendanceQuery = attendanceQuery.Where(a => a.AttendanceDate >= start && a.AttendanceDate <= end);

            // Also filter attendances by branch for Managers
            if (role == "Manager")
            {
                var managedBranch = await _context.Branches.FirstOrDefaultAsync(b => b.Manager == userId);
                int? branchId = managedBranch?.BranchID ?? HttpContext.Session.GetInt32("BranchID");
                if (branchId.HasValue)
                {
                    attendanceQuery = attendanceQuery.Where(a => a.Employee.Branch == branchId.Value);
                }
            }

            var attendances = await attendanceQuery.ToListAsync();

            ViewBag.Attendances = attendances;
            ViewBag.ViewType = viewType;
            ViewBag.StartDate = start;
            ViewBag.EndDate = end;

            return View("~/Views/HR/Attendance.cshtml", scheduled);
        }

        [HttpPost]
        public async Task<IActionResult> TimeIn(int scheduleId)
        {
            var schedule = await _context.Schedules
                .Include(s => s.User)
                    .ThenInclude(u => u.Employee)
                .FirstOrDefaultAsync(s => s.ScheduleID == scheduleId);

            if (schedule == null || schedule.User?.EmployeeID == null)
            {
                return Json(new { success = false, message = "Schedule or Employee not found." });
            }

            var result = await ProcessTimeIn(schedule, schedule.User.Employee.FullName);
            return result;
        }

        private async Task<IActionResult> ProcessTimeIn(Schedule schedule, string fullName)
        {
            var today = DateTime.Today;
            var now = DateTime.Now.TimeOfDay;

            // Check if already timed in
            var existing = await _context.Attendances
                .FirstOrDefaultAsync(a => a.ScheduleID == schedule.ScheduleID && a.AttendanceDate == today);

            if (existing != null)
            {
                return Json(new { 
                    success = false, 
                    title = "Already Checked In", 
                    message = $"{fullName} has already timed in for this shift." 
                });
            }

            string status = "On Time";
            // Allow 5 minutes grace period
            if (now > schedule.TimeStart.Add(TimeSpan.FromMinutes(5)))
            {
                status = "Late";
            }

            var attendance = new Attendance
            {
                EmployeeID = schedule.User.EmployeeID.Value,
                ScheduleID = schedule.ScheduleID,
                AttendanceDate = today,
                TimeStart = now,
                StatusStart = status
            };

            _context.Attendances.Add(attendance);
            await _context.SaveChangesAsync();

            var uidStr = HttpContext.Session.GetString("UserID");
            int? uid = int.TryParse(uidStr, out int id) ? id : null;
            await IT_15_UrbanGrind.Controllers.Settings.UserLogsController.AddLog(_context, uid, "Attendance Check-In", $"{fullName} timed in.", HttpContext.Connection.RemoteIpAddress?.ToString());

            return Json(new { 
                success = true, 
                title = "Check-in Successful", 
                message = $"{fullName} successfully timed in as [{status}] at {DateTime.Now:hh:mm tt}.",
                status = status, 
                time = DateTime.Now.ToString("hh:mm tt") 
            });
        }

        [HttpPost]
        public async Task<IActionResult> TimeOut(int scheduleId)
        {
            var today = DateTime.Today;
            var attendance = await _context.Attendances
                .Include(a => a.Schedule)
                .Include(a => a.Employee)
                .FirstOrDefaultAsync(a => a.ScheduleID == scheduleId && a.AttendanceDate == today);

            if (attendance == null)
            {
                return Json(new { success = false, message = "Clock-in record not found." });
            }

            return await ProcessTimeOut(attendance, attendance.Employee.FullName);
        }

        private async Task<IActionResult> ProcessTimeOut(Attendance attendance, string fullName)
        {
            if (attendance.TimeOut != null)
            {
                return Json(new { 
                    success = false, 
                    title = "Already Checked Out", 
                    message = $"{fullName} has already timed out for this shift." 
                });
            }

            var now = DateTime.Now.TimeOfDay;
            string status = "Early";
            var scheduledEnd = attendance.Schedule!.TimeOut;

            if (now >= scheduledEnd)
            {
                // Trigger Overtime if 30 minutes late of the scheduled time out
                if (now >= scheduledEnd.Add(TimeSpan.FromMinutes(30)))
                {
                    status = "Overtime";
                    // Automatically update timeout to scheduled end + 30 mins to stop calculating further hours
                    now = scheduledEnd.Add(TimeSpan.FromMinutes(30));
                }
                else
                {
                    status = "On Time";
                }
            }

            attendance.TimeOut = now;
            attendance.StatusEnd = status;

            await _context.SaveChangesAsync();

            var uidStr = HttpContext.Session.GetString("UserID");
            int? uid = int.TryParse(uidStr, out int id) ? id : null;
            await IT_15_UrbanGrind.Controllers.Settings.UserLogsController.AddLog(_context, uid, "Attendance Check-Out", $"{fullName} timed out.", HttpContext.Connection.RemoteIpAddress?.ToString());

            return Json(new { 
                success = true, 
                title = "Check-out Successful", 
                message = $"{fullName} successfully timed out as [{status}] at {DateTime.Now:hh:mm tt}.",
                status = status, 
                time = DateTime.Now.ToString("hh:mm tt") 
            });
        }

        [HttpPost]
        public async Task<IActionResult> ScanAttendance(string qrData)
        {
            if (!int.TryParse(qrData, out int employeeId))
            {
                return Json(new { success = false, title = "Invalid Scan", message = "The scanned QR code contains invalid data." });
            }

            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null)
            {
                return Json(new { success = false, title = "Employee Not Found", message = "No employee record matches this QR code." });
            }

            DateTime today = DateTime.Today;
            TimeSpan now = DateTime.Now.TimeOfDay;

            // Find any active schedule for this employee today
            var schedules = await _context.Schedules
                .Include(s => s.User)
                    .ThenInclude(u => u.Employee)
                .Where(s => s.User.EmployeeID == employeeId && s.ScheduleDate == today && s.Status == "Active")
                .ToListAsync();

            if (!schedules.Any())
            {
                return Json(new { 
                    success = false, 
                    title = "No Prior Schedule", 
                    message = $"{employee.FullName} has no prior schedule recorded for today ({today:MMMM dd})." 
                });
            }

            // Look for a schedule that is either ongoing or relevant
            // We'll pick the one that hasn't been completed yet
            Schedule? targetSchedule = null;
            Attendance? existingAttendance = null;

            foreach (var schedule in schedules.OrderBy(s => s.TimeStart))
            {
                var attendance = await _context.Attendances
                    .FirstOrDefaultAsync(a => a.ScheduleID == schedule.ScheduleID && a.AttendanceDate == today);

                if (attendance == null || attendance.TimeOut == null)
                {
                    targetSchedule = schedule;
                    existingAttendance = attendance;
                    break;
                }
            }

            if (targetSchedule == null)
            {
                return Json(new { 
                    success = false, 
                    title = "Work Completed", 
                    message = $"{employee.FullName} has already completed all assigned shifts for today." 
                });
            }

            // Check if the current time is reasonable for this schedule
            // Let's say, 2 hours before start or any time during/after start until it's finished
            if (now < targetSchedule.TimeStart.Subtract(TimeSpan.FromHours(2)))
            {
                 return Json(new { 
                    success = false, 
                    title = "Too Early", 
                    message = $"It is too early for {employee.FullName} to check in. Schedule starts at {DateTime.Today.Add(targetSchedule.TimeStart):hh:mm tt}." 
                });
            }

            if (existingAttendance == null)
            {
                return await ProcessTimeIn(targetSchedule, employee.FullName);
            }
            else
            {
                return await ProcessTimeOut(existingAttendance, employee.FullName);
            }
        }
    }
}
