using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Models;
using Whisk_Bliss.Services;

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
    public DbSet<AccessRole> AccessRoles => Set<AccessRole>();
    public DbSet<AccessPermission> AccessPermissions => Set<AccessPermission>();
    public DbSet<StaffRole> StaffRoles => Set<StaffRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RevokedToken> RevokedTokens => Set<RevokedToken>();
    public DbSet<StaffPasswordResetToken> StaffPasswordResetTokens => Set<StaffPasswordResetToken>();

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
            entity.Property(staff => staff.AuthorizationVersion).HasDefaultValue(1);
        });

        builder.Entity<AccessRole>(entity =>
        {
            entity.ToTable("AccessRoles");
            entity.HasKey(role => role.Id);
            entity.Property(role => role.Name).HasMaxLength(60).IsRequired();
            entity.Property(role => role.Description).HasMaxLength(256).IsRequired();
            entity.HasIndex(role => role.Name).IsUnique();
            entity.HasData(AccessControlSeed.Roles);
        });

        builder.Entity<AccessPermission>(entity =>
        {
            entity.ToTable("AccessPermissions");
            entity.HasKey(permission => permission.Id);
            entity.Property(permission => permission.Name).HasMaxLength(100).IsRequired();
            entity.Property(permission => permission.Description).HasMaxLength(256).IsRequired();
            entity.HasIndex(permission => permission.Name).IsUnique();
            entity.HasData(AccessControlSeed.Permissions);
        });

        builder.Entity<StaffRole>(entity =>
        {
            entity.ToTable("StaffRoles");
            entity.HasKey(staffRole => new { staffRole.StaffId, staffRole.RoleId });
            entity.HasOne(staffRole => staffRole.Staff)
                .WithMany(staff => staff.Roles)
                .HasForeignKey(staffRole => staffRole.StaffId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(staffRole => staffRole.Role)
                .WithMany(role => role.StaffRoles)
                .HasForeignKey(staffRole => staffRole.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("RolePermissions");
            entity.HasKey(rolePermission => new { rolePermission.RoleId, rolePermission.PermissionId });
            entity.HasOne(rolePermission => rolePermission.Role)
                .WithMany(role => role.RolePermissions)
                .HasForeignKey(rolePermission => rolePermission.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(rolePermission => rolePermission.Permission)
                .WithMany(permission => permission.RolePermissions)
                .HasForeignKey(rolePermission => rolePermission.PermissionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasData(AccessControlSeed.RolePermissions);
        });

        builder.Entity<RevokedToken>(entity =>
        {
            entity.ToTable("RevokedTokens");
            entity.HasKey(token => token.TokenId);
            entity.Property(token => token.TokenId).HasMaxLength(64);
            entity.HasIndex(token => token.ExpiresAtUtc);
        });

        builder.Entity<StaffPasswordResetToken>(entity =>
        {
            entity.ToTable("StaffPasswordResetTokens");
            entity.HasKey(token => token.Id);
            entity.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.HasIndex(token => new { token.StaffId, token.ExpiresAtUtc });
            entity.Property(token => token.RowVersion).IsRowVersion();
            entity.HasOne(token => token.Staff)
                .WithMany()
                .HasForeignKey(token => token.StaffId)
                .OnDelete(DeleteBehavior.Cascade);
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


