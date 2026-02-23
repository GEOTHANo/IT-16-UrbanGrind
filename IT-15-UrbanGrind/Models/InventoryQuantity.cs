using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    [Table("InventoryQuantity")]
    public class InventoryQuantity
    {
        [Key]
        public int QuantityID { get; set; }

        [Required]
        public int ItemID { get; set; }

        [Required]
        public int AddedBy { get; set; }

        [Required]
        public int BranchID { get; set; }

        [Required]
        public int Quantity { get; set; }

        [StringLength(10)]
        public string? Invoice { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [StringLength(10)]
        public string Status { get; set; } = "Available";

        [ForeignKey("ItemID")]
        public virtual Items? Item { get; set; }

        [ForeignKey("AddedBy")]
        public virtual Employee? Employee { get; set; }

        [ForeignKey("BranchID")]
        public virtual Branch? Branch { get; set; }
    }
}
