using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using myapplication.Configuration;
using myapplication.Data;
using myapplication.Models;

namespace myapplication.Services;

/// <summary>
/// Interface for token services (abstraction for different auth methods)
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Generates a JWT token for the specified user
    /// </summary>
    string GenerateToken(User user);

    /// <summary>
    /// Validates a JWT token and returns the claims
    /// </summary>
    ClaimsPrincipal ValidateToken(string token);
}

/// <summary>
/// Token service using SQL Server for user data and local JWT generation/validation
/// </summary>
public sealed class SqlServerTokenService : ITokenService
{
    private readonly SqlServerJwtOptions _options;
    private readonly ApplicationDbContext _dbContext;
    private readonly ILogger<SqlServerTokenService> _logger;
    private readonly TokenValidationParameters _tokenValidationParameters;
    private readonly JwtSecurityTokenHandler _tokenHandler;

    public SqlServerTokenService(
        SqlServerJwtOptions options,
        ApplicationDbContext dbContext,
        ILogger<SqlServerTokenService> logger)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _tokenHandler = new JwtSecurityTokenHandler();

        if (string.IsNullOrWhiteSpace(_options.SecretKey) || _options.SecretKey.Length < 32)
        {
            throw new InvalidOperationException(
                "SqlServerJwt:SecretKey must be configured with at least 32 characters.");
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));

        _tokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key,
            ValidateIssuer = true,
            ValidIssuer = _options.Issuer,
            ValidateAudience = true,
            ValidAudience = _options.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(_options.ClockSkewMinutes)
        };
    }

    /// <summary>
    /// Generates a JWT token for the authenticated user
    /// </summary>
    public string GenerateToken(User user)
    {
        if (user == null)
            throw new ArgumentNullException(nameof(user));

        if (!user.IsActive)
        {
            _logger.LogWarning("Attempt to generate token for inactive user: {UserId}", user.UserId);
            throw new InvalidOperationException("Cannot generate token for inactive user.");
        }

        try
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim("oid", user.UserId.ToString()), // For compatibility with Azure AD claims
            };

            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                claims.Add(new Claim(ClaimTypes.Email, user.Email));
            }

            if (!string.IsNullOrWhiteSpace(user.FullName))
            {
                claims.Add(new Claim(ClaimTypes.GivenName, user.FullName));
            }

            // Add roles as claims
            if (!string.IsNullOrWhiteSpace(user.Roles))
            {
                var roles = user.Roles.Split(',', StringSplitOptions.RemoveEmptyEntries);
                foreach (var role in roles)
                {
                    claims.Add(new Claim(ClaimTypes.Role, role.Trim()));
                }
            }

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(_options.ExpirationMinutes),
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                SigningCredentials = credentials
            };

            var token = _tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = _tokenHandler.WriteToken(token);

            // Update LastLoginAt
            user.LastLoginAt = DateTime.UtcNow;
            _dbContext.Users.Update(user);
            _dbContext.SaveChanges();

            _logger.LogInformation("Token generated successfully for user: {Username}", user.Username);

            return tokenString;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to generate token for user: {Username}", user.Username);
            throw;
        }
    }

    /// <summary>
    /// Validates a JWT token and returns the claims principal
    /// </summary>
    public ClaimsPrincipal ValidateToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new ArgumentNullException(nameof(token));

        try
        {
            var principal = _tokenHandler.ValidateToken(token, _tokenValidationParameters, out SecurityToken validatedToken);

            _logger.LogInformation("Token validated successfully");
            return principal;
        }
        catch (SecurityTokenException exception)
        {
            _logger.LogWarning(exception, "Token validation failed");
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error during token validation");
            throw;
        }
    }
}
