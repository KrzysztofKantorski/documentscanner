using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DocumentScanner.Infrastructure.Identity;

public sealed class IdentityAdminSeeder(
    UserManager<AppUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IConfiguration configuration,
    ILogger<IdentityAdminSeeder> logger)
{
    private const string AdminRole = "Admin";
    private const string EmailConfigurationKey = "Authentication:AdminSeed:Email";
    private const string PasswordConfigurationKey = "Authentication:AdminSeed:Password";

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = configuration[EmailConfigurationKey];
        var password = configuration[PasswordConfigurationKey];

        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                $"Both '{EmailConfigurationKey}' and '{PasswordConfigurationKey}' must be configured to seed the administrator.");
        }

        if (!await roleManager.RoleExistsAsync(AdminRole))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole(AdminRole));
            EnsureSucceeded(roleResult, "create the Admin role");
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                LockoutEnabled = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            EnsureSucceeded(createResult, "create the configured administrator");
        }
        else if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            var updateResult = await userManager.UpdateAsync(user);
            EnsureSucceeded(updateResult, "confirm the configured administrator's email");
        }

        if (!await userManager.IsInRoleAsync(user, AdminRole))
        {
            var addToRoleResult = await userManager.AddToRoleAsync(user, AdminRole);
            EnsureSucceeded(addToRoleResult, "assign the Admin role");
        }

        logger.LogInformation("Ensured the configured administrator account and Admin role exist.");
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException(
                $"Could not {operation}: {errors}");
        }
    }
}
