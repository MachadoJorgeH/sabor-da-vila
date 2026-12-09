using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SaborDaVila.Api.Database;

namespace SaborDaVila.Api.Auth;

public class AuthService(UserRepository repository, DbSessionFactory db, IOptions<JwtOptions> jwtOptions)
{
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("dummy-password-for-timing");

    private readonly JwtOptions _jwtOptions = jwtOptions.Value;

    public async Task<LoginResult> LoginAsync(LoginInput input)
    {
        var user = await repository.GetByEmailAsync(EmailAddress.Normalize(input.Email ?? ""));
        var passwordMatches = BCrypt.Net.BCrypt.Verify(input.Password ?? "", user?.PasswordHash ?? DummyHash);

        if (user is null || !passwordMatches)
            throw new InvalidCredentialsException();

        var (token, expiresAt) = GenerateToken(user);
        return new LoginResult(token, expiresAt, new UserInfo(user.Id, user.Email, user.Name, user.Role));
    }

    public async Task<User> CreateUserAsync(string email, string password, string name, string role)
    {
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);

        await using var session = await db.BeginAsync();
        var user = await repository.CreateAsync(session, EmailAddress.Normalize(email), passwordHash, name, role);
        await session.CommitAsync();
        return user;
    }

    private (string Token, DateTime ExpiresAt) GenerateToken(User user)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_jwtOptions.ExpirationMinutes);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new("role", user.Role),
            new("name", user.Name)
        ];

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
