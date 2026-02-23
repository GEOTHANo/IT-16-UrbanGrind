using IT_15_UrbanGrind.Models;
using Microsoft.EntityFrameworkCore;

namespace IT_15_UrbanGrind.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Employee> Employees { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<SystemUser> SystemUsers { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Items> Items { get; set; }
        public DbSet<InventoryQuantity> InventoryQuantities { get; set; }
        public DbSet<Sales> Sales { get; set; }
        public DbSet<Tax> Taxes { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<UserRequest> Requests { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Sales>(entity =>
            {
                entity.HasKey(s => s.SalesID);
                entity.Property(s => s.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(s => s.UpdatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(s => s.IsActive).HasDefaultValue(true);

                entity.HasOne(s => s.Branch)
                      .WithMany()
                      .HasForeignKey(s => s.BranchID)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Tax>(entity =>
            {
                entity.HasKey(t => t.TaxID);
                entity.Property(t => t.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(t => t.UpdatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(t => t.IsActive).HasDefaultValue(true);
            });

            modelBuilder.Entity<Employee>(entity =>
            {
                entity.HasKey(e => e.EmployeeID);
                entity.Property(e => e.Status).HasDefaultValue("Active");
                entity.HasOne(e => e.BranchNavigation)
                      .WithMany()
                      .HasForeignKey(e => e.Branch)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Branch>(entity =>
            {
                entity.HasKey(b => b.BranchID);
                entity.Property(b => b.Status).HasDefaultValue("Active");
                entity.HasOne(b => b.ManagerNavigation)
                      .WithMany()
                      .HasForeignKey(b => b.Manager)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<SystemUser>(entity =>
            {
                entity.HasKey(u => u.UserID);
                entity.Property(u => u.Status).HasDefaultValue("Active");
                entity.HasOne(u => u.Employee)
                      .WithMany()
                      .HasForeignKey(u => u.EmployeeID)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Items>(entity =>
            {
                entity.HasKey(i => i.ItemID);
                entity.Property(i => i.Status).HasDefaultValue("Active");
                entity.HasOne(i => i.Supplier)
                      .WithMany()
                      .HasForeignKey(i => i.SupplierID)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<InventoryQuantity>(entity =>
            {
                entity.HasKey(iq => iq.QuantityID);
                entity.Property(iq => iq.Status).HasDefaultValue("Available");
                entity.HasOne(iq => iq.Item)
                      .WithMany()
                      .HasForeignKey(iq => iq.ItemID)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(iq => iq.Employee)
                      .WithMany()
                      .HasForeignKey(iq => iq.AddedBy)
                      .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(iq => iq.Branch)
                      .WithMany()
                      .HasForeignKey(iq => iq.BranchID)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Notification>(entity =>
            {
                entity.HasKey(n => n.NotificationID);
                entity.Property(n => n.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(n => n.UpdatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(n => n.IsActive).HasDefaultValue(true);
                entity.Property(n => n.Status).HasDefaultValue("Unread");
                
                entity.HasOne(n => n.Recipient)
                      .WithMany()
                      .HasForeignKey(n => n.UserID)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(n => n.Sender)
                      .WithMany()
                      .HasForeignKey(n => n.SenderID)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(n => n.Branch)
                      .WithMany()
                      .HasForeignKey(n => n.BranchID)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<UserRequest>(entity =>
            {
                entity.HasKey(r => r.RequestID);
                entity.Property(r => r.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(r => r.UpdatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(r => r.Status).HasDefaultValue("Pending");

                entity.HasOne(r => r.User)
                      .WithMany()
                      .HasForeignKey(r => r.UserID)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(r => r.Processor)
                      .WithMany()
                      .HasForeignKey(r => r.ProcessedBy)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
