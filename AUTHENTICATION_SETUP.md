# SQL Server JWT Authentication - Complete Setup & FAQ

## Quick Start

### 1️⃣ Apply Database Migration

```powershell
cd C:\Users\Naveen\source\repos\MyApplication\myapplication
dotnet-ef database update
```

### 2️⃣ Switch Authentication in appsettings.json

```json
{
  "Authentication": {
	"AuthType": "SqlServer"  // Changed from "AzureAd"
  }
}
```

### 3️⃣ Register a User

```bash
curl -X POST https://localhost:5001/token/sqlserver/register \
  -H "Content-Type: application/json" \
  -d '{
	"username": "testuser",
	"password": "TestPassword123!",
	"email": "test@example.com",
	"fullName": "Test User"
  }'
```

### 4️⃣ Get Token

```bash
curl -X POST https://localhost:5001/token/sqlserver/login \
  -H "Content-Type: application/json" \
  -d '{
	"username": "testuser",
	"password": "TestPassword123!"
  }'
```

### 5️⃣ Use Token in Swagger

1. Click "Authorize" button in Swagger UI
2. Copy the `accessToken` value (without "Bearer" prefix)
3. Paste into the authorization field
4. Call any protected endpoint

---

## All Your Questions Answered

### ❓ Q: What is backward compatibility and why is it a concern?

**A:** Backward compatibility means "old clients should still work with the new system."

**The Concern:** If you had applications or scripts that were hardcoded to use the Azure AD token endpoint (`/token/get-token`), switching to SQL Server auth could break them because:

1. The Azure AD endpoint (GET `/token/get-token`) expects Azure credentials
2. If you switch auth types, this endpoint might fail
3. Old code can't automatically get SQL Server JWT tokens

**Solution:** The application handles this gracefully:
- ✅ If `AuthType = "AzureAd"`: `/token/get-token` works (Azure AD mode)
- ✅ If `AuthType = "SqlServer"`: `/token/sqlserver/login` and `/token/sqlserver/register` work (SQL Server mode)
- ❌ Mixing both won't work unless you run two instances

**Best Practice:** Don't switch authentication types in production. Choose one and stick with it, OR:
- Run two API instances (one for each auth type), OR
- Support both by checking `AuthType` in middleware (advanced)

---

### ❓ Q: Do I need to create tables in SQL Server?

**A:** No! EF Core migrations automatically create them.

**What Happens:**
1. ✅ You run `dotnet-ef database update`
2. ✅ EF Core executes the migration file (`InitialUserTable.cs`)
3. ✅ Two tables are created:
   - `Country` (already existed)
   - `User` (newly created for authentication)

**Quick Verify:**
```sql
-- In SQL Server
SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'User'
-- Should show 1 row
```

---

### ❓ Q: What is the best password hashing crypto method?

**A:** We're using **Bcrypt** - here's why it's best:

#### Comparison of Password Hashing Methods

| Method | Speed | Saltable | Adaptive | Industry Use | Security | 2024 Rating |
|--------|-------|----------|----------|--------------|----------|-------------|
| **Bcrypt** | ~250ms | ✅ Yes | ✅ Yes | ✅ Industry Standard | ⭐⭐⭐⭐⭐ | **BEST** |
| **Argon2** | ~1s | ✅ Yes | ✅ Yes | ✅ Newest Standard | ⭐⭐⭐⭐⭐ | **Better** |
| **PBKDF2** | ~100ms+ | ✅ Yes | ❌ No | ✅ Government (NIST) | ⭐⭐⭐⭐ | Good |
| **scrypt** | ~1s | ✅ Yes | ✅ Yes | ✅ Some use | ⭐⭐⭐⭐ | Good |
| **SHA-256** | <1ms | ❌ No | ❌ No | ❌ Legacy | ⚠️ Poor | **AVOID** |
| **MD5** | <1ms | ❌ No | ❌ No | ❌ Legacy | ❌ Broken | **NEVER** |

#### Why Bcrypt?

1. **Salted** - Each password gets a unique salt (prevents rainbow tables)
2. **Adaptive** - Can increase "work factor" as computers get faster
3. **Tested** - 20+ years of real-world use in major systems
4. **Industry Standard** - Used by WordPress, Django, Ruby on Rails, Spring Boot
5. **Fast Enough** - Takes ~250ms to hash but slow enough for security

#### The Work Factor Explained

```
Bcrypt Cost = 2^work_factor milliseconds to hash

Work Factor 10 → 2^10 = 1024 = ~100ms
Work Factor 12 → 2^12 = 4096 = ~250ms (OUR SETTING)
Work Factor 14 → 2^14 = 16384 = ~1000ms
```

When computers get faster, we increase the work factor, and old hashes automatically need rehashing.

#### Bcrypt Hash Structure

```
$2a$12$R9h/cIPz0gi.URNN3NStXOLVtPgKcM7t1wgPRvpBp6g/jYKwBk5t.
│  │  │  │                              │
│  │  │  │                              └─ 31 chars = actual hash
│  │  │  └─ salt (22 chars)
│  │  └─ work factor 12 (2^12 iterations = ~250ms)
│  └─ Bcrypt variant ($2a$ = standard)
└─ "$" delimiter
```

**Never Store Plain Text!**
```csharp
❌ BAD:
user.PasswordHash = "MyPassword123";  

✅ GOOD:
user.PasswordHash = PasswordHasher.HashPassword("MyPassword123");
// Result: $2a$12$R9h/cIPz0gi.URNN3NStXOLVtPgKcM7t1wgPRvpBp6g/jYKwBk5t.
```

---

### ❓ Q: How do I securely manage JWT secret keys in Azure Key Vault?

**A:** See [AZURE_KEYVAULT_SETUP.md](./AZURE_KEYVAULT_SETUP.md) for complete guide.

**Quick Summary:**

1. **Create Key Vault**
   ```powershell
   az keyvault create --name myapp-keyvault --resource-group myapp-rg
   ```

2. **Add Secret**
   ```powershell
   $key = [System.Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
   az keyvault secret set --vault-name myapp-keyvault --name "SqlServerJwt--SecretKey" --value $key
   ```

3. **Grant App Access**
   - If in Azure App Service: Enable Managed Identity
   - If local: Run `az login` in PowerShell

4. **appsettings.json** (placeholder only):
   ```json
   {
	 "SqlServerJwt": {
	   "SecretKey": "placeholder-key"
	   // Real key loaded from Key Vault automatically
	 }
   }
   ```

**Why Not in appsettings.json?**
- ❌ Visible in source code
- ❌ Visible in Git history
- ❌ Visible if repository is public
- ❌ Visible if deployed to production
- ❌ Shared with everyone who has code access

---

### ❓ Q: How do I configure token expiration (TTL)?

**A:** Define your TTL policy in appsettings.json:

```json
{
  "Authentication": {
	"AuthType": "SqlServer",
	"SqlServerJwt": {
	  "ExpirationMinutes": 60,       // Access token lifetime
	  "ClockSkewMinutes": 1          // Grace period for validation
	}
  }
}
```

#### TTL Strategy Guide

**Highly Secure (but inconvenient):**
```json
"ExpirationMinutes": 5  // 5 minutes
```
- ✅ Very secure - tokens expire quickly
- ❌ Users must log in every 5 minutes
- ❌ Bad UX for long operations
- **Use for:** Banking, healthcare systems

**Balanced (Recommended):**
```json
"ExpirationMinutes": 60  // 1 hour
```
- ✅ Good security - reasonable token lifetime
- ✅ Good UX - users don't log in too often
- ✅ Reduces stale token issues
- **Use for:** Most business applications (RECOMMENDED)

**Permissive (but less secure):**
```json
"ExpirationMinutes": 480  // 8 hours
```
- ✅ User stays logged in all day
- ❌ Compromised token = 8 hours of access
- ❌ Stale tokens pass validation longer
- **Use for:** Internal-only systems

**Very Permissive (not recommended):**
```json
"ExpirationMinutes": 1440  // 24 hours
```
- ❌ Compromised token = 1 day of access
- ❌ Poor security posture
- ❌ Tokens stay valid after password change
- **Use for:** Demo/dev only

#### Best Practices

1. **Always use TLS/HTTPS** - Tokens sent in plaintext over HTTP are compromise risk #1
2. **Validate on every request** - Don't trust stale tokens
3. **Use short TTL** - 60 minutes is industry standard
4. **Set ClockSkew low** - 1-5 minutes is fine (handles server time drift)
5. **Monitor token usage** - Log all token validations

#### Advanced: Token Refresh Flow (Future)

```csharp
// Login - get long-lived refresh token
POST /token/sqlserver/login
→ AccessToken (60 min)
→ RefreshToken (7 days)

// After access token expires
POST /token/sqlserver/refresh
→ New AccessToken (60 min)
→ Same RefreshToken (still 7 days)

// Only re-login when refresh token expires
```

This pattern is not yet implemented but the infrastructure exists.

---

### ❓ Q: How do I understand JWT Claims and Token Structure?

**A:** JWTs have 3 parts separated by dots:

```
eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9
.eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIiwiaWF0IjoxNTE2MjM5MDIyfQ
.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c
```

#### Part 1: Header (Base64 decoded)
```json
{
  "alg": "HS256",    // Algorithm: HMAC SHA-256
  "typ": "JWT"       // Type: JSON Web Token
}
```

#### Part 2: Payload/Claims (Base64 decoded)
```json
{
  "oid": "1",                          // Object ID (user ID)
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier": "1",
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name": "alice",
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress": "alice@example.com",
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname": "Alice Smith",
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/role": "User",
  "iss": "MyApplication",              // Issuer
  "aud": "MyApplicationAPI",           // Audience
  "exp": 1735400000,                   // Expiration time (Unix timestamp)
  "iat": 1735396400                    // Issued at (Unix timestamp)
}
```

#### Part 3: Signature (HMAC SHA-256)
```
HMACSHA256(
  base64UrlEncode(header) + "." +
  base64UrlEncode(payload),
  "your-secret-key"
)
```

**How Validation Works:**
1. ✅ Verify signature (proves token wasn't tampered with)
2. ✅ Check issuer matches expected value
3. ✅ Check audience matches expected value
4. ✅ Check expiration time hasn't passed
5. ✅ Extract claims and create identity

---

### ❓ Q: How do I add roles and permissions?

**A:** Roles are currently stored as comma-separated strings:

```sql
UPDATE [User] SET Roles = 'Admin,Manager,User' WHERE UserId = 1
```

#### Using Roles in Authorization

```csharp
// In controller
[Authorize(Roles = "Admin")]
[HttpDelete("users/{id}")]
public async Task DeleteUser(int id)
{
	// Only Admin role can call this
}

// Check role in code
if (User.IsInRole("Manager"))
{
	// User has Manager role
}
```

#### Future: Claims-Based Authorization

The token already includes roles as claims:
```json
{
  "role": ["Admin", "Manager", "User"]
}
```

They can be accessed via:
```csharp
var roles = User.FindAll(ClaimTypes.Role);
// → ["Admin", "Manager", "User"]
```

---

### ❓ Q: How do I debug authentication issues?

**A:** Enable detailed logging:

```json
{
  "Logging": {
	"LogLevel": {
	  "Default": "Debug",
	  "Microsoft.AspNetCore": "Debug",
	  "Microsoft.EntityFrameworkCore": "Debug",
	  "myapplication.Services": "Debug",
	  "myapplication.Controllers": "Debug"
	}
  }
}
```

**Common Debug Commands:**

```powershell
# Check user exists
Invoke-SqlCmd -Query "SELECT * FROM [User] WHERE Username = 'alice'" -ConnectionString "Server=...;Database=Naveen;..."

# Check token validation
curl -v -X GET https://localhost:5001/api/countries `
  -H "Authorization: Bearer YOUR_TOKEN"

# Decode JWT token
# Use: https://jwt.io (online tool)
```

---

## Deployment Checklist

### Before Going to Production

- [ ] **Security**
  - [ ] Store SecretKey in Azure Key Vault
  - [ ] Enable HTTPS only (remove HTTP)
  - [ ] Set `RequireHttpsMetadata = true`
  - [ ] Remove demo endpoints (or add authentication to them)

- [ ] **Database**
  - [ ] Run migrations on production database
  - [ ] Verify User table exists
  - [ ] Add database backups
  - [ ] Test disaster recovery

- [ ] **Configuration**
  - [ ] Set `ExpirationMinutes` to 60 or less
  - [ ] Verify Issuer and Audience are correct
  - [ ] Test switching between auth methods
  - [ ] Verify Key Vault access works

- [ ] **Performance**
  - [ ] Load test Bcrypt hashing (~250ms per hash)
  - [ ] Load test token generation
  - [ ] Monitor database performance

- [ ] **Monitoring**
  - [ ] Enable Application Insights logging
  - [ ] Set up alerts for failed logins
  - [ ] Monitor password hash timing
  - [ ] Track token validation errors

- [ ] **Documentation**
  - [ ] Document SecretKey rotation process
  - [ ] Document disaster recovery steps
  - [ ] Update API documentation
  - [ ] Train support team

---

## Troubleshooting Matrix

| Issue | Cause | Solution |
|-------|-------|----------|
| "User already exists" | Username taken | Use different username |
| "Invalid username or password" | Wrong credentials | Verify username/password, check IsActive |
| "Auth type not enabled" | AuthType ≠ "SqlServer" | Change config: `"AuthType": "SqlServer"` |
| "SecretKey must be 32+ chars" | SecretKey too short | Use generated key from Key Vault |
| "Database update failed" | No network to SQL Server | Check connection string |
| "Token validation failed" | Token expired, SecretKey mismatch | Check expiration, verify SecretKey |
| "Permission denied" | User lacks Key Vault access | Grant managed identity permissions |

---

## References & Resources

- 📚 [JWT Official Standard](https://tools.ietf.org/html/rfc7519)
- 🔐 [OWASP Authentication Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html)
- 🔒 [OWASP Password Storage](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html)
- 📖 [Azure Key Vault Docs](https://docs.microsoft.com/azure/key-vault/)
- 🔑 [Bcrypt Official](https://bcrypt.com/)
- 🚀 [ASP.NET Core Security](https://docs.microsoft.com/aspnet/core/security/)

---

## Support

For issues or questions:
1. Check [SQL_SERVER_JWT_AUTH_GUIDE.md](./SQL_SERVER_JWT_AUTH_GUIDE.md)
2. Check [AZURE_KEYVAULT_SETUP.md](./AZURE_KEYVAULT_SETUP.md)
3. Review logs with debug logging enabled
4. Check Application Insights for detailed errors

---

**Last Updated:** 2025-01-28
**Author:** GitHub Copilot
**Version:** 1.0
