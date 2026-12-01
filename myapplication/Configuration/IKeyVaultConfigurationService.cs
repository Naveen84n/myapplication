namespace myapplication.Configuration
{
    /// <summary>
    /// Interface for managing configuration from Azure Key Vault or local configuration sources
    /// </summary>
    public interface IKeyVaultConfigurationService
    {
        /// <summary>
        /// Gets a connection string by name
        /// </summary>
        string GetConnectionString(string connectionStringName);

        /// <summary>
        /// Gets SQL Server connection string
        /// </summary>
        string GetSqlConnectionString();

        /// <summary>
        /// Gets Azure Service Bus connection string
        /// </summary>
        string GetServiceBusConnectionString();

        /// <summary>
        /// Gets Application Insights connection string
        /// </summary>
        string GetApplicationInsightsConnectionString();

        /// <summary>
        /// Gets any secret from Key Vault
        /// </summary>
        string GetSecretAsync(string secretName);

        /// <summary>
        /// Clears the in-memory cache
        /// </summary>
        void ClearCache();
    }
}
