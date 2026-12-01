# Configuration & Connection Strings - Setup Guide

## Where .NET Gets Connection Strings From

Your application uses a **configuration hierarchy**. Connection strings are loaded in this order (highest to lowest priority):

### 1. **User Secrets** (Development - RECOMMENDED ✅)
   - **Location**: `%APPDATA%\Microsoft\UserSecrets\{UserSecretsId}\secrets.json`
   - **Your UserSecretsId**: `f367df2b-5fe8-4c02-b11f-326a1baa95e7` (from myapplication.csproj)
   - **Visibility**: ✅ Not committed to Git (secure for development)
   - **Use Case**: Local development machine

### 2. **Environment Variables**
   - **Windows**: System or User environment variables
   - **Use Case**: Deployment servers, CI/CD pipelines
   - **Example**: `set ConnectionStrings__MyAppConnectionstring=...`

### 3. **appsettings.{Environment}.json** (appsettings.Development.json)
   - **Location**: `myapplication/appsettings.Development.json`
   - **When Used**: Only in Development environment
   - **NOW EMPTY**: All secrets removed ✅

### 4. **appsettings.json** (Default fallback)
   - **Location**: `myapplication/appsettings.json`
   - **When Used**: All environments (fallback)
   - **NOW EMPTY**: All secrets removed ✅

### 5. **Azure Key Vault** (Production ✅)
   - **Location**: Your KeyVault: `https://myappservicekeyvault.vault.azure.net/`
   - **Authentication**: Azure.Identity (Managed Identity or Service Principal)
   - **Use Case**: Production deployment

---

## How Your Program.cs Loads Configuration

```csharp
// Line 23 in Program.cs:
builder.Services.AddDbContext<ApplicationDbContext>(options =>
	options.UseSqlServer(builder.Configuration.GetConnectionString("MyAppConnectionstring")));
```

This code reads "MyAppConnectionstring" from the configuration hierarchy above.

---

## SETUP: How to Add Connection Strings Locally (WITHOUT committing them)

### Option A: Using User Secrets (RECOMMENDED for Development)

#### Step 1: List User Secrets
```powershell
cd C:\Users\Naveen\source\repos\MyApplication\myapplication
dotnet user-secrets list
```

#### Step 2: Set Connection Strings Locally
```powershell
# SQL Server Connection
dotnet user-secrets set "ConnectionStrings:MyAppConnectionstring" "Server=tcp:azure-practice-db-server.database.windows.net,1433;Initial Catalog=Naveen;Persist Security Info=False;User ID=YOUR_USERNAME;Password=YOUR_PASSWORD;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"

# Service Bus Connection
dotnet user-secrets set "ConnectionStrings:ServiceBusConnectionString" "Endpoint=sb://sb-naveen-demo01.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=YOUR_KEY"

# Application Insights Connection
dotnet user-secrets set "ApplicationInsights:ConnectionString" "InstrumentationKey=YOUR_KEY;..."
```

#### Step 3: Verify Secrets
```powershell
dotnet user-secrets list
```

✅ These will NOT be committed to Git (they're stored in your user profile)

---

### Option B: Using Local .gitignore (Alternative)

If you want to use appsettings files locally:

#### Step 1: Create a LOCAL-ONLY settings file
- Create `myapplication/appsettings.local.json` with your secrets
- This file is NEVER committed

#### Step 2: Update .gitignore
```
appsettings.local.json
appsettings.*.local.json
```

#### Step 3: Load in Program.cs
```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Configuration
	.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
	.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
	.AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: true)  // ← Add this
	.AddEnvironmentVariables();
```

---

## SETUP: Production Deployment (Azure Key Vault)

Your application is already configured to use Azure Key Vault!

```csharp
var keyVaultUri = configuration["KeyVault:VaultUri"];
var credential = new DefaultAzureCredential();
builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUri), credential);
```

### Steps:
1. Add secrets to your Key Vault: `https://myappservicekeyvault.vault.azure.net/`
   - Name: `ConnectionStrings--MyAppConnectionstring`
   - Name: `ConnectionStrings--ServiceBusConnectionString`
   - Name: `ApplicationInsights--ConnectionString`

2. Azure App Service with Managed Identity will automatically access them ✅

---

## Summary

| Method | Development | Production | Secure? |
|--------|-------------|-----------|---------|
| **User Secrets** | ✅ YES | ❌ NO | ✅ YES (local only) |
| **appsettings.json** | ❌ NO (empty now) | ❌ NO | ✅ YES (empty) |
| **Environment Variables** | ✅ Optional | ✅ YES | ✅ YES |
| **Azure Key Vault** | ❌ NO | ✅ YES | ✅ YES |

---

## Current Status

✅ **appsettings.json**: Empty (no secrets)
✅ **appsettings.Development.json**: Empty (no secrets)
❌ **User Secrets**: NOT SET (you need to run the commands above)

**Next Action**: Run the "Option A: Using User Secrets" commands above to set your local connection strings!
