# Azure Key Vault Configuration Guide - Complete Reference

## Overview

Your application now uses a **centralized configuration service** that automatically pulls connection strings and secrets from:
1. **Local User Secrets** (Development)
2. **Environment Variables** (Deployment)
3. **Azure Key Vault** (Production)

---

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│        IKeyVaultConfigurationService (Centralized)          │
├─────────────────────────────────────────────────────────────┤
│                                                             │
│  Dependency Injection:                                      │
│  - Program.cs registers the service                         │
│  - Controllers inject it                                    │
│  - Automatic fallback logic                                │
│                                                             │
│  Configuration Priority:                                    │
│  1. User Secrets (dev)                                      │
│  2. Environment Variables                                   │
│  3. appsettings files                                       │
│  4. Azure Key Vault (fallback)                             │
│                                                             │
└─────────────────────────────────────────────────────────────┘
```

---

## All Azure Key Vault Keys Required

### **Connection Strings**

| Key Name | Value Type | Example | Priority |
|----------|-----------|---------|----------|
| `MyAppConnectionstring` | SQL Connection String | `Server=tcp:...;User ID=...;Password=...;` | High ⭐⭐⭐ |
| `ServiceBusConnectionString` | Service Bus Connection | `Endpoint=sb://...;SharedAccessKey=...;` | High ⭐⭐⭐ |
| `ApplicationInsights--ConnectionString` | App Insights Connection | `InstrumentationKey=...;IngestionEndpoint=...;` | Medium ⭐⭐ |

### **Optional Configuration Secrets**

| Key Name | Value Type | Purpose |
|----------|-----------|---------|
| `Authentication--SqlServerJwt--SecretKey` | String (32+ chars) | JWT signing key for SQL Server auth |
| `Authentication--SqlServerJwt--Issuer` | String | JWT issuer claim |
| `Authentication--SqlServerJwt--Audience` | String | JWT audience claim |
| `AzureAd--TenantId` | GUID | Azure AD tenant ID |
| `AzureAd--ClientId` | GUID | Azure AD app registration ID |
| `AzureAd--Audience` | String | Expected audience in JWT |

### **Queue Configuration**

| Key Name | Value Type | Purpose |
|----------|-----------|---------|
| `ServiceBus--QueueName` | String | Service Bus queue name (currently "myqueue") |

---

## How to Add Keys to Azure Key Vault

### **Method 1: Azure Portal UI**

1. Go to **Azure Portal** → **Key Vault** → Your Vault: `myappservicekeyvault`
2. Click **Secrets** in left menu
3. Click **+ Generate/Import**
4. Fill in:
   - **Name**: `MyAppConnectionstring`
   - **Value**: Your SQL connection string
5. Click **Create**
6. Repeat for each key

### **Method 2: Azure CLI (Recommended)**

```powershell
# Deploy all required secrets

# SQL Server Connection
az keyvault secret set `
  --vault-name myappservicekeyvault `
  --name "MyAppConnectionstring" `
  --value "Server=tcp:azure-practice-db-server.database.windows.net,1433;Initial Catalog=Naveen;Persist Security Info=False;User ID=YOUR_USERNAME;Password=YOUR_PASSWORD;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"

# Service Bus Connection
az keyvault secret set `
  --vault-name myappservicekeyvault `
  --name "ServiceBusConnectionString" `
  --value "Endpoint=sb://sb-naveen-demo01.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=YOUR_KEY"

# Application Insights
az keyvault secret set `
  --vault-name myappservicekeyvault `
  --name "ApplicationInsights--ConnectionString" `
  --value "InstrumentationKey=e2a926a4-37b7-45c8-87a2-3c0466c5e617;IngestionEndpoint=https://westus3-1.in.applicationinsights.azure.com/;LiveEndpoint=https://westus3.livediagnostics.monitor.azure.com/;ApplicationId=52fa7a67-6270-4b57-85cb-48d7e8f8d788"

