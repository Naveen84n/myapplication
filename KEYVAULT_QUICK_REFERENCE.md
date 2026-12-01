# Azure Key Vault - Quick Reference Card

## 🔑 All Keys Required (Copy & Paste Ready)

### **MANDATORY KEYS (Required for app to run)**

```
MyAppConnectionstring
ServiceBusConnectionString
ApplicationInsights--ConnectionString
KeyVault--VaultUri
```

### **OPTIONAL KEYS (For advanced features)**

```
Authentication--SqlServerJwt--SecretKey
Authentication--SqlServerJwt--Issuer
Authentication--SqlServerJwt--Audience
AzureAd--TenantId
AzureAd--ClientId
AzureAd--Audience
```

---

## ⚡ Quick Setup (Copy & Paste)

### **Local Development (User Secrets)**

```powershell
cd C:\Users\Naveen\source\repos\MyApplication\myapplication

# SQL Connection
dotnet user-secrets set "ConnectionStrings:MyAppConnectionstring" "Server=tcp:azure-practice-db-server.database.windows.net,1433;Initial Catalog=Naveen;Persist Security Info=False;User ID=YOUR_USERNAME;Password=YOUR_PASSWORD;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"

# Service Bus Connection
dotnet user-secrets set "ConnectionStrings:ServiceBusConnectionString" "Endpoint=sb://sb-naveen-demo01.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=YOUR_KEY"

# App Insights
dotnet user-secrets set "ApplicationInsights:ConnectionString" "InstrumentationKey=YOUR_KEY;IngestionEndpoint=YOUR_URL;LiveEndpoint=YOUR_URL;ApplicationId=YOUR_ID"

# Verify
dotnet user-secrets list
```

### **Production (Azure Key Vault)**

```powershell
# SQL Connection
az keyvault secret set --vault-name myappservicekeyvault --name "MyAppConnectionstring" --value "YOUR_SQL_CONNECTION_STRING"

# Service Bus Connection
az keyvault secret set --vault-name myappservicekeyvault --name "ServiceBusConnectionString" --value "YOUR_SERVICE_BUS_CONNECTION_STRING"

# App Insights
az keyvault secret set --vault-name myappservicekeyvault --name "ApplicationInsights--ConnectionString" --value "YOUR_APP_INSIGHTS_CONNECTION_STRING"

# Enable Managed Identity
az webapp identity assign --resource-group YOUR_RG --name YOUR_APP_SERVICE

# Grant Access (replace OBJECT_ID)
az keyvault set-policy --name myappservicekeyvault --object-id YOUR_OBJECT_ID --secret-permissions get list
```

---

## 📊 Configuration Priority (How App Reads Secrets)

```
Development:
1. User Secrets ✅ (dotnet user-secrets)
2. Environment Variables
3. appsettings.Development.json
4. appsettings.json
5. Azure Key Vault (fallback)

Production:
1. Environment Variables (App Service settings)
2. appsettings.json (empty - for defaults)
3. Azure Key Vault ✅ (Primary - Managed Identity)
```

---

## 🎯 Where Each Connection String Is Used

| Connection String | Used By | File | Method |
|------------------|---------|------|--------|
| `MyAppConnectionstring` | Database Context | Program.cs | `GetSqlConnectionString()` |
| `ServiceBusConnectionString` | Message Producer | ProduceQueueController.cs | `GetServiceBusConnectionString()` |
| `ApplicationInsights--ConnectionString` | Telemetry | Program.cs (line 16) | Auto-loaded |

---

## 💻 Code Examples

### **Get SQL Connection**
```csharp
var sqlConnection = _configService.GetSqlConnectionString();
```

### **Get Service Bus Connection**
```csharp
var sbConnection = _configService.GetServiceBusConnectionString();
```

### **Get App Insights Connection**
```csharp
var aiConnection = _configService.GetApplicationInsightsConnectionString();
```

### **Get Any Connection String**
```csharp
var customConnection = _configService.GetConnectionString("CustomName");
```

### **Get Any Secret**
```csharp
var secret = _configService.GetSecretAsync("SecretName");
```

---

## 🔍 Files Changed

### **Created:**
- ✅ `myapplication/Configuration/IKeyVaultConfigurationService.cs`
- ✅ `myapplication/Configuration/AzureKeyVaultConfigurationService.cs`

### **Modified:**
- ✅ `myapplication/Program.cs` (registers service)
- ✅ `myapplication/Controllers/ProduceQueueController.cs` (uses service)

---

## ✅ Verification

### **Test Locally**
```powershell
# 1. Set user secrets
dotnet user-secrets set "ConnectionStrings:MyAppConnectionstring" "YOUR_VALUE"

# 2. Run app
dotnet run

# 3. Check it works
curl http://localhost:5000/swagger
```

### **Test in Azure**
```powershell
# 1. Check logs
az webapp log tail --resource-group YOUR_RG --name YOUR_APP_SERVICE

# 2. Verify secrets exist
az keyvault secret list --vault-name myappservicekeyvault

# 3. Hit API endpoint
curl https://your-app-service.azurewebsites.net/swagger
```

---

## 🚨 Troubleshooting

**Issue:** Secret returns null or empty
- ✅ Check spelling (case-sensitive)
- ✅ Check User Secrets: `dotnet user-secrets list`
- ✅ Check Key Vault: `az keyvault secret list --vault-name myappservicekeyvault`

**Issue:** Access denied to Key Vault
- ✅ Enable Managed Identity: `az webapp identity assign ...`
- ✅ Assign role: `az keyvault set-policy ...`
- ✅ Wait 5-10 minutes for propagation

**Issue:** App crashes on startup
- ✅ Check logs: `az webapp log tail ...`
- ✅ Verify KeyVault:VaultUri is set in appsettings
- ✅ Verify all MANDATORY keys are in Key Vault

---

## 📝 Key Vault Key Names (Exact Spelling!)

### **For Copying (Same names in UI and CLI)**

```
MyAppConnectionstring
ServiceBusConnectionString
ApplicationInsights--ConnectionString
KeyVault--VaultUri
```

⚠️ **Note:** Double hyphens (`--`) separate hierarchical levels in Key Vault names.

---

## 🔐 Security Checklist

- [ ] No secrets in Git (already clean ✅)
- [ ] User Secrets set locally
- [ ] All MANDATORY keys in Key Vault
- [ ] Managed Identity enabled on App Service
- [ ] Key Vault access policy granted
- [ ] appsettings.json is empty (no secrets)
- [ ] Audit logging enabled in Key Vault
- [ ] Regular secret rotation planned

