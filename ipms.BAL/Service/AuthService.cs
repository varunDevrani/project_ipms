using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using IPMS.BAL.IService;
using IPMS.DAL.IRepository;
using IPMS.DTO.Dtos;
using IPMS.DTO.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;


public class AuthService : IAuthService
{

    private readonly IAuthRepository _repository;
    private readonly IConfiguration _config;

    private readonly PasswordHasher<User> _PasswordHasher = new();

    private readonly string DummyPasswordHash;

    

    public AuthService(
    IAuthRepository repository,
    IConfiguration config)
{
    _repository = repository;
    _config = config;

    DummyPasswordHash =
        _PasswordHasher.HashPassword(
            null!,
            "correct horse battery staple"
        );
}



    public async Task<UserDto> RegisterAsync(
        AuthSignupDto payload)
    {

        if(payload.Password != payload.PasswordConfirm)
            throw new Exception(
                "Password mismatch"
            );


        bool exists =
            await _repository.UserExistsAsync(
                payload.Email,
                payload.PhoneNumber
            );


        if(exists)
            throw new Exception(
                "User already exists"
            );



        User user = new()
        {
            FirstName = payload.FirstName,
            MiddleName = payload.MiddleName,
            LastName = payload.LastName,
            Email = payload.Email,
            PhoneNumber = payload.PhoneNumber,
            PasswordHash =
                _PasswordHasher.HashPassword(
                    null!,
                    payload.Password
                )
        };


        await _repository.AddUserAsync(user);

        await _repository.SaveChangesAsync();



        Role role =
            await _repository.GetRoleByNameAsync(
                "Customer"
            )
            ?? throw new Exception(
                "Customer role missing"
            );


        await _repository.AddUserRoleAsync(
            new UserRole
            {
                UserId=user.Id,
                RoleId=role.Id
            }
        );


        await _repository.SaveChangesAsync();



        return new UserDto
        {
            FirstName=user.FirstName,
            MiddleName=user.MiddleName,
            LastName=user.LastName,
            Email=user.Email,
            PhoneNumber=user.PhoneNumber,
            CreatedAt=user.CreatedAt,
            UpdatedAt=user.UpdatedAt
        };

    }

    public async Task<TokenDto> LoginAsync(AuthLoginDto payload)
{
    User? user = await _repository.GetUserByEmailAsync(payload.Email);

    if (user is null)
    {
        _PasswordHasher.VerifyHashedPassword(
            null!,
            DummyPasswordHash,
            payload.Password
        );

        throw new UnauthorizedAccessException(
            "Invalid email or password"
        );
    }


    PasswordVerificationResult result =
        _PasswordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            payload.Password
        );


    if(result == PasswordVerificationResult.Failed)
    {
        throw new UnauthorizedAccessException(
            "Invalid email or password"
        );
    }


    TokenFamily family = new()
    {
        UserId = user.Id
    };


    await _repository.AddTokenFamilyAsync(family);
    await _repository.SaveChangesAsync();



    string refreshTokenRaw =
        Convert.ToBase64String(
            RandomNumberGenerator.GetBytes(64)
        );


    string refreshTokenHash =
        Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(refreshTokenRaw)
            )
        );


    RefreshToken refreshToken = new()
    {
        TokenHash = refreshTokenHash,
        ExpiresAt = DateTimeOffset.UtcNow.AddDays(1),
        FamilyId = family.Id
    };


    await _repository.AddRefreshTokenAsync(refreshToken);
    await _repository.SaveChangesAsync();


    return new TokenDto
    {
        AccessToken = CreateToken(user, family.Id),
        RefreshToken = refreshTokenRaw
    };
}

