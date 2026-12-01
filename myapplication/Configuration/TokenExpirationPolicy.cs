namespace myapplication.Configuration;

/// <summary>
/// Token expiration policy configuration for managing token TTL (Time-To-Live)
/// </summary>
public class TokenExpirationPolicy
{
    /// <summary>
    /// Access token expiration time in minutes (default: 60 minutes = 1 hour)
    /// Shorter TTL = more secure but user logs out frequently
    /// Recommended: 15-60 minutes
    /// </summary>
    public int AccessTokenExpirationMinutes { get; set; } = 60;

    /// <summary>
    /// Refresh token expiration time in days (default: 7 days)
    /// Used to get new access tokens without re-logging in
    /// Recommended: 7-30 days
    /// </summary>
    public int RefreshTokenExpirationDays { get; set; } = 7;

    /// <summary>
    /// Whether to support refresh tokens
    /// If false, users must log in again after token expires
    /// </summary>
    public bool EnableRefreshTokens { get; set; } = true;

    /// <summary>
    /// Whether to allow absolute expiration (token expires regardless of activity)
    /// vs sliding expiration (token extends on each request)
    /// Recommended: true (absolute expiration)
    /// </summary>
    public bool UseAbsoluteExpiration { get; set; } = true;

    /// <summary>
    /// Maximum slidingexpiration window in minutes (if sliding expiration enabled)
    /// Prevents cookie from extending indefinitely
    /// </summary>
    public int MaxSlidingExpirationMinutes { get; set; } = 1440; // 24 hours

    /// <summary>
    /// Get access token expiration as TimeSpan
    /// </summary>
    public TimeSpan GetAccessTokenExpiration() => TimeSpan.FromMinutes(AccessTokenExpirationMinutes);

    /// <summary>
    /// Get refresh token expiration as TimeSpan
    /// </summary>
    public TimeSpan GetRefreshTokenExpiration() => TimeSpan.FromDays(RefreshTokenExpirationDays);

    /// <summary>
    /// Get absolute expiration time from now
    /// </summary>
    public DateTime GetAccessTokenAbsoluteExpiration() => DateTime.UtcNow.AddMinutes(AccessTokenExpirationMinutes);

    /// <summary>
    /// Get absolute expiration time for refresh token
    /// </summary>
    public DateTime GetRefreshTokenAbsoluteExpiration() => DateTime.UtcNow.AddDays(RefreshTokenExpirationDays);
}
