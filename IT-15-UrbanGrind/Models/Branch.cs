using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    [Table("Branch")]
    public class Branch
    {
        [Key]
        public int BranchID { get; set; }

        public int? Manager { get; set; }

        [ForeignKey("Manager")]
        public virtual SystemUser? ManagerNavigation { get; set; }

        [Required]
        [StringLength(50)]
        public string BranchName { get; set; } = string.Empty;

        [StringLength(255)]
        public string? Address { get; set; }

        // Coordinates from geocoding for weather integration
        [Column(TypeName = "decimal(10, 8)")]
        public decimal? Latitude { get; set; }

        [Column(TypeName = "decimal(11, 8)")]
        public decimal? Longitude { get; set; }

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        [StringLength(10)]
        public string Status { get; set; } = "Active";
    }
}
