using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly UserService _users;

    public AuthController(UserService users)
    {
        _users = users;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (!_users.Verify(req.Username, req.Password, out var user))
            return Unauthorized();

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var identity = new ClaimsIdentity(claims, "GameCookie");

        await HttpContext.SignInAsync(
            "GameCookie",
            new ClaimsPrincipal(identity));

        return Ok(new { user = user.Username, role = user.Role });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return Ok();
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        if (!User.Identity.IsAuthenticated) return Unauthorized();

        return Ok(new
        {
            user = User.Identity.Name,
            role = User.FindFirst(ClaimTypes.Role)?.Value
        });
    }
}
