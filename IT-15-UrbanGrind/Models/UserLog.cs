using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    [Table("UserLog")]
    public class UserLog
    {
        [Key]
        public int LogID { get; set; }

        public int? UserID { get; set; }

        [ForeignKey("UserID")]
        public virtual SystemUser? User { get; set; }

        [Required]
        [StringLength(100)]
        public string Action { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Details { get; set; }

        [Required]
        public DateTime Timestamp { get; set; } = DateTime.Now;

        [StringLength(50)]
        public string? IPAddress { get; set; }
    }
}
