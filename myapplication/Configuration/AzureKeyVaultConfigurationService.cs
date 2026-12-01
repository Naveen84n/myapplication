using Azure.Security.KeyVault.Secrets;

namespace myapplication.Configuration
{
    /// <summary>
    /// Centralized configuration service for managing all application credentials and connection strings
    /// Pulls from Azure Key Vault in production, Local User Secrets in development
    /// </summary>
    public class AzureKeyVaultConfigurationService : IKeyVaultConfigurationService, IDisposable
    {
        private readonly SecretClient _secretClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AzureKeyVaultConfigurationService> _logger;
        private readonly Dictionary<string, string> _cache = new();

        public AzureKeyVaultConfigurationService(
            SecretClient secretClient,
            IConfiguration configuration,
            ILogger<AzureKeyVaultConfigurationService> logger)
        {
            _secretClient = secretClient ?? throw new ArgumentNullException(nameof(secretClient));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Gets connection string from configuration or Key Vault
        /// Priority: User Secrets (dev) > Environment Variables > appsettings > Key Vault
        /// </summary>
        public string GetConnectionString(string connectionStringName)
        {
            if (string.IsNullOrWhiteSpace(connectionStringName))
            {
                throw new ArgumentException("Connection string name cannot be null or empty", nameof(connectionStringName));
            }

            try
            {
                // Check cache first
                var cacheKey = $"ConnectionStrings:{connectionStringName}";
                if (_cache.TryGetValue(cacheKey, out var cachedValue) && !string.IsNullOrEmpty(cachedValue))
                {
                    return cachedValue;
                }

                // Try getting from IConfiguration first (User Secrets, appsettings, Environment Variables)
                var connectionString = _configuration.GetConnectionString(connectionStringName);

                if (!string.IsNullOrWhiteSpace(connectionString))
                {
                    _logger.LogInformation("Connection string '{ConnectionStringName}' loaded from configuration", connectionStringName);
                    _cache[cacheKey] = connectionString;
                    return connectionString;
                }

                // Fall back to Key Vault
                _logger.LogInformation("Connection string '{ConnectionStringName}' not found in configuration, attempting Key Vault retrieval", connectionStringName);
                var keyVaultSecret = _secretClient.GetSecret(connectionStringName);

                if (keyVaultSecret?.Value != null)
                {
                    _logger.LogInformation("Connection string '{ConnectionStringName}' loaded from Azure Key Vault", connectionStringName);
                    _cache[cacheKey] = keyVaultSecret.Value.Value;
                    return keyVaultSecret.Value.Value;
                }

                _logger.LogError("Connection string '{ConnectionStringName}' not found in configuration or Key Vault", connectionStringName);
                throw new InvalidOperationException($"Connection string '{connectionStringName}' is not configured");
            }
            catch (Azure.RequestFailedException ex)
            {
                _logger.LogError(ex, "Error retrieving connection string '{ConnectionStringName}' from Key Vault", connectionStringName);
                throw new InvalidOperationException($"Failed to retrieve connection string '{connectionStringName}' from Key Vault", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while retrieving connection string '{ConnectionStringName}'", connectionStringName);
                throw;
            }
        }

        /// <summary>
        /// Gets SQL Server connection string
        /// </summary>
        public string GetSqlConnectionString() => GetConnectionString("MyAppConnectionstring");

        /// <summary>
        /// Gets Azure Service Bus connection string
        /// </summary>
        public string GetServiceBusConnectionString() => GetConnectionString("ServiceBusConnectionString");

        /// <summary>
        /// Gets Application Insights connection string
        /// </summary>
        public string GetApplicationInsightsConnectionString() => GetConnectionString("ApplicationInsights--ConnectionString");

        /// <summary>
        /// Generic method to get any configuration setting from Key Vault
        /// </summary>
        public string GetSecretAsync(string secretName)
        {
            if (string.IsNullOrWhiteSpace(secretName))
            {
                throw new ArgumentException("Secret name cannot be null or empty", nameof(secretName));
            }

            try
            {
                // Check cache first
                if (_cache.TryGetValue(secretName, out var cachedValue) && !string.IsNullOrEmpty(cachedValue))
                {
                    return cachedValue;
                }

                // Try getting from IConfiguration first
                var configValue = _configuration[secretName];
                if (!string.IsNullOrWhiteSpace(configValue))
                {
                    _logger.LogInformation("Secret '{SecretName}' loaded from configuration", secretName);
                    _cache[secretName] = configValue;
                    return configValue;
                }

                // Fall back to Key Vault
                _logger.LogInformation("Secret '{SecretName}' not found in configuration, attempting Key Vault retrieval", secretName);
                var keyVaultSecret = _secretClient.GetSecret(secretName);

                if (keyVaultSecret?.Value != null)
                {
                    _logger.LogInformation("Secret '{SecretName}' loaded from Azure Key Vault", secretName);
                    _cache[secretName] = keyVaultSecret.Value.Value;
                    return keyVaultSecret.Value.Value;
                }

                _logger.LogError("Secret '{SecretName}' not found", secretName);
                throw new InvalidOperationException($"Secret '{secretName}' is not configured");
            }
            catch (Azure.RequestFailedException ex)
            {
                _logger.LogError(ex, "Error retrieving secret '{SecretName}' from Key Vault", secretName);
                throw new InvalidOperationException($"Failed to retrieve secret '{secretName}' from Key Vault", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while retrieving secret '{SecretName}'", secretName);
                throw;
            }
        }

        /// <summary>
        /// Clears the in-memory cache (useful for testing or manual refresh)
        /// </summary>
        public void ClearCache()
        {
            _cache.Clear();
            _logger.LogInformation("Configuration cache cleared");
        }

        public void Dispose()
        {
            _cache.Clear();
        }
    }
}
