using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    [Table("Schedule")]
    public class Schedule
    {
        [Key]
        [Column("ScheduleID_PK")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ScheduleID { get; set; }

        [Required]
        [Column("UserID_FK")]
        public int UserID { get; set; }

        [ForeignKey("UserID")]
        public virtual SystemUser? User { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime ScheduleDate { get; set; }

        [Required]
        public TimeSpan TimeStart { get; set; }

        [Required]
        public TimeSpan TimeOut { get; set; }

        [StringLength(20)]
        public string? Notes { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public DateTime CreatedAt { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public DateTime UpdatedAt { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Active";
    }
}
