using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    [Table("Attendance")]
    public class Attendance
    {
        [Key]
        [Column("AttendanceID_PK")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int AttendanceID { get; set; }

        [Required]
        [Column("EmployeeID_FK")]
        public int EmployeeID { get; set; }

        [ForeignKey("EmployeeID")]
        public virtual Employee? Employee { get; set; }

        [Required]
        [Column("ScheduleID_FK")]
        public int ScheduleID { get; set; }

        [ForeignKey("ScheduleID")]
        public virtual Schedule? Schedule { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime AttendanceDate { get; set; }

        [StringLength(10)]
        public string? StatusStart { get; set; }

        [StringLength(10)]
        public string? StatusEnd { get; set; }

        public TimeSpan? TimeStart { get; set; }

        public TimeSpan? TimeOut { get; set; }
    }
}
