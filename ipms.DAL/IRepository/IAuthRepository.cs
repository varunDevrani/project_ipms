using IPMS.DTO.Entities;


namespace IPMS.DAL.IRepository;

public interface IAuthRepository
{
    Task<User?> GetUserByEmailAsync(string email);

    Task<bool> UserExistsAsync(
        string email,
        string phoneNumber
    );

    Task<Role?> GetRoleByNameAsync(string name);

    Task AddUserAsync(User user);

    Task AddUserRoleAsync(UserRole userRole);

    Task AddTokenFamilyAsync(TokenFamily family);

    Task AddRefreshTokenAsync(RefreshToken refreshToken);

    Task<RefreshToken?> GetRefreshTokenAsync(
        string tokenHash
    );

    Task<TokenFamily?> GetTokenFamilyAsync(
        Guid familyId
    );

    Task<User?> GetUserByIdAsync(
        Guid userId
    );

    Task SaveChangesAsync();
}