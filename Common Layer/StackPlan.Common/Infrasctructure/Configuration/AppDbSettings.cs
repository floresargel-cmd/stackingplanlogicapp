using StackPlan.Application.Interfaces;
using StackPlan.Domain.Entities;
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace StackPlan.Infrasctructure.Configuration
{
    /// <summary>
    /// Provides application-level database configuration settings and helper methods for accessing connection strings and app settings.
    /// This sealed class implements <see cref="IAppDbSettings"/> and loads database configurations from the application configuration file.
    /// </summary>
    public sealed class AppDbSettings : IAppDbSettings
    {
        /// <summary>
        /// Gets the database configuration for the Enterprise Data Warehouse (EDW) connection.
        /// </summary>
        public DatabaseConfig Edw { get; }

        /// <summary>
        /// Gets the database configuration for the StackPlan Live connection.
        /// </summary>
        public DatabaseConfig StackPlan { get; }

        /// <summary>
        /// Gets the database configuration for the StackPlan Test connection.
        /// </summary>
        public DatabaseConfig StackPlanTest { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="AppDbSettings"/> class.
        /// Loads the EDW and StackPlan Live connection configurations from the application configuration file.
        /// </summary>
        public AppDbSettings() {
            Edw = LoadConnection("Edw");
            StackPlan = LoadConnection("StackPlanLive");

        }

        /// <summary>
        /// Loads a database connection configuration from the application configuration file by name.
        /// </summary>
        /// <param name="name">The name of the connection string to retrieve from the configuration file.</param>
        /// <returns>A <see cref="DatabaseConfig"/> object containing the parsed connection string details.</returns>
        /// <exception cref="ConfigurationErrorsException">
        /// Thrown when the connection string is not found in the configuration file or when the connection string is empty.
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
        /// Retrieves a boolean value from the application settings.
        /// </summary>
        /// <param name="key">The key of the application setting to retrieve.</param>
        /// <param name="defaultValue">The default value to return if the key is not found or cannot be parsed. Default is <c>false</c>.</param>
        /// <returns>The parsed boolean value if successful; otherwise, the specified default value.</returns>
        public static bool GetBool(string key, bool defaultValue = false) {
            string raw = ConfigurationManager.AppSettings[key];
            return bool.TryParse(raw, out bool v) ? v : defaultValue;
        }

        /// <summary>
        /// Retrieves a string value from the application settings.
        /// </summary>
        /// <param name="key">The key of the application setting to retrieve.</param>
        /// <param name="defaultValue">The default value to return if the key is not found or is empty. Default is an empty string.</param>
        /// <returns>The trimmed string value if found and not empty; otherwise, the specified default value.</returns>
        public static string GetString(string key, string defaultValue = "") {
            string v = ConfigurationManager.AppSettings[key];
            return string.IsNullOrWhiteSpace(v) ? defaultValue : v.Trim();
        }

        /// <summary>
        /// Gets the main form start position from the application settings.
        /// </summary>
        /// <value>
        /// The <see cref="FormStartPosition"/> value specified in the "MainFormStartPosition" application setting.
        /// Returns <see cref="FormStartPosition.CenterScreen"/> if the setting is not found or cannot be parsed.
        /// </value>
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
        /// Retrieves an integer value from the application settings.
        /// </summary>
        /// <param name="key">The key of the application setting to retrieve.</param>
        /// <param name="defaultValue">The default value to return if the key is not found or cannot be parsed. Default is <c>0</c>.</param>
        /// <returns>The parsed integer value if successful; otherwise, the specified default value.</returns>
        public static int GetInt(string key, int defaultValue = 0) {
            string raw = ConfigurationManager.AppSettings[key];
            return int.TryParse(raw, out int v) ? v : defaultValue;
        }


    }
}
