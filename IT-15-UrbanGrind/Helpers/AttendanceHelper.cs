using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;

namespace IT_15_UrbanGrind.Helpers
{
    public static class AttendanceHelper
    {
        public static async Task AutoUpdateOvertimeAttendance(ApplicationDbContext context)
        {
            var today = DateTime.Today;
            var now = DateTime.Now.TimeOfDay;
            var cutoffTime = now.Subtract(TimeSpan.FromMinutes(30));

            // Find all active attendances (TimeOut is null) 
            // where the scheduled end time + 30 minutes has passed, or it's from a previous day
            var overdueAttendances = await context.Attendances
                .Include(a => a.Schedule)
                .Where(a => a.TimeOut == null && a.Schedule != null &&
                           ((a.AttendanceDate < today) || 
                            (a.AttendanceDate == today && a.Schedule.TimeOut <= cutoffTime)))
                .ToListAsync();

            if (overdueAttendances.Any())
            {
                foreach (var attendance in overdueAttendances)
                {
                    attendance.StatusEnd = "Overtime";
                    // Stop calculating hours by capping TimeOut at ScheduledEnd + 30 minutes
                    attendance.TimeOut = attendance.Schedule!.TimeOut.Add(TimeSpan.FromMinutes(30));
                }
                await context.SaveChangesAsync();
            }
        }
    }
}
