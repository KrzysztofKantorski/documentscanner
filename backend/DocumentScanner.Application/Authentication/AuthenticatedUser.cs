namespace DocumentScanner.Application.Authentication;

public sealed record AuthenticatedUser(
    string Id,
    string UserName,
    string Email,
    IReadOnlyCollection<string> Roles);