public async Task<TokenDto> RefreshAsync(
    RefreshTokenDto payload)
{
    string refreshTokenHash =
        Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(payload.Token)
            )
        );


    RefreshToken? refreshToken =
        await _repository.GetRefreshTokenAsync(
            refreshTokenHash
        );


    if(refreshToken is null)
    {
        throw new UnauthorizedAccessException(
            "Invalid refresh token"
        );
    }


    if(refreshToken.ExpiresAt <= DateTimeOffset.UtcNow)
    {
        throw new UnauthorizedAccessException(
            "Refresh token expired"
        );
    }



    TokenFamily? family =
        await _repository.GetTokenFamilyAsync(
            refreshToken.FamilyId
        );


    if(family is null)
    {
        throw new UnauthorizedAccessException(
            "Invalid token family"
        );
    }



    if(family.RevokedAt is not null)
    {
        throw new UnauthorizedAccessException(
            "Session expired"
        );
    }



    if(refreshToken.UsedAt is not null)
    {
        family.RevokedAt =
            DateTimeOffset.UtcNow;


        // await _repository.RevokeRefreshTokensAsync(
        //     family.Id
        // );


        await _repository.SaveChangesAsync();


        throw new UnauthorizedAccessException(
            "Refresh token reuse detected"
        );
    }



    refreshToken.UsedAt =
        DateTimeOffset.UtcNow;


    refreshToken.UpdatedAt =
        DateTimeOffset.UtcNow;



    User? user =
        await _repository.GetUserByIdAsync(
            family.UserId
        );


    if(user is null)
    {
        throw new UnauthorizedAccessException(
            "User not found"
        );
    }



    string newRefreshTokenRaw =
        Convert.ToBase64String(
            RandomNumberGenerator.GetBytes(64)
        );


    string newRefreshTokenHash =
        Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    newRefreshTokenRaw
                )
            )
        );



    RefreshToken newRefreshToken = new()
    {
        TokenHash = newRefreshTokenHash,
        FamilyId = family.Id,
        ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
    };


    await _repository.AddRefreshTokenAsync(
        newRefreshToken
    );


    await _repository.SaveChangesAsync();



    return new TokenDto
    {
        AccessToken = CreateToken(
            user,
            family.Id
        ),

        RefreshToken = newRefreshTokenRaw
    };
}

public async Task LogoutAsync(
    RefreshTokenDto payload)
{

    string refreshTokenHash =
        Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(payload.Token)
            )
        );


    RefreshToken? refreshToken =
        await _repository.GetRefreshTokenAsync(
            refreshTokenHash
        );


    if(refreshToken is null)
    {
        return;
    }



    TokenFamily? family =
        await _repository.GetTokenFamilyAsync(
            refreshToken.FamilyId
        );


    if(family is null)
    {
        return;
    }



    refreshToken.UsedAt =
        DateTimeOffset.UtcNow;


    refreshToken.UpdatedAt =
        DateTimeOffset.UtcNow;



    family.RevokedAt =
        DateTimeOffset.UtcNow;


    family.UpdatedAt =
        DateTimeOffset.UtcNow;



    await _repository.SaveChangesAsync();
}

private string CreateToken(User user, Guid familyId)
{
    List<System.Security.Claims.Claim> claims =
    [
        new System.Security.Claims.Claim(
            ClaimTypes.NameIdentifier,
            user.Id.ToString()
        ),

        new System.Security.Claims.Claim(
            ClaimTypes.Name,
            user.Email
        ),

        new System.Security.Claims.Claim(
            ClaimTypes.Sid,
            familyId.ToString()
        )
    ];


    var key =
        new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                _config.GetValue<string>(
                    "AppSettings:Token"
                )!
            )
        );


    var creds =
        new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha512
        );


    var token =
        new JwtSecurityToken(
            issuer:
                _config.GetValue<string>(
                    "AppSettings:Issuer"
                ),

            audience:
                _config.GetValue<string>(
                    "AppSettings:Audience"
                ),

            claims: claims,

            expires:
                DateTime.UtcNow.AddDays(1),

            signingCredentials: creds
        );


    return new JwtSecurityTokenHandler()
        .WriteToken(token);
}

}