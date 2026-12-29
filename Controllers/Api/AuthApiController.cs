using CalorieTracker.Models;
using CalorieTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CalorieTracker.Controllers.Api
{
    [Route("api/auth")]
    [ApiController]
    public class AuthApiController : ControllerBase
    {
        private readonly IAccountService _accountService;
        private readonly IJwtTokenService _jwtTokenService;

        public AuthApiController(IAccountService accountService, IJwtTokenService jwtTokenService)
        {
            _accountService = accountService;
            _jwtTokenService = jwtTokenService;
        }

        [HttpPost("token")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<TokenResponse>> CreateToken(
            [FromBody] TokenRequest request,
            CancellationToken cancellationToken)
        {
            var user = await _accountService.AuthenticateAsync(request.Username, request.Password, cancellationToken);
            if (user == null)
            {
                return Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Unauthorized",
                    detail: "Geçersiz kullanıcı adı veya şifre.");
            }

            var token = _jwtTokenService.CreateToken(user);
            return Ok(token);
        }
    }
}
