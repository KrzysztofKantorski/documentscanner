using DocumentScanner.Application.Authentication;
using DocumentScanner.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace DocumentScanner.Infrastructure.Identity;

internal sealed class IdentityLoginService(
    UserManager<AppUser> userManager) : ILoginService
{
    public async Task<AuthenticatedUser?> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            return null;
        }

        if (!user.EmailConfirmed || await userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.AccessFailedAsync(user);
            return null;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        var roles = await userManager.GetRolesAsync(user);
        return new AuthenticatedUser(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            roles.ToArray());
    }
}
