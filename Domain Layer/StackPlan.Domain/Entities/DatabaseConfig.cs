namespace StackPlan.Domain.Entities
{
    /// <summary>
    /// Represents the configuration settings required to connect to a database.
    /// </summary>
    /// <remarks>
    /// This class encapsulates the essential properties for database connectivity,
    /// including server details, authentication information, and the raw connection string.
    /// </remarks>
    public sealed class DatabaseConfig
    {
        /// <summary>
        /// Gets or sets the logical name of the database configuration.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the name or network address of the database server.
        /// </summary>
        public string Server { get; set; }

        /// <summary>
        /// Gets or sets the name of the database to connect to.
        /// </summary>
        public string Database { get; set; }

        /// <summary>
        /// Gets or sets the user ID used for database authentication.
        /// </summary>
        public string UserId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether integrated security (Windows Authentication) is used.
        /// </summary>
        public bool IntegratedSecurity { get; set; }

        /// <summary>
        /// Gets or sets the raw connection string for the database.
        /// </summary>
        public string RawConnectionString { get; set; }
    }
}
