using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    public class Sales
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int SalesID { get; set; }

        public int? BranchID { get; set; }

        [Required]
        [Column(TypeName = "TEXT")]
        public string? IncomeDetails { get; set; }

        [Required]
        [Column(TypeName = "DECIMAL(18,2)")]
        public decimal IncomeAmount { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime IncomeStart { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime IncomeEnd { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public bool? IsActive { get; set; } = true;

        [ForeignKey("BranchID")]
        public virtual Branch? Branch { get; set; }
    }
}
