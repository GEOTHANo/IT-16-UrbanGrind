using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    public class Tax
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int TaxID { get; set; }

        [Required]
        [StringLength(50)]
        public string TaxName { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(3, 2)")]
        public decimal TaxPercentage { get; set; }

        [Column(TypeName = "TEXT")]
        public string? TaxDescription { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public bool? IsActive { get; set; } = true;
    }
}
