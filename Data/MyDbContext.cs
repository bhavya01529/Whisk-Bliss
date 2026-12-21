using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Models;

namespace Whisk_Bliss.Data;

public class MyDbContext : DbContext
{
    public MyDbContext(DbContextOptions<MyDbContext> options)
        : base(options)
    {
    }

    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<StaffAttendance> StaffAttendances => Set<StaffAttendance>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<ProductOption> Products => Set<ProductOption>();
    public DbSet<ProductOptionChoice> ProductOptionChoice => Set<ProductOptionChoice>();
    public DbSet<CustomerOtpChallenge> CustomerOtpChallenges => Set<CustomerOtpChallenge>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Staff>(entity =>
        {
            entity.ToTable("Staff");
            entity.HasKey(staff => staff.Id);
            entity.Property(staff => staff.Id).UseIdentityColumn();
            entity.Property(staff => staff.StaffId).HasMaxLength(12).IsRequired();
            entity.HasIndex(staff => staff.StaffId).IsUnique();
            entity.Property(staff => staff.DisplayName).HasMaxLength(100).IsRequired();
            entity.Property(staff => staff.Email).HasMaxLength(256).IsRequired();
            entity.HasIndex(staff => staff.Email).IsUnique();
            entity.Property(staff => staff.PhoneNumber).HasMaxLength(30).IsRequired();
            entity.Property(staff => staff.PasswordHash).IsRequired();
            entity.Property(staff => staff.IsActive).HasDefaultValue(true);
        });

        builder.Entity<StaffAttendance>(entity =>
        {
            entity.ToTable("StaffAttendance");
            entity.HasKey(attendance => attendance.Id);
            entity.Property(attendance => attendance.Id).UseIdentityColumn();
            entity.HasIndex(attendance => new
            {
                attendance.StaffRecordId,
                attendance.LogoutTimeIndia
            });
            entity.HasOne(attendance => attendance.Staff)
                .WithMany(staff => staff.Attendances)
                .HasForeignKey(attendance => attendance.StaffRecordId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<OrderItem>()
            .HasOne(orderItem => orderItem.menuItem)
            .WithMany()
            .HasForeignKey(orderItem => orderItem.MenuItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CustomerOtpChallenge>()
            .Property(challenge => challenge.Purpose)
            .HasMaxLength(30)
            .IsRequired();

        builder.Entity<CustomerOtpChallenge>()
            .HasOne(challenge => challenge.Customers)
            .WithMany()
            .HasForeignKey(challenge => challenge.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}