# Verify all secrets
az keyvault secret list --vault-name myappservicekeyvault
```

---

## Development Setup - Local Machine

### **Step 1: Set User Secrets (Recommended)**

```powershell
cd C:\Users\Naveen\source\repos\MyApplication\myapplication

# SQL Server Connection
dotnet user-secrets set "ConnectionStrings:MyAppConnectionstring" "Server=tcp:azure-practice-db-server.database.windows.net,1433;Initial Catalog=Naveen;Persist Security Info=False;User ID=YOUR_USERNAME;Password=YOUR_PASSWORD;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"

# Service Bus Connection
dotnet user-secrets set "ConnectionStrings:ServiceBusConnectionString" "Endpoint=sb://sb-naveen-demo01.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=YOUR_KEY"

# Application Insights
dotnet user-secrets set "ApplicationInsights:ConnectionString" "InstrumentationKey=e2a926a4-37b7-45c8-87a2-3c0466c5e617;IngestionEndpoint=https://westus3-1.in.applicationinsights.azure.com/;..."

# Verify
dotnet user-secrets list
```

### **Step 2: Verify Configuration Service is Working**

The service uses this configuration hierarchy automatically:

```
Local Development (Priority Order)
├─ 1. User Secrets (dotnet user-secrets)
├─ 2. Environment Variables
├─ 3. appsettings.Development.json
├─ 4. appsettings.json
└─ 5. Azure Key Vault (if all above fail)
```

---

## Production Setup - Azure App Service

### **Step 1: Enable Managed Identity on App Service**

```powershell
# Enable System-managed Identity
az webapp identity assign `
  --resource-group YOUR_RESOURCE_GROUP `
  --name YOUR_APP_SERVICE_NAME

# Get the Object ID
az ad app show --id YOUR_APP_ID --query objectId
```

### **Step 2: Grant App Service Access to Key Vault**

Option A: Using Azure CLI
```powershell
az keyvault set-policy `
  --name myappservicekeyvault `
  --object-id YOUR_MANAGED_IDENTITY_OBJECT_ID `
  --secret-permissions get list
```

Option B: Azure Portal
1. Go to **Key Vault** → **Access Control (IAM)**
2. Click **Add role assignment**
3. Role: **Key Vault Secrets User**
4. Members: Select your **App Service**
5. Click **Review + Assign**

### **Step 3: Deploy Application**

```powershell
# Build in Release mode
dotnet publish -c Release -o ./publish

# Deploy to Azure App Service
# Using Azure CLI or Visual Studio Publish wizard
az webapp deployment source config-zip `
  --resource-group YOUR_RESOURCE_GROUP `
  --name YOUR_APP_SERVICE_NAME `
  --src ./publish.zip
```

---

## How the Service Works

### **Configuration Service Flow**

```csharp
// In Controllers or Services
public class MyController : ControllerBase
{
	private readonly IKeyVaultConfigurationService _configService;

	public MyController(IKeyVaultConfigurationService configService)
	{
		_configService = configService;
	}

	public void MyMethod()
	{
		// Method 1: Get connection strings directly
		var sqlConnection = _configService.GetSqlConnectionString();
		var sbConnection = _configService.GetServiceBusConnectionString();
		var aiConnection = _configService.GetApplicationInsightsConnectionString();

		// Method 2: Get any connection string by name
		var customConnection = _configService.GetConnectionString("CustomConnectionName");

		// Method 3: Get any secret
		var secret = _configService.GetSecretAsync("MySecretName");
	}
}
```

### **Caching**

The service caches retrieved secrets in memory to avoid repeated Key Vault calls:

```csharp
// Clear cache if needed (e.g., after rotation)
_configService.ClearCache();
```

---

## Where Connection Strings Are Used

### **1. SQL Server (Program.cs)**
```csharp
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
	var configService = builder.Services.BuildServiceProvider()
		.GetRequiredService<IKeyVaultConfigurationService>();
	options.UseSqlServer(configService.GetSqlConnectionString());
});
```

### **2. Service Bus (ProduceQueueController.cs)**
```csharp
public class ProduceQueueController : ControllerBase
{
	private readonly IKeyVaultConfigurationService _configService;

