using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT_15_UrbanGrind.Models
{
    [Table("Employee")]
    public class Employee
    {
        [Key]
        public int EmployeeID { get; set; }

        [Required]
        [StringLength(50)]
        public string? LastName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string? FirstName { get; set; } = string.Empty;

        [StringLength(50)]
        public string? MiddleName { get; set; }

        [Required]
        [StringLength(50)]
        public string? Email { get; set; } = string.Empty;

        [StringLength(12)]
        public string? ContactNumber { get; set; }

        [StringLength(50)]
        public string? Address { get; set; }

        public DateTime? BirthDate { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? BaseSalary { get; set; }

        [StringLength(10)]
        public string? Position { get; set; }

        public int? Branch { get; set; }

        [ForeignKey("Branch")]
        public virtual Branch? BranchNavigation { get; set; }

        public DateTime? HireDate { get; set; }

        [StringLength(10)]
        public string? Status { get; set; } = "Active";

        [StringLength(255)]
        public string? QRCodePath { get; set; }

        public DateTime? QRCodeGeneratedDate { get; set; }

        [NotMapped]
        public string FullName => $"{LastName}, {FirstName}";

        [NotMapped]
        public string Initials => $"{(LastName?.Length > 0 ? LastName[0] : ' ')}{(FirstName?.Length > 0 ? FirstName[0] : ' ')}".ToUpper();

        [NotMapped]
        public string BranchName => BranchNavigation?.BranchName ?? "N/A";
    }
}
