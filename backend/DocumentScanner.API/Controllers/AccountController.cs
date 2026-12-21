using DocumentScanner.API.Auth;
using DocumentScanner.API.Dtos;
using DocumentScanner.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocumentScanner.API.Controllers
{
    public class AccountController : BaseApiController
    {
        private readonly ILoginService _loginService;
        private readonly IJwtTokenService _jwtTokenService;

        public AccountController(
            ILoginService loginService,
            IJwtTokenService jwtTokenService)
        {
            _loginService = loginService;
            _jwtTokenService = jwtTokenService;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<UserDto>> Login(
            [FromBody] LoginDto dto,
            CancellationToken cancellationToken)
        {
            var user = await _loginService.LoginAsync(
                dto.Email,
                dto.Password,
                cancellationToken);

            if (user is null)
            {
                return Unauthorized(new { message = "Incorrect e-mail or password." });
            }

            return Ok(new UserDto(
                user.Id,
                user.UserName,
                user.Email,
                _jwtTokenService.CreateToken(user),
                user.Roles));
        }
    }
}