	[HttpPost("AddMessage")]
	public async Task<IActionResult> AddMessage([FromBody] JsonElement jsonMessage)
	{
		var connectionString = _configService.GetServiceBusConnectionString();
		var client = new ServiceBusClient(connectionString);
		// ... send message
	}
}
```

### **3. Application Insights (Program.cs)**
```csharp
builder.Services.AddApplicationInsightsTelemetry();
// Uses configuration: "ApplicationInsights:ConnectionString"
```

---

## Files Modified/Created

### **New Files:**
- ✅ `myapplication/Configuration/AzureKeyVaultConfigurationService.cs` - Centralized service
- ✅ `myapplication/Configuration/IKeyVaultConfigurationService.cs` - Interface

### **Modified Files:**
- ✅ `myapplication/Program.cs` - Service registration
- ✅ `myapplication/Controllers/ProduceQueueController.cs` - Uses centralized service

---

## Key Vault Naming Convention

| Category | Naming Pattern | Example |
|----------|----------------|---------|
| **Connection Strings** | `ConnectionStringName` | `MyAppConnectionstring` |
| **Settings (Hierarchical)** | `Parent--Child--Property` | `ApplicationInsights--ConnectionString` |
| **Secrets** | `Component--SecretType` | `Authentication--SqlServerJwt--SecretKey` |

---

## Troubleshooting

### **Issue: "Secret not found in Key Vault"**
- ✅ Solution: Add the secret to Key Vault with exact name
- ✅ Check spelling (case-sensitive)
- ✅ Verify App Service has access policy

### **Issue: "Access denied to Key Vault"**
- ✅ Solution: Enable Managed Identity on App Service
- ✅ Add "Key Vault Secrets User" role to App Service
- ✅ Wait 5-10 minutes for role propagation

### **Issue: "Connection string is empty"**
- ✅ Check User Secrets locally: `dotnet user-secrets list`
- ✅ Check Environment Variables
- ✅ Check Azure Key Vault has the secret
- ✅ Check Key Vault name matches in `appsettings.json`

### **Issue: "Timeout connecting to Key Vault"**
- ✅ Check network connectivity
- ✅ Verify Key Vault URI is correct
- ✅ Check firewall rules allow App Service IP
- ✅ Verify Managed Identity is enabled

---

## Summary Checklist

### **Local Development**
- [ ] Set User Secrets using `dotnet user-secrets set`
- [ ] Verify with `dotnet user-secrets list`
- [ ] Run application locally and test controllers

### **Production (Azure)**
- [ ] Add all required secrets to Key Vault
- [ ] Enable Managed Identity on App Service
- [ ] Grant "Key Vault Secrets User" role to App Service
- [ ] Deploy application
- [ ] Verify logs in Application Insights

### **Security Best Practices**
- [ ] Never commit secrets to Git ✅ (Already done)
- [ ] Use Azure Key Vault for production ✅
- [ ] Use User Secrets for local development ✅
- [ ] Rotate secrets regularly
- [ ] Use Managed Identity (no connection strings in App Settings)
- [ ] Enable audit logging in Key Vault

---

## Related Documentation

- Azure Key Vault: https://docs.microsoft.com/en-us/azure/key-vault/
- Managed Identity: https://docs.microsoft.com/en-us/azure/active-directory/managed-identities-azure-resources/overview
- .NET Configuration: https://docs.microsoft.com/en-us/dotnet/core/extensions/configuration
- User Secrets: https://docs.microsoft.com/en-us/aspnet/core/security/app-secrets

