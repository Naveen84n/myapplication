namespace myapplication.Models;

/// <summary>
/// User entity for SQL Server-based JWT authentication
/// </summary>
public class User
{
    /// <summary>
    /// Unique identifier for the user
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Username for login (must be unique)
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Email address (optional but recommended)
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Hashed password (using PBKDF2 or bcrypt recommended)
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Full name of the user
    /// </summary>
    public string? FullName { get; set; }

    /// <summary>
    /// Indicates whether the user account is active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Date and time when the user was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Date and time of last password change
    /// </summary>
    public DateTime? LastPasswordChangedAt { get; set; }

    /// <summary>
    /// Date and time of last login
    /// </summary>
    public DateTime? LastLoginAt { get; set; }

    /// <summary>
    /// Comma-separated list of roles assigned to this user
    /// </summary>
    public string? Roles { get; set; }
}
