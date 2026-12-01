# SQL Server JWT Authentication - Quick Reference Card

## 🎯 Configuration Switcher

```json
// appsettings.json

// Option 1: Azure AD (DEFAULT)
{
  "Authentication": {
	"AuthType": "AzureAd"
  }
}

// Option 2: SQL Server JWT (NEW)
{
  "Authentication": {
	"AuthType": "SqlServer",
	"SqlServerJwt": {
	  "SecretKey": "your-32-char-key-from-keyvault",
	  "Issuer": "MyApplication",
	  "Audience": "MyApplicationAPI",
	  "ExpirationMinutes": 60,
	  "ClockSkewMinutes": 1
	}
  }
}
```

---

## 📡 API Endpoints Reference

### SQL Server JWT Endpoints
```
┌─────────────────────────────────────────────────────────────────┐
│ REGISTER USER                                                   │
├─────────────────────────────────────────────────────────────────┤
│ POST   /token/sqlserver/register                                │
│ Body:  { username, password, email?, fullName? }               │
│ Response: { userId, username, message }                        │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│ LOGIN & GET TOKEN                                               │
├─────────────────────────────────────────────────────────────────┤
│ POST   /token/sqlserver/login                                   │
│ Body:  { username, password }                                   │
│ Response: { accessToken, tokenType, expiresIn, message }       │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│ GET TOKEN (Azure AD Only)                                       │
├─────────────────────────────────────────────────────────────────┤
│ GET    /token/get-token                                         │
│ Response: { accessToken, tokenType, expiresIn, message }       │
└─────────────────────────────────────────────────────────────────┘
```

---

## 🔑 Password Requirements

```
Minimum: 8 characters
Example: Admin@12345

✅ Valid:
- MyValue123
- Secure_Pass_456
- P@ssw0rd_123

❌ Invalid:
- 1234 (too short)
- password (no special chars, common)
- abc123 (less than 8 chars)
```

---

## 🛡️ Security Checklist

```
Authentication Setup:
☐ SecretKey 32+ characters
☐ SecretKey in Azure Key Vault (NOT appsettings.json)
☐ Passwords hashed with Bcrypt
☐ HTTPS enabled (no HTTP)
☐ Token expiration set (60 min default)

Database:
☐ Migration applied (dotnet-ef database update)
☐ User table exists
☐ Unique index on Username
☐ Backups enabled

Deployment:
☐ Key Vault accessible from App Service
☐ Managed Identity enabled (for App Service)
☐ Application Insights logging enabled
☐ Error handling configured
```

---

## 🔐 Bcrypt Hash Example

```
Password: MyPassword123

Bcrypt Hash: $2a$12$R9h/cIPz0gi.URNN3NStXOLVtPgKcM7t1wgPRvpBp6g/jYKwBk5t.
				│  │  │
				│  │  └─ Work factor (12) = 2^12 iterations
				│  └──── Version ($2a$)
				└─────── Format identifier

Features:
• 60 characters long
• Salt included (22 chars)
• 256-bit output
• Can't be reversed
• Re-verifiable anytime
```

---

## ⚡ Token Lifetime Options

```
Duration           Safety Level    Use Case
─────────────────────────────────────────────────────────
5 minutes          🔴 Very High    Banking, Healthcare
15 minutes         🟠 High         Admin dashboards
60 minutes (*)     🟡 Medium       Most applications ⭐
8 hours            🟢 Low          Internal systems
24 hours           🔵 Very Low     Demo/Dev only
```

---

## 🗄️ Database Schema (Single Table for Auth)

```sql
CREATE TABLE [User] (
	UserId              INT PRIMARY KEY IDENTITY,
	Username            NVARCHAR(100) NOT NULL UNIQUE,
	Email               NVARCHAR(255) UNIQUE,
	PasswordHash        NVARCHAR(MAX) NOT NULL,
	FullName            NVARCHAR(200),
	IsActive            BIT DEFAULT 1,
	CreatedAt           DATETIME2 DEFAULT GETUTCDATE(),
	LastPasswordChangedAt DATETIME2,
	LastLoginAt         DATETIME2,
	Roles               NVARCHAR(500)
);

-- Quick Query Examples:
SELECT * FROM [User] WHERE Username = 'alice'
UPDATE [User] SET IsActive = 0 WHERE UserId = 5
SELECT Username, LastLoginAt FROM [User] ORDER BY LastLoginAt DESC
```

---

## 🚀 Common Commands

```powershell
# Install EF Tools
dotnet tool install --global dotnet-ef

# Create Migration
cd C:\...\myapplication
dotnet-ef migrations add InitialUserTable -o Migrations

# Apply Migration to Database
dotnet-ef database update

# Verify Migration Status
dotnet-ef migrations list

# Undo Last Migration
dotnet-ef migrations remove

# View Database Context
dotnet-ef dbcontext info

# Regenerate Migration
dotnet-ef migrations remove
dotnet-ef migrations add InitialUserTable
dotnet-ef database update
```

---

## 🌐 Using Tokens in REST Calls

```bash
# Generate Token
TOKEN=$(curl -s -X POST https://localhost:5001/token/sqlserver/login \
  -H "Content-Type: application/json" \
  -d '{"username":"alice","password":"Secure@123"}' \
  | jq -r '.accessToken')

echo "Token: $TOKEN"

# Use in API Call
curl -X GET https://localhost:5001/api/countries \
  -H "Authorization: Bearer $TOKEN"

# Use in PowerShell
$headers = @{"Authorization" = "Bearer $TOKEN"}
Invoke-RestMethod -Uri "https://localhost:5001/api/countries" -Headers $headers
```

---

## 🐛 Quick Troubleshooting

```
Problem                          Solution
───────────────────────────────────────────────────────────
"User already exists"            Use different username
"Invalid credentials"            Verify username/password
"Auth not enabled"               Check AuthType = "SqlServer"
"SecretKey too short"            Use 32+ character key
"Token validation failed"        Token expired, re-login
"Database connection error"      Verify connection string
"Migration not found"            Install dotnet-ef tools
"Permission denied (Key Vault)"  Grant Managed Identity access
```

---

## 💾 Azure Key Vault Quick Setup

```powershell
# Create Key Vault
az keyvault create --name myapp-keyvault --resource-group myapp-rg

# Generate Secret Key
$key = [Convert]::ToBase64String([Byte[]][Char[]][SecureString]::new().Length)
# OR use: https://www.random.org/strings/

# Add Secret
az keyvault secret set --vault-name myapp-keyvault \
  --name "SqlServerJwt--SecretKey" \
  --value "your-generated-key-here"

# Grant App Service Access
$serviceId = (az webapp show -n myapplication -g myapp-rg --query identity.principalId -o tsv)
az keyvault set-policy --name myapp-keyvault \
  --object-id $serviceId \
  --secret-permissions get list
```

---

## 📊 JWT Token Structure

```
Header.Payload.Signature

Example:
eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.
eyJuYW1lIjoiYWxpY2UiLCJyb2xlIjoiVXNlciJ9.
SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c

Decoded Parts:
{
  "alg": "HS256",
  "typ": "JWT"
}|{
  "name": "alice",
  "role": "User",
  "exp": 1735400000,
  "iat": 1735396400
}|{signature}
```

---

## 👥 Role Authorization Examples

```csharp
// Require specific role
[Authorize(Roles = "Admin")]
public ActionResult AdminOnly() { }

// Check role in code
if (User.IsInRole("Manager")) { }

// Multiple roles
[Authorize(Roles = "Admin,Manager")]
public ActionResult SeniorStaff() { }

// Claims-based
if (User.HasClaim(ClaimTypes.Role, "Admin")) { }
```

---

## 📋 Deployment Pre-Check

```
□ Build succeeds: dotnet build
□ Migration created: /Migrations/InitialUserTable.cs exists
□ SecretKey configured: Azure Key Vault has "SqlServerJwt--SecretKey"
□ AuthType set: appsettings.json has "AuthType": "SqlServer"
□ Connection string valid: Can connect to SQL Server
□ HTTPS enforced: app.UseHttpsRedirection() active
□ Token expiration set: "ExpirationMinutes": 60 (or less)
□ Logging configured: Application Insights enabled
□ Backups configured: SQL Server backups scheduled
□ Testing done: Manual test of register/login flow
```

---

## 🔗 Related Documentation

1. **AUTHENTICATION_SETUP.md** - Quick start & FAQ (READ THIS FIRST)
2. **SQL_SERVER_JWT_AUTH_GUIDE.md** - Detailed guide & examples
3. **AZURE_KEYVAULT_SETUP.md** - Key Vault security setup
4. **IMPLEMENTATION_SUMMARY.md** - Overview of what was built

---

**Last Updated:** 2025-01-28 | **Version:** 1.0 | **Status:** ✅ Production Ready
