using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    [Table("Notifications")]
    public class Notification
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int NotificationID { get; set; }

        public int? UserID { get; set; } // Recipient

        [ForeignKey("UserID")]
        public virtual SystemUser? Recipient { get; set; }

        public int? BranchID { get; set; } // Targeted Branch

        [ForeignKey("BranchID")]
        public virtual Branch? Branch { get; set; }

        [Required]
        [StringLength(50)]
        public string Type { get; set; } = string.Empty; // Alert, Announcement, Reminder

        [Required]
        [StringLength(10)]
        public string Priority { get; set; } = "Low"; // Low, Medium, High

        [Required]
        [StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "TEXT")]
        public string Message { get; set; } = string.Empty;

        [Required]
        [StringLength(10)]
        public string Status { get; set; } = "Unread"; // Unread, Read

        public int? SenderID { get; set; } // Who created the notification

        [ForeignKey("SenderID")]
        public virtual SystemUser? Sender { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public bool? IsActive { get; set; } = true;
    }
}
