using IPMS.DTO.Dtos;

namespace IPMS.BAL.IService;


public interface IAuthService
{
    Task<UserDto> RegisterAsync(
        AuthSignupDto payload
    );


    Task<TokenDto> LoginAsync(
        AuthLoginDto payload
    );


    Task<TokenDto> RefreshAsync(
        RefreshTokenDto payload
    );


    Task LogoutAsync(
        RefreshTokenDto payload
    );
}