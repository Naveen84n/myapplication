# SQL Server JWT Authentication - Complete Implementation Guide

## Table of Contents

1. [Overview](#overview)
2. [Architecture](#architecture)
3. [Database Setup](#database-setup)
4. [Configuration](#configuration)
5. [API Endpoints](#api-endpoints)
6. [Security Implementation](#security-implementation)
7. [Usage Examples](#usage-examples)
8. [Troubleshooting](#troubleshooting)
9. [FAQ](#faq)

---

## Overview

This application now supports **two authentication methods**:

1. **Azure AD** (Default) - Enterprise authentication using Azure Entra ID
2. **SQL Server JWT** (New) - Local JWT token generation using SQL Server for user storage

You can switch between them by changing a single configuration value.

### Key Features

✅ **Bcrypt Password Hashing** - Industry-standard password hashing with work factor 12
✅ **Configurable Token Expiration** - Flexible TTL (Time-To-Live) policies
✅ **User Management** - Register and login endpoints
✅ **Password Security** - Automatic rehashing when security policies update
✅ **Token Validation** - Full JWT validation with issuer, audience, and lifetime checks
✅ **Azure Key Vault Integration** - Secure secret key storage
✅ **EF Core Migrations** - Database schema management

---

## Architecture

### Authentication Flow

```
┌─────────────────────────────────────────────────────────────┐
│                   Configuration (appsettings.json)          │
│                  Authentication:AuthType                     │
└─────────────────────────────────────────────────────────────┘
		   │
		   ├──> "AzureAd" ──────────────────┐
		   │                                │
		   └──> "SqlServer" ────────────────┤
											│
											▼
							┌───────────────────────┐
							│   JWT Bearer Handler   │
							│   (Token Validation)   │
							└───────────────────────┘
									│
					┌───────────────┴────────────────┐
					│                                │
		   ▼────────────────────┐          ▼─────────────────┐
	┌─────────────────────────┐│   ┌──────────────────────────┐
	│  Azure Token Service    ││   │  SQL Server Token Service │
	│  (Azure Entra ID)       ││   │  (JWT Generation)        │
	└─────────────────────────┘│   └──────────────────────────┘
							  │          │
							  │     ▼─────────────
							  │    ▼─────────────┐
							  │   SQL Database   │
							  │   User Table     │
							  │   └──────────────┘
```

### Component Interaction

1. **AuthenticationOptions** - Determines which auth method to use
2. **SqlServerTokenService** - Generates and validates JWT tokens
3. **PasswordHasher** - Hashes and verifies passwords
4. **ApplicationDbContext** - Manages User entity in database
5. **TokenController** - Exposes registration and login endpoints

---

## Database Setup

### Apply EF Core Migration

The migration creates the User table. Run this command:

```powershell
# Option 1: Using dotnet-ef CLI
cd C:\Users\Naveen\source\repos\MyApplication\myapplication
dotnet-ef database update

# Option 2: In Visual Studio
# Tools → NuGet Package Manager → Package Manager Console
# Update-Database
```

### User Table Schema

```sql
CREATE TABLE [User] (
	[UserId] INT IDENTITY(1,1) PRIMARY KEY,
	[Username] NVARCHAR(100) NOT NULL UNIQUE,
	[Email] NVARCHAR(255) UNIQUE,
	[PasswordHash] NVARCHAR(MAX) NOT NULL,
	[FullName] NVARCHAR(200),
	[IsActive] BIT NOT NULL DEFAULT 1,
	[CreatedAt] DATETIME2 NOT NULL,
	[LastPasswordChangedAt] DATETIME2,
	[LastLoginAt] DATETIME2,
	[Roles] NVARCHAR(500)

	INDEX IX_User_Username UNIQUE (Username),
	INDEX IX_User_Email (Email)
);
```

### Field Descriptions

| Field | Type | Purpose |
|-------|------|---------|
| UserId | INT | Primary key, auto-increment |
| Username | NVARCHAR(100) | Unique username for login |
| Email | NVARCHAR(255) | Optional, unique email address |
| PasswordHash | NVARCHAR(MAX) | Bcrypt hash (never store plain text!) |
| FullName | NVARCHAR(200) | User's display name |
| IsActive | BIT | Whether user can login |
| CreatedAt | DATETIME2 | Account creation timestamp |
| LastPasswordChangedAt | DATETIME2 | Password change tracking |
| LastLoginAt | DATETIME2 | Last successful login time |
| Roles | NVARCHAR(500) | Comma-separated role list |

---

## Configuration

### appsettings.json Setup

```json
{
  "Authentication": {
	"AuthType": "SqlServer",  // Switch to "AzureAd" to use Azure AD
	"SqlServerJwt": {
	  "SecretKey": "your-secret-key-from-azure-keyvault",
	  "Issuer": "MyApplication",
	  "Audience": "MyApplicationAPI",
	  "ExpirationMinutes": 60,
	  "ClockSkewMinutes": 1
	}
  },
  "ConnectionStrings": {
	"MyAppConnectionstring": "Server=...;Database=Naveen;..."
  },
  "KeyVault": {
	"VaultUri": "https://myapplication-keyvault.vault.azure.net/"
  }
}
```

### Configuration Options Explained

```json
{
  "AuthType": {
	"description": "Which authentication method to use",
	"values": ["AzureAd", "SqlServer"],
	"default": "AzureAd"
  },
  "SqlServerJwt": {
	"SecretKey": {
	  "description": "Secret key for signing JWT tokens (minimum 32 characters)",
	  "recommendation": "Store in Azure Key Vault, not in appsettings.json",
	  "example": "your-base64-encoded-32-character-key-here"
	},
	"Issuer": {
	  "description": "Token issuer claim",
	  "recommendation": "Use your application name",
	  "default": "MyApplication"
	},
	"Audience": {
	  "description": "Token audience claim",
	  "recommendation": "Use your API name",
	  "default": "MyApplicationAPI"
	},
	"ExpirationMinutes": {
	  "description": "Access token lifetime",
	  "min": 1,
	  "max": "unlimited",
	  "recommended": "15-60 minutes",
	  "default": 60
	},
	"ClockSkewMinutes": {
	  "description": "Grace period for token validation (handles clock drift)",
	  "default": 1
	}
  }
}
```

---

## API Endpoints

### Register User (SQL Server Auth Only)

**POST** `/token/sqlserver/register`

**Request:**
```json
{
  "username": "john.doe",
  "password": "SecurePassword123!",
  "email": "john@example.com",
  "fullName": "John Doe"
}
```

**Response (201):**
```json
{
  "message": "User registered successfully",
  "userId": 1,
  "username": "john.doe"
}
```

**Error Responses:**
- `400 Bad Request` - Invalid input, user exists, or auth not enabled
- `500 Internal Error` - Database or registration error

### Login & Get Token (SQL Server Auth Only)

**POST** `/token/sqlserver/login`

**Request:**
```json
{
  "username": "john.doe",
  "password": "SecurePassword123!"
}
```

**Response (200):**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "tokenType": "Bearer",
  "expiresIn": 3600,
  "message": "Login successful. Copy the accessToken value into Swagger Authorize dialog."
}
```

**Error Responses:**
- `401 Unauthorized` - Invalid credentials
- `400 Bad Request` - SQL Server auth not enabled
- `500 Internal Error` - Login error

### Get Token (Azure AD Only)

**GET** `/token/get-token`

**Response (200):**
```json
{
  "accessToken": "eyJ0eXAiOiJKV1QiLCJhbGc...",
  "tokenType": "Bearer",
  "expiresIn": 3600,
  "message": "Token acquired successfully..."
}
```

---

## Security Implementation

### Password Hashing with Bcrypt

The application uses BCrypt.Net-Next for password hashing:

```csharp
// Hashing a password
string plainPassword = "MyPassword123!";
string hash = PasswordHasher.HashPassword(plainPassword);
// Result: $2a$12$... (60 characters, salted and hashed)

// Verifying a password
bool isValid = PasswordHasher.VerifyPassword("MyPassword123!", hash);
// Returns: true or false
```

### Why Bcrypt?

| Feature | Bcrypt | SHA-256 | MD5 |
|---------|--------|---------|-----|
| **Salted** | ✅ Yes | ❌ No | ❌ No |
| **Work Factor** | ✅ Adjustable | ❌ Fixed | ❌ Fixed |
| **Future Proof** | ✅ Can increase work factor | ❌ Same speed forever | ❌ Same speed forever |
| **Industry Use** | ✅ Recommended | ⚠️ Older apps | ❌ Legacy only |

### Work Factor Explanation

Bcrypt uses a "work factor" to make cracking harder:

```
Work Factor 8:  ~40ms to hash (OLD - too fast!)
Work Factor 10: ~100ms to hash
Work Factor 12: ~250ms to hash (Current Setting)
Work Factor 14: ~1 second to hash
```

**Why 12?** It's fast enough for user logins (~0.25s) but slow enough to prevent brute force attacks.

### Token Expiration Policy

Configure token TTL in `TokenExpirationPolicy`:

```csharp
public class TokenExpirationPolicy
{
	public int AccessTokenExpirationMinutes { get; set; } = 60;  // 1 hour
	public int RefreshTokenExpirationDays { get; set; } = 7;     // 1 week
	public bool UseAbsoluteExpiration { get; set; } = true;      // Expire after time, not activity
}
```

**Security Trade-offs:**

- **Short Expiration (15 min)** ✅ Secure, ❌ Frequent logins
- **Medium Expiration (60 min)** ✅ Good balance
- **Long Expiration (24h)** ❌ Less secure, ✅ Fewer logins

**Recommendation:** 60 minutes for most applications

---

## Usage Examples

### Example 1: Register a User via API

```bash
# Using curl
curl -X POST http://localhost:5000/token/sqlserver/register \
  -H "Content-Type: application/json" \
  -d '{
	"username": "alice",
	"password": "SecurePassword123",
	"email": "alice@example.com",
	"fullName": "Alice Smith"
  }'

# Response:
# {
#   "message": "User registered successfully",
#   "userId": 1,
#   "username": "alice"
# }
```

### Example 2: Login and Get Token

```bash
curl -X POST http://localhost:5000/token/sqlserver/login \
  -H "Content-Type: application/json" \
  -d '{
	"username": "alice",
	"password": "SecurePassword123"
  }'

# Response:
# {
#   "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
#   "tokenType": "Bearer",
#   "expiresIn": 3600,
#   "message": "Login successful..."
# }
```

### Example 3: Use Token to Call Protected API

```bash
TOKEN="eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."

curl -X GET http://localhost:5000/api/countries \
  -H "Authorization: Bearer $TOKEN"
```

### Example 4: Switch Authentication Methods

```json
// appsettings.json
{
  "Authentication": {
	"AuthType": "SqlServer"  // Change to "AzureAd" for Azure AD
  }
}
```

---

## Troubleshooting

### Issue: "User already exists"

**Cause:** Trying to register with existing username

**Solution:**
```powershell
# Use a different username
# Or delete the user from database:
DELETE FROM [User] WHERE Username = 'john.doe'
```

### Issue: "Invalid username or password" (even with correct password)

**Cause:** 
1. User doesn't exist
2. User is marked inactive (IsActive = 0)
3. Password was changed externally

**Solution:**
```sql
-- Check user exists
SELECT * FROM [User] WHERE Username = 'john.doe'

-- Check user is active
UPDATE [User] SET IsActive = 1 WHERE Username = 'john.doe'

-- Re-register if needed
```

### Issue: "Token validation failed"

**Cause:**
1. SecretKey doesn't match (was changed)
2. Token is expired
3. Issuer/Audience mismatch

**Solution:**
```json
{
  "SqlServerJwt": {
	"SecretKey": "MUST_MATCH_TOKEN_GENERATION_KEY",
	"Issuer": "MyApplication",
	"Audience": "MyApplicationAPI",
	"ExpirationMinutes": 60
  }
}
```

### Issue: "SQL Server authentication is not enabled"

**Cause:** `AuthType` is set to "AzureAd" instead of "SqlServer"

**Solution:**
```json
{
  "Authentication": {
	"AuthType": "SqlServer"  // Must be exactly "SqlServer" (case-insensitive)
  }
}
```

### Issue: Migration not found or fails

**Cause:** EF Core tools not installed or database connection invalid

**Solution:**
```powershell
# Install EF Core tools
dotnet tool install --global dotnet-ef

# Verify connection string
dotnet-ef dbcontext info

# Update database
dotnet-ef database update --project myapplication.csproj
```

---

## FAQ

### Q: Can I use both authentication methods simultaneously?

**A:** No. The application uses one method at a time based on `AuthType` configuration. You must change the config and restart the app to switch methods.

### Q: Can I migrate users from Azure AD to SQL Server?

**A:** Yes, but you need to:
1. Export user information from Azure AD
2. Create new accounts in SQL Server database
3. Have users reset passwords (you don't have their plain passwords)

### Q: What if I forget the SecretKey?

**A:** All tokens generated with that key become invalid. Users must log in again with the new key.

### Q: Can I use refresh tokens?

**A:** The infrastructure is in place (`TokenExpirationPolicy.EnableRefreshTokens`), but refresh token endpoints haven't been implemented yet. Current implementation requires re-login when token expires.

### Q: How do I add more user fields (address, phone, etc.)?

**A:** 
1. Add properties to the `User` model
2. Create a new EF Core migration: `dotnet-ef migrations add AddUserFields`
3. Run `dotnet-ef database update`

### Q: Is the password in transit encrypted?

**A:** Yes, if you use HTTPS (recommended). The entire request/response is encrypted.

### Q: Can I change the work factor for Bcrypt?

**A:** Yes, modify `PasswordHasher.HashPassword()` method:
```csharp
BCrypt.Net.BCrypt.HashPassword(password, workFactor: 14);  // Default is 12
```

### Q: How do I audit user logins?

**A:** The `LastLoginAt` field is automatically updated. Query it:
```sql
SELECT Username, LastLoginAt FROM [User] ORDER BY LastLoginAt DESC
```

### Q: Can I disable password logins and use single sign-on?

**A:** Yes, remove the login endpoints and use Azure AD authentication instead, which supports SSO via Azure.

---

## Next Steps

1. **Apply the database migration** - See Database Setup section
2. **Configure Azure Key Vault** - See AZURE_KEYVAULT_SETUP.md
3. **Register a test user** - Use the register API endpoint
4. **Test token generation** - Use the login API endpoint
5. **Test protected endpoints** - Use the token with other APIs
6. **Configure roles and permissions** - Build auth policies using roles
7. **Set up logging** - Monitor authentication events

---

## Related Documentation

- [AZURE_KEYVAULT_SETUP.md](./AZURE_KEYVAULT_SETUP.md) - Securing secrets in Azure Key Vault
- [Bcrypt Best Practices](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html)
- [JWT Security](https://tools.ietf.org/html/rfc7519)
- [OWASP Authentication](https://owasp.org/www-community/attacks/Authentication)
