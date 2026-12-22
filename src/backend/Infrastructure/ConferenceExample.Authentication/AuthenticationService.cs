using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ConferenceExample.Authentication.ValueObjects.Ids;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace ConferenceExample.Authentication;

public partial class AuthenticationService(
    IUserRepository userRepository,
    JwtSettings jwtSettings,
    ILogger<AuthenticationService> logger
) : IAuthenticationService
{
    public async Task<AuthenticationResult> Register(string email, string password, UserRole role)
    {
        var invalid = RegistrationRules.Validate(email, password);
        if (invalid is not null)
        {
            LogRegistrationInvalid(logger, invalid.Code);
            return new AuthenticationResult(false, null, invalid.Message, ErrorCode: invalid.Code);
        }

        // Check if user already exists
        var existingUser = await userRepository.GetByEmail(email);
        if (existingUser is not null)
        {
            LogRegistrationRefusedEmailTaken(logger);
            return new AuthenticationResult(
                false,
                null,
                "User already exists",
                ErrorCode: AuthenticationErrorCodes.EmailAlreadyRegistered
            );
        }

        // Create new user
        var user = new User
        {
            Id = new UserId(GuidV7.NewGuid()),
            Email = email,
            PasswordHash = HashPassword(password),
            Role = role,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        await userRepository.Add(user);
        LogRegistered(logger, user.Id.Value.Value, user.Role);

        // Generate JWT token
        var token = GenerateJwtToken(user);

        return new AuthenticationResult(true, token, null);
    }

    public async Task<AuthenticationResult> Login(string email, string password)
    {
        var user = await userRepository.GetByEmail(email);
        if (user is null)
        {
            LogLoginFailedUnknownAccount(logger);
            return new AuthenticationResult(
                false,
                null,
                "Invalid credentials",
                ErrorCode: AuthenticationErrorCodes.InvalidCredentials
            );
        }

        if (!VerifyPassword(password, user.PasswordHash))
        {
            LogLoginFailedWrongPassword(logger, user.Id.Value.Value);
            return new AuthenticationResult(
                false,
                null,
                "Invalid credentials",
                ErrorCode: AuthenticationErrorCodes.InvalidCredentials
            );
        }

        var token = GenerateJwtToken(user);
        LogLoggedIn(logger, user.Id.Value.Value, user.Role);

        return new AuthenticationResult(true, token, null);
    }

    // The log never carries an e-mail address, a password or a token: an account is identified
    // by its id, and an unknown account is not identified at all.
    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} registered as {Role}")]
    private static partial void LogRegistered(ILogger logger, Guid userId, UserRole role);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Registration refused, invalid input: {ErrorCode}"
    )]
    private static partial void LogRegistrationInvalid(ILogger logger, string? errorCode);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Registration refused: the e-mail address is already registered"
    )]
    private static partial void LogRegistrationRefusedEmailTaken(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} logged in as {Role}")]
    private static partial void LogLoggedIn(ILogger logger, Guid userId, UserRole role);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Login failed: no account for the given e-mail address"
    )]
    private static partial void LogLoginFailedUnknownAccount(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Login failed for user {UserId}: wrong password"
    )]
    private static partial void LogLoginFailedWrongPassword(ILogger logger, Guid userId);

    private string GenerateJwtToken(User user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.Value.Value.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, GuidV7.NewGuid().Value.ToString()),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtSettings.Issuer,
            audience: jwtSettings.Audience,
            claims: claims,
            expires: DateTimeOffset.UtcNow.AddHours(jwtSettings.ExpirationHours).UtcDateTime,
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string HashPassword(string password)
    {
        // Simple SHA256 hash - not production-ready, but sufficient for demo
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(bytes);
    }

    private static bool VerifyPassword(string password, string hash)
    {
        var computedHash = HashPassword(password);
        return computedHash == hash;
    }
}
