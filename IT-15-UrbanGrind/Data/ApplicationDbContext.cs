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
        public DbSet<Schedule> Schedules { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<PayrollSchedule> PayrollSchedules { get; set; }
        public DbSet<Payroll> Payrolls { get; set; }
        public DbSet<UserLog> UserLogs { get; set; }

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

            modelBuilder.Entity<Schedule>(entity =>
            {
                entity.HasKey(s => s.ScheduleID);
                entity.Property(s => s.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(s => s.UpdatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(s => s.Status).HasDefaultValue("Active");

                entity.HasOne(s => s.User)
                      .WithMany()
                      .HasForeignKey(s => s.UserID)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Attendance>(entity =>
            {
                entity.HasKey(a => a.AttendanceID);
                
                entity.HasOne(a => a.Employee)
                      .WithMany()
                      .HasForeignKey(a => a.EmployeeID)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Schedule)
                      .WithMany()
                      .HasForeignKey(a => a.ScheduleID)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Payroll>(entity =>
            {
                entity.HasKey(p => p.PayrollID);
                entity.Property(p => p.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(p => p.PayStatus).HasDefaultValue("Unpaid");

                entity.HasOne(p => p.Employee)
                      .WithMany()
                      .HasForeignKey(p => p.EmployeeID)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Sales)
                      .WithMany()
                      .HasForeignKey(p => p.SalesID)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(p => p.Tax)
                      .WithMany()
                      .HasForeignKey(p => p.TaxID)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(p => p.Attendance)
                      .WithMany()
                      .HasForeignKey(p => p.AttendanceID)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(p => p.PayrollSchedule)
                      .WithMany()
                      .HasForeignKey(p => p.PayrollScheduleID)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<UserLog>(entity =>
            {
                entity.HasKey(l => l.LogID);
                entity.Property(l => l.Timestamp).HasDefaultValueSql("GETDATE()");

                entity.HasOne(l => l.User)
                      .WithMany()
                      .HasForeignKey(l => l.UserID)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Seed SuperAdmin Data
            modelBuilder.Entity<Employee>().HasData(
                new Employee 
                { 
                    EmployeeID = 1, 
                    FirstName = "Super", 
                    LastName = "Admin", 
                    Email = "superadmin@example.com", 
                    Status = "Active"
                }
            );

            modelBuilder.Entity<SystemUser>().HasData(
                new SystemUser 
                { 
                    UserID = 1, 
                    Username = "SuperAdmin", 
                    Password = "12345678", 
                    Role = "SuperAdmin", 
                    EmployeeID = 1, 
                    Status = "Active", 
                    CreatedAt = DateTime.UtcNow, 
                    UpdatedAt = DateTime.UtcNow 
                }
            );
        }
    }
}
