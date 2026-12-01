# Azure Key Vault Setup Guide for JWT Secret Key Management

## Overview

This guide explains how to securely store your JWT secret key in Azure Key Vault instead of keeping it in appsettings.json (which is a security risk).

## Why Use Azure Key Vault?

✅ **Security**
- Secrets are encrypted at rest
- Secrets are never logged or exposed in source code
- Access is audited and traceable
- Secrets are isolated from your application

❌ **Never do this** (SECURITY RISK):
```json
{
  "SqlServerJwt": {
	"SecretKey": "your-actual-secret-key-in-plain-text"  // ⚠️ EXPOSED!
  }
}
```

---

## Step 1: Create a Key Vault in Azure Portal

### Via Azure Portal:

1. **Navigate to Azure Portal**
   - Go to https://portal.azure.com
   - Sign in with your Azure credentials

2. **Create Key Vault**
   - Click "Create a resource"
   - Search for "Key Vault"
   - Click "Create"

3. **Fill in Key Vault Details**
   - **Subscription**: Select your subscription
   - **Resource Group**: Create new or select existing
   - **Key Vault Name**: `myapplication-keyvault` (must be globally unique)
   - **Region**: Same as your app service
   - **Pricing Tier**: Standard (sufficient for most apps)

4. **Click "Review + Create"**
   - Review the settings
   - Click "Create"

### Via Azure CLI:

```powershell
# Log in to Azure
az login

# Create resource group
az group create --name myapp-rg --location eastus

# Create Key Vault
az keyvault create --name myapplication-keyvault `
  --resource-group myapp-rg `
  --location eastus `
  --sku standard
```

---

## Step 2: Add JWT Secret Key to Key Vault

### Via Azure Portal:

1. **Open your Key Vault**
   - Go to the Key Vault you just created
   - Click "Secrets" in the left sidebar

2. **Create New Secret**
   - Click "+ Generate/Import"
   - **Name**: `SqlServerJwt--SecretKey` (double dash is important!)
   - **Value**: Generate a strong key (see below)
   - Click "Create"

### Via Azure CLI:

```powershell
# Generate a strong random key (43 characters)
$key = [System.Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))

# Add secret to Key Vault
az keyvault secret set --vault-name myapplication-keyvault `
  --name "SqlServerJwt--SecretKey" `
  --value $key

# Verify
az keyvault secret show --vault-name myapplication-keyvault `
  --name "SqlServerJwt--SecretKey"
```

### Generate a Strong Key

**Option 1: PowerShell**
```powershell
$key = [System.Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
Write-Host "Secret Key: $key"
```

**Option 2: Online Tool**
Visit https://www.random.org/strings/ and generate a 43-character alphanumeric string

**Option 3: OpenSSL (if installed)**
```bash
openssl rand -base64 32
```

---

## Step 3: Grant Application Access to Key Vault

### If running in Azure App Service:

#### Method 1: Managed Identity (Recommended)

1. **Enable Managed Identity**
   - Go to your App Service in Azure Portal
   - Click "Identity" in left sidebar
   - Under "System assigned", set Status to "On"
   - Click "Save" and confirm

2. **Grant Key Vault Access**
   ```powershell
   $appServiceName = "myapplication"
   $resourceGroupName = "myapp-rg"
   $keyVaultName = "myapplication-keyvault"

   # Get the managed identity's object ID
   $objectId = (az ad sp list --display-name $appServiceName `
	 --query "[0].objectId" -o tsv)

   # Grant secret read permissions
   az keyvault set-policy --name $keyVaultName `
	 --object-id $objectId `
	 --secret-permissions get list
   ```

#### Method 2: Access Policy (Alternative)

1. Go to Key Vault → "Access policies"
2. Click "Create"
3. Select "Secret permissions": `Get, List`
4. Select your app service principal
5. Click "Create"

### If running locally with Visual Studio:

1. **Install Azure CLI**
   - Download from https://docs.microsoft.com/cli/azure/install-azure-cli

2. **Login to Azure**
   ```powershell
   az login
   ```

3. **Visual Studio will automatically use your credentials**
   - No additional configuration needed
   - Ensure your Azure account has access to the Key Vault

4. **Verify Access**
   ```powershell
   az keyvault secret show --vault-name myapplication-keyvault `
	 --name "SqlServerJwt--SecretKey"
   ```

