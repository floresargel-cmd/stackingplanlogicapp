using StackPlan.Common.Application.Interfaces;
using StackPlan.Domain.Entities;
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace StackPlan.Common.Infrasctructure.Configuration
{
    /// <summary>
    /// Provides strongly-typed access to application database connection settings and common configuration values.
    /// </summary>
    /// <remarks>
    /// This class loads and exposes connection information for the application's databases (EDW, source, and target)
    /// from the application's configuration file. It also provides static helpers for retrieving typed configuration values.
    /// </remarks>
    public sealed class AppDbSettings : IAppDbSettings
    {
        /// <summary>
        /// Gets the configuration for the EDW database.
        /// </summary>
        public DatabaseConfig Edw { get; }

        /// <summary>
        /// Gets the configuration for the StackPlan source database.
        /// </summary>
        public DatabaseConfig StackPlanSourceDb { get; }

        /// <summary>
        /// Gets the configuration for the StackPlan target database.
        /// </summary>
        public DatabaseConfig StackPlanTargetDb { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="AppDbSettings"/> class,
        /// loading connection settings for all required databases.
        /// </summary>
        public AppDbSettings() {
            Edw = LoadConnection("Edw");
            StackPlanSourceDb = LoadConnection("StackPlanSourceDb");
            StackPlanTargetDb = LoadConnection("StackPlanTargetDb");
        }

        /// <summary>
        /// Loads a database connection configuration by name from the application's configuration file.
        /// </summary>
        /// <param name="name">The name of the connection string in the configuration file.</param>
        /// <returns>A <see cref="DatabaseConfig"/> object containing the parsed connection details.</returns>
        /// <exception cref="ConfigurationErrorsException">
        /// Thrown if the connection string is not found or is empty.
        /// </exception>
        private static DatabaseConfig LoadConnection(string name) {
            ConnectionStringSettings connection = ConfigurationManager.ConnectionStrings[name];

            if (connection == null)
            {
                throw new ConfigurationErrorsException(
                    $"Connection string '{name}' not found in app.config.");
            }

            string raw = connection.ConnectionString;

            if (string.IsNullOrWhiteSpace(raw))
            {
                throw new ConfigurationErrorsException(
                    $"Connection string '{name}' is empty.");
            }

            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(raw);

            return new DatabaseConfig
            {
                Name = name,
                Server = builder.DataSource,
                Database = builder.InitialCatalog,
                UserId = builder.UserID,
                IntegratedSecurity = builder.IntegratedSecurity,
                RawConnectionString = raw
            };
        }

        /// <summary>
        /// Retrieves a boolean value from the application's AppSettings.
        /// </summary>
        /// <param name="key">The key of the setting.</param>
        /// <param name="defaultValue">The default value to return if the setting is not found or invalid.</param>
        /// <returns>The parsed boolean value, or the default value if parsing fails.</returns>
        public static bool GetBool(string key, bool defaultValue = false) {
            string raw = ConfigurationManager.AppSettings[key];
            return bool.TryParse(raw, out bool v) ? v : defaultValue;
        }

        /// <summary>
        /// Retrieves a string value from the application's AppSettings.
        /// </summary>
        /// <param name="key">The key of the setting.</param>
        /// <param name="defaultValue">The default value to return if the setting is not found or empty.</param>
        /// <returns>The trimmed string value, or the default value if not found or empty.</returns>
        public static string GetString(string key, string defaultValue = "") {
            string v = ConfigurationManager.AppSettings[key];
            return string.IsNullOrWhiteSpace(v) ? defaultValue : v.Trim();
        }

        /// <summary>
        /// Gets the main form's start position from configuration, defaulting to CenterScreen if not set or invalid.
        /// </summary>
        public static FormStartPosition MainFormStartPosition
        {
            get
            {
                string value = ConfigurationManager.AppSettings["MainFormStartPosition"];

                return Enum.TryParse(value, true, out FormStartPosition result)
                    ? result
                    : FormStartPosition.CenterScreen;
            }
        }

        /// <summary>
        /// Retrieves an integer value from the application's AppSettings.
        /// </summary>
        /// <param name="key">The key of the setting.</param>
        /// <param name="defaultValue">The default value to return if the setting is not found or invalid.</param>
        /// <returns>The parsed integer value, or the default value if parsing fails.</returns>
        public static int GetInt(string key, int defaultValue = 0) {
            string raw = ConfigurationManager.AppSettings[key];
            return int.TryParse(raw, out int v) ? v : defaultValue;
        }
    }
}
