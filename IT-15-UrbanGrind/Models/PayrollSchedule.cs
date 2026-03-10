using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    [Table("PayrollSchedule")]
    public class PayrollSchedule
    {
        [Key]
        [Column("PayrollScheduleID_PK")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PayrollScheduleID { get; set; }

        [Required]
        [StringLength(20)]
        public string ScheduleName { get; set; } = string.Empty;

        [Required]
        public int PayFrequency { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Active";
    }
}
