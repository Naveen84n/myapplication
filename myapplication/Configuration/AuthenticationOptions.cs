namespace myapplication.Configuration;

/// <summary>
/// Configuration options for selecting authentication method
/// </summary>
public class AuthenticationOptions
{
    /// <summary>
    /// The authentication type to use: "AzureAd" or "SqlServer"
    /// </summary>
    public string AuthType { get; set; } = "AzureAd";

    /// <summary>
    /// Configuration for SQL Server JWT authentication
    /// </summary>
    public SqlServerJwtOptions? SqlServerJwt { get; set; }
}

/// <summary>
/// SQL Server JWT authentication options
/// </summary>
public class SqlServerJwtOptions
{
    /// <summary>
    /// JWT secret key for signing tokens (should be stored in KeyVault in production)
    /// Minimum 32 characters recommended
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    /// Token issuer (e.g., "MyApplication")
    /// </summary>
    public string Issuer { get; set; } = "MyApplication";

    /// <summary>
    /// Token audience (e.g., "MyApplicationAPI")
    /// </summary>
    public string Audience { get; set; } = "MyApplicationAPI";

    /// <summary>
    /// Token expiration time in minutes (default: 60)
    /// </summary>
    public int ExpirationMinutes { get; set; } = 60;

    /// <summary>
    /// Clock skew for token validation in minutes (default: 1)
    /// </summary>
    public int ClockSkewMinutes { get; set; } = 1;
}