---

## Step 4: Configure Your Application

### Update appsettings.json

```json
{
  "KeyVault": {
	"VaultUri": "https://myapplication-keyvault.vault.azure.net/"
  },
  "Authentication": {
	"AuthType": "SqlServer",
	"SqlServerJwt": {
	  "SecretKey": "your-placeholder-key",  // Will be loaded from Key Vault
	  "Issuer": "MyApplication",
	  "Audience": "MyApplicationAPI",
	  "ExpirationMinutes": 60,
	  "ClockSkewMinutes": 1
	}
  }
}
```

### Update Program.cs (if needed for dynamic loading)

The application already loads secrets from Key Vault via `DefaultAzureCredential`. The Key Vault URI is read from appsettings, and secrets with naming pattern `SectionName--PropertyName` are automatically mapped.

For example:
- Secret Name: `SqlServerJwt--SecretKey`
- Maps to: `Configuration["Authentication:SqlServerJwt:SecretKey"]`

---

## Step 5: Test Your Setup

### Test Local Development

```powershell
# Login to Azure via CLI
az login

# Run your application
dotnet run

# The app should load the secret from Key Vault automatically
```

### Test in Azure App Service

```powershell
# After deploying to App Service with Managed Identity enabled
# The app automatically uses the managed identity to access Key Vault

# Check logs
az webapp log tail --resource-group myapp-rg --name myapplication
```

---

## Troubleshooting

### Error: "Access Denied" or "Unauthorized"

**Solution**: Ensure the managed identity or user account has permissions:

```powershell
# Check current policies
az keyvault show-deleted --resource-group myapp-rg --name myapplication-keyvault

# Add access policy
az keyvault set-policy --name myapplication-keyvault `
  --object-id <OBJECT_ID> `
  --secret-permissions get list
```

### Error: "Key Vault URI is not configured"

**Solution**: Verify appsettings.json has the correct URI:

```json
"KeyVault": {
  "VaultUri": "https://myapplication-keyvault.vault.azure.net/"
}
```

### Secret Not Loading

**Solution**: Check the Key Vault secret name format:
- ✅ Correct: `SqlServerJwt--SecretKey` (double dash)
- ❌ Wrong: `SqlServerJwt-SecretKey` (single dash)
- ❌ Wrong: `SqlServerJwt:SecretKey` (colon)

---

## Security Best Practices

### 🔒 Do's
- ✅ Store all sensitive secrets in Key Vault
- ✅ Use Managed Identity instead of connection strings
- ✅ Rotate secrets every 90 days
- ✅ Audit Key Vault access regularly
- ✅ Enable soft delete and purge protection
- ✅ Use HTTPS for all connections

### ❌ Don'ts
- ❌ Never commit secrets to Git
- ❌ Never hardcode keys in source code
- ❌ Never share secrets via email/chat
- ❌ Never use simple passwords (minimum 32 characters)
- ❌ Never grant excessive permissions

### Enable Key Vault Protection

```powershell
# Enable soft delete and purge protection
az keyvault update --name myapplication-keyvault `
  --enable-soft-delete true `
  --enable-purge-protection true
```

---

## References

- [Azure Key Vault Documentation](https://docs.microsoft.com/azure/key-vault/)
- [Managed Identity in App Service](https://docs.microsoft.com/azure/app-service/overview-managed-identity)
- [SecretClient Reference](https://docs.microsoft.com/dotnet/api/azure.security.keyvault.secrets.secretclient)
- [DefaultAzureCredential](https://docs.microsoft.com/dotnet/api/azure.identity.defaultazurecredential)
