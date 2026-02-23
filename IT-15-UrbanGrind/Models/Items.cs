using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    [Table("Items")]
    public class Items
    {
        [Key]
        public int ItemID { get; set; }

        [Required]
        public int SupplierID { get; set; }

        [Required]
        [StringLength(50)]
        public string ItemName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [StringLength(50)]
        public string? Category { get; set; }

        [StringLength(50)]
        public string? UnitMeasurement { get; set; }

        [Column(TypeName = "decimal(20,2)")]
        public decimal ReorderLevel { get; set; }

        [Column(TypeName = "decimal(20,2)")]
        public decimal MinStock { get; set; }

        [Column(TypeName = "decimal(20,2)")]
        public decimal InitialQuantity { get; set; }

        [Column(TypeName = "decimal(20,2)")]
        public decimal ItemAmount { get; set; }

        [StringLength(255)]
        public string? ImagePath { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        [StringLength(20)]
        public string Status { get; set; } = "Active";

        [ForeignKey("SupplierID")]
        public virtual Supplier? Supplier { get; set; }
    }
}
