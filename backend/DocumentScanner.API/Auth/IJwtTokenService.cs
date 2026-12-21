using DocumentScanner.Application.Authentication;

namespace DocumentScanner.API.Auth;

public interface IJwtTokenService
{
    string CreateToken(AuthenticatedUser user);
}
