

using IPMS.BAL.IService;
using IPMS.DTO.Dtos;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{

    private readonly IAuthService _service;


    public AuthController(
        IAuthService service)
    {
        _service = service;
    }



    [HttpPost("signup")]
    public async Task<ActionResult<UserDto>> Register(
        AuthSignupDto payload)
    {
        return Ok(
            await _service.RegisterAsync(payload)
        );
    }



    [HttpPost("login")]
    public async Task<ActionResult<TokenDto>> Login(
        AuthLoginDto payload)
    {
        return Ok(
            await _service.LoginAsync(payload)
        );
    }



    [HttpPost("refresh")]
    public async Task<ActionResult<TokenDto>> Refresh(
        RefreshTokenDto payload)
    {
        return Ok(
            await _service.RefreshAsync(payload)
        );
    }



    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        RefreshTokenDto payload)
    {
        await _service.LogoutAsync(payload);

        return Ok(
            "User successfully logged out"
        );
    }

}