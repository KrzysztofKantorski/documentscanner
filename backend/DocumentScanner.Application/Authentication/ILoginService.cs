namespace DocumentScanner.Application.Authentication;

public interface ILoginService
{
    Task<AuthenticatedUser?> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken);
}
