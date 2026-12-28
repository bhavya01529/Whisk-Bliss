using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Data;
using Whisk_Bliss.Models;

namespace Whisk_Bliss.Services;

public static class InitialCeoBootstrapper
{
    // Creates the first CEO only from local secret/environment configuration.
    // There is no public bootstrap endpoint and existing staff rows are untouched.
    public static async Task CreateIfConfiguredAsync(
        IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var settings = configuration.GetSection("StaffBootstrap:InitialCeo");
        var displayName = settings["DisplayName"];
        var email = settings["Email"];
        var phoneNumber = settings["PhoneNumber"];
        var password = settings["Password"];

        if (string.IsNullOrWhiteSpace(email))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDbContext>();
        if (await db.StaffRoles.AnyAsync(
                item => item.Role.Name == AccessRoles.Ceo && item.Staff.IsActive,
                cancellationToken))
        {
            return;
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var ceoRole = await db.AccessRoles.SingleAsync(
            role => role.Name == AccessRoles.Ceo,
            cancellationToken);
        var staff = await db.Staff.SingleOrDefaultAsync(
            item => item.Email == normalizedEmail,
            cancellationToken);
        var createsNewAccount = staff is null;
        if (createsNewAccount)
        {
            if (string.IsNullOrWhiteSpace(displayName) ||
                string.IsNullOrWhiteSpace(phoneNumber) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Creating a new initial CEO requires StaffBootstrap:InitialCeo:DisplayName, PhoneNumber, and Password in addition to Email.");
            }

            var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Staff>>();
            staff = new Staff
            {
                DisplayName = displayName.Trim(),
                Email = normalizedEmail,
                PhoneNumber = phoneNumber.Trim(),
                IsActive = true
            };
            staff.PasswordHash = passwordHasher.HashPassword(staff, password);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (createsNewAccount)
        {
            db.Staff.Add(staff!);
            await db.SaveChangesAsync(cancellationToken);
            staff!.StaffId = $"WB{staff.Id:00}";
        }
        else
        {
            staff!.AuthorizationVersion++;
        }

        db.StaffRoles.Add(new StaffRole
        {
            StaffId = staff!.Id,
            RoleId = ceoRole.Id
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
