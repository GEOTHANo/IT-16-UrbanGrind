using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    [Table("Branch")]
    public class Branch
    {
        [Key]
        public int BranchID { get; set; }

        // Foreign key referencing Employee managing the branch
        public int? Manager { get; set; }

        [ForeignKey("Manager")]
        public virtual Employee? ManagerNavigation { get; set; }

        [Required]
        [StringLength(50)]
        public string BranchName { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Address { get; set; }

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        [StringLength(10)]
        public string Status { get; set; } = "Active";
    }
}
