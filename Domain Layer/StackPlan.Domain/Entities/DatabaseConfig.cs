namespace StackPlan.Domain.Entities
{
    /// <summary>
    /// Represents the configuration settings required to establish a database connection.
    /// This sealed class encapsulates connection parameters for database access.
    /// </summary>
    public sealed class DatabaseConfig
    {
        /// <summary>
        /// Gets or sets the name identifier for this database configuration.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the server name or IP address of the database server.
        /// </summary>
        public string Server { get; set; }

        /// <summary>
        /// Gets or sets the name of the database to connect to.
        /// </summary>
        public string Database { get; set; }

        /// <summary>
        /// Gets or sets the user ID for database authentication.
        /// This is used when <see cref="IntegratedSecurity"/> is set to false.
        /// </summary>
        public string UserId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to use Windows integrated security for authentication.
        /// When true, the connection uses the Windows credentials of the current user.
        /// When false, SQL Server authentication is used with <see cref="UserId"/>.
        /// </summary>
        public bool IntegratedSecurity { get; set; }

        /// <summary>
        /// Gets or sets the raw connection string that can be used directly for database connections.
        /// This property may contain a complete connection string that overrides individual property values.
        /// </summary>
        public string RawConnectionString { get; set; }
    }
}
