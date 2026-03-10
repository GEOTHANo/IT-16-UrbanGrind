using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    [Table("Payroll")]
    public class Payroll
    {
        [Key]
        public int PayrollID { get; set; }

        [Required]
        public int EmployeeID { get; set; }

        public int? SalesID { get; set; }

        public int? TaxID { get; set; }

        public int? AttendanceID { get; set; }

        [Required]
        public int PayrollScheduleID { get; set; }

        [Column(TypeName = "decimal(5, 2)")]
        public decimal? TotalHours { get; set; }

        [Column(TypeName = "decimal(10, 2)")]
        public decimal? TotalPayment { get; set; }

        public DateTime? PeriodStart { get; set; }

        public DateTime? PeriodEnd { get; set; }

        [MaxLength(10)]
        public string PayStatus { get; set; } = "Not Paid";

        public DateTime? CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        [ForeignKey("EmployeeID")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("SalesID")]
        public virtual Sales? Sales { get; set; }

        [ForeignKey("TaxID")]
        public virtual Tax? Tax { get; set; }

        [ForeignKey("AttendanceID")]
        public virtual Attendance? Attendance { get; set; }

        [ForeignKey("PayrollScheduleID")]
        public virtual PayrollSchedule PayrollSchedule { get; set; }
    }
}
