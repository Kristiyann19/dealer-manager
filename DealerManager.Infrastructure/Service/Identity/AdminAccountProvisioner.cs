#nullable enable
using System.ComponentModel.DataAnnotations;
using DealerManager.Application.IRepository;
using DealerManager.Domain.Common;
using DealerManager.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace DealerManager.Infrastructure.Service.Identity;

// Used only by the explicit server-side provisioning command, never public registration.
public sealed class AdminAccountProvisioner(UserManager<ApplicationUser> users,
    RoleManager<IdentityRole<int>> roles, IUnitOfWork unitOfWork)
{
    public async Task<bool> Create(string? email, string? password, CancellationToken token = default)
    {
        email = email?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 256 || !new EmailAddressAttribute().IsValid(email))
            throw new ValidationException("AdminBootstrap:Email must be a valid email address.");
        if (!await roles.RoleExistsAsync(ApplicationRoles.Admin))
            throw new InvalidOperationException("The Admin role is missing. Apply the database migrations first.");

        var existing = await users.FindByEmailAsync(email);
        if (existing != null)
        {
            var existingRoles = await users.GetRolesAsync(existing);
            if (existing.DealershipId == null && existingRoles.Count == 1 && existingRoles.Contains(ApplicationRoles.Admin))
                return false; // Re-running never resets credentials or changes an existing account.
            throw new InvalidOperationException("An account with this email already exists. Use a separate email for the system administrator.");
        }
        if (string.IsNullOrWhiteSpace(password) || password.Length > 256)
            throw new ValidationException("AdminBootstrap:Password is required and must be at most 256 characters.");

        return await unitOfWork.ExecuteInTransaction(async cancellation =>
        {
            cancellation.ThrowIfCancellationRequested();
            var admin = new ApplicationUser { Email = email, UserName = email };
            EnsureSucceeded(await users.CreateAsync(admin, password));
            EnsureSucceeded(await users.AddToRoleAsync(admin, ApplicationRoles.Admin));
            return true;
        }, token);
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new ValidationException(string.Join(" ", result.Errors.Select(e => e.Code)));
    }
}
