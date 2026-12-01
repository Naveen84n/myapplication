using BCrypt.Net;

namespace myapplication.Services;

/// <summary>
/// Password hashing utility using Bcrypt for secure credential storage
/// </summary>
public sealed class PasswordHasher
{
    /// <summary>
    /// Hashes a plaintext password using Bcrypt
    /// Uses work factor 12 for balance between security and performance
    /// </summary>
    /// <param name="password">The plaintext password to hash</param>
    /// <returns>The salted and hashed password</returns>
    /// <exception cref="ArgumentNullException">When password is null or empty</exception>
    public static string HashPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentNullException(nameof(password), "Password cannot be null or empty");

        if (password.Length < 8)
            throw new ArgumentException("Password must be at least 8 characters long", nameof(password));

        // Bcrypt with work factor 12 (recommended for 2024)
        // Higher = more secure but slower (takes seconds to hash)
        // Lower = faster but less secure
        return BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
    }

    /// <summary>
    /// Verifies a plaintext password against a Bcrypt hash
    /// </summary>
    /// <param name="password">The plaintext password to verify</param>
    /// <param name="hash">The Bcrypt hash to compare against</param>
    /// <returns>True if password matches the hash, false otherwise</returns>
    /// <exception cref="ArgumentNullException">When password or hash is null</exception>
    public static bool VerifyPassword(string password, string hash)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentNullException(nameof(password), "Password cannot be null or empty");

        if (string.IsNullOrWhiteSpace(hash))
            throw new ArgumentNullException(nameof(hash), "Hash cannot be null or empty");

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (SaltParseException)
        {
            // Hash is not a valid Bcrypt hash
            return false;
        }
    }

    /// <summary>
    /// Checks if a Bcrypt hash needs to be rehashed due to algorithm updates
    /// </summary>
    /// <param name="hash">The Bcrypt hash to check</param>
    /// <param name="currentWorkFactor">Current work factor (default 12)</param>
    /// <returns>True if hash should be rehashed with current settings</returns>
    public static bool NeedsRehash(string hash, int currentWorkFactor = 12)
    {
        if (string.IsNullOrWhiteSpace(hash))
            return true;

        try
        {
            // Extract work factor from hash (format: $2a$12$...)
            var hashWorkFactor = int.Parse(hash.Substring(4, 2));
            return hashWorkFactor < currentWorkFactor;
        }
        catch
        {
            // If we can't parse, assume needs rehash
            return true;
        }
    }
}
