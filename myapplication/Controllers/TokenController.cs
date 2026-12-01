using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using myapplication.Configuration;
using myapplication.Data;
using myapplication.Models;
using myapplication.Services;

namespace myapplication.Controllers;

/// <summary>
/// Token endpoint for development and testing only.
/// Issues bearer tokens for Swagger testing without user interaction.
/// Supports both Azure AD and SQL Server JWT authentication.
/// </summary>
[ApiController]
[Route("[controller]")]
[AllowAnonymous]
[Tags("Token")]
public class TokenController(
    IAzureTokenService? azureTokenService,
    ITokenService? sqlServerTokenService,
    ILogger<TokenController> logger,
    ApplicationDbContext dbContext,
    AuthenticationOptions? authOptions) : ControllerBase
{
    /// <summary>
    /// Get a bearer token for API testing.
    /// Uses DefaultAzureCredential to authenticate with Azure.
    /// Token can be used in Swagger Authorize dialog.
    /// </summary>
    /// <remarks>
    /// This endpoint is for development and testing only.
    /// In production, remove this endpoint or restrict access.
    /// 
    /// DefaultAzureCredential will attempt authentication in this order:
    /// 1. Environment variables
    /// 2. Workload identity (if running in Azure Container Instances/AKS)
    /// 3. Managed identity (if running in Azure App Service)
    /// 4. Visual Studio credentials
    /// 5. Azure CLI credentials (requires 'az login')
    /// </remarks>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Object containing the access token and expiration time.</returns>
    /// <response code="200">Token acquired successfully.</response>
    /// <response code="401">Failed to authenticate with Azure.</response>
    [HttpGet("get-token")]
    public async Task<ActionResult<TokenResponse>> GetToken(CancellationToken cancellationToken)
    {
        logger.LogInformation("Token request received. Attempting to acquire access token.");

        try
        {
            if (azureTokenService == null)
                return BadRequest(new { error = "Azure token service is not configured" });

            var token = await azureTokenService.GetAccessTokenAsync(cancellationToken);

            var response = new TokenResponse
            {
                AccessToken = token,
                TokenType = "Bearer",
                ExpiresIn = 3600,
                Message = "Token acquired successfully. Copy the accessToken value into Swagger Authorize dialog."
            };

            logger.LogInformation("Token issued successfully.");

            return Ok(response);
        }
        catch (Azure.Identity.CredentialUnavailableException exception)
        {
            logger.LogError(exception, "No credential available. Ensure you are logged in with 'az login' or have configured DefaultAzureCredential.");
            return Unauthorized(new { error = "No credential available", details = exception.Message });
        }
        catch (Azure.Identity.AuthenticationFailedException exception)
        {
            logger.LogError(exception, "Authentication failed. Check tenant ID, client ID, and permissions.");
            return Unauthorized(new { error = "Authentication failed", details = exception.Message });
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Token request was canceled.");
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unexpected error while acquiring token.");
            return Unauthorized(new { error = "Failed to acquire token", details = exception.Message });
        }
    }

    // ============================================
    // SQL Server JWT Authentication Endpoints
    // ============================================

    /// <summary>
    /// Register a new user for SQL Server JWT authentication
    /// </summary>
    /// <remarks>
    /// Only available when AuthType is set to "SqlServer" in configuration.
    /// Password must be at least 8 characters long.
    /// </remarks>
    /// <param name="request">Registration request with username and password</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Success message with user ID</returns>
    /// <response code="201">User registered successfully</response>
    /// <response code="400">Invalid input or user already exists</response>
    [HttpPost("sqlserver/register")]
    public async Task<ActionResult<object>> RegisterUser([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        logger.LogInformation("User registration request for username: {Username}", request.Username);

        try
        {
            if (authOptions?.AuthType != "SqlServer")
                return BadRequest(new { error = "SQL Server authentication is not enabled" });

            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { error = "Username and password are required" });

            if (request.Password.Length < 8)
                return BadRequest(new { error = "Password must be at least 8 characters long" });

            // Check if user already exists
            var existingUser = await dbContext.Users
                .FirstOrDefaultAsync(u => u.Username.ToLower() == request.Username.ToLower(), cancellationToken);

            if (existingUser != null)
                return BadRequest(new { error = "Username already exists" });

            // Hash password
            var passwordHash = PasswordHasher.HashPassword(request.Password);

            // Create new user
            var newUser = new User
            {
                Username = request.Username,
                Email = request.Email,
                FullName = request.FullName ?? request.Username,
                PasswordHash = passwordHash,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                Roles = "User" // Default role
            };

            dbContext.Users.Add(newUser);
            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformation("User registered successfully: {Username} (ID: {UserId})", newUser.Username, newUser.UserId);

            return CreatedAtAction(nameof(RegisterUser), new
            {
                message = "User registered successfully",
                userId = newUser.UserId,
                username = newUser.Username
            });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Error during user registration");
            return StatusCode(500, new { error = "Registration failed", details = exception.Message });
        }
    }

    /// <summary>
    /// Login and get JWT token using SQL Server authentication
    /// </summary>
    /// <remarks>
    /// Only available when AuthType is set to "SqlServer" in configuration.
    /// Returns JWT token that can be used in subsequent API calls.
    /// </remarks>
    /// <param name="request">Login request with username and password</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>JWT token and token info</returns>
    /// <response code="200">Login successful, token returned</response>
    /// <response code="401">Invalid credentials</response>
    /// <response code="400">SQL Server auth not enabled</response>
    [HttpPost("sqlserver/login")]
    public async Task<ActionResult<TokenResponse>> LoginWithSqlServer([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Login request received for username: {Username}", request.Username);

        try
        {
            if (authOptions?.AuthType != "SqlServer")
                return BadRequest(new { error = "SQL Server authentication is not enabled" });

            if (sqlServerTokenService == null)
                return StatusCode(500, new { error = "SQL Server token service is not configured" });

            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return Unauthorized(new { error = "Username and password are required" });

            // Find user
            var user = await dbContext.Users
                .FirstOrDefaultAsync(u => u.Username.ToLower() == request.Username.ToLower(), cancellationToken);

            if (user == null || !user.IsActive)
            {
                logger.LogWarning("Login attempt for non-existent or inactive user: {Username}", request.Username);
                return Unauthorized(new { error = "Invalid username or password" });
            }

            // Verify password
            if (!PasswordHasher.VerifyPassword(request.Password, user.PasswordHash))
            {
                logger.LogWarning("Failed login attempt for user: {Username} - invalid password", request.Username);
                return Unauthorized(new { error = "Invalid username or password" });
            }

            // Check if password needs rehashing (e.g., after bcrypt strength update)
            if (PasswordHasher.NeedsRehash(user.PasswordHash))
            {
                logger.LogInformation("Rehashing password for user: {Username}", request.Username);
                user.PasswordHash = PasswordHasher.HashPassword(request.Password);
                user.LastPasswordChangedAt = DateTime.UtcNow;
                dbContext.Users.Update(user);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            // Generate JWT token
            var token = sqlServerTokenService.GenerateToken(user);

            logger.LogInformation("Token issued successfully for user: {Username}", user.Username);

            var response = new TokenResponse
            {
                AccessToken = token,
                TokenType = "Bearer",
                ExpiresIn = authOptions.SqlServerJwt?.ExpirationMinutes * 60 ?? 3600,
                Message = "Login successful. Copy the accessToken value into Swagger Authorize dialog."
            };

            return Ok(response);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Error during login");
            return StatusCode(500, new { error = "Login failed", details = exception.Message });
        }
    }
}

/// <summary>
/// Response model for token endpoint.
/// </summary>
public class TokenResponse
{
    /// <summary>
    /// The bearer token. Copy this value to Swagger Authorize dialog without the "Bearer " prefix.
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// Token type (always "Bearer").
    /// </summary>
    public string TokenType { get; set; } = "Bearer";

    /// <summary>
    /// Token lifetime in seconds (approximate).
    /// </summary>
    public int ExpiresIn { get; set; }

    /// <summary>
    /// Usage instructions.
    /// </summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// User registration request for SQL Server JWT authentication
/// </summary>
public class RegisterRequest
{
    /// <summary>
    /// Username (must be unique and will be stored in lowercase)
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Password (minimum 8 characters, will be hashed with Bcrypt)
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Email address (optional)
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Full name (optional, defaults to username if not provided)
    /// </summary>
    public string? FullName { get; set; }
}

/// <summary>
/// User login request for SQL Server JWT authentication
/// </summary>
public class LoginRequest
{
    /// <summary>
    /// Username to authenticate
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Password to authenticate
    /// </summary>
    public string Password { get; set; } = string.Empty;
}
