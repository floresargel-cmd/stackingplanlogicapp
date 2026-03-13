using StackPlan.Common.Application.Interfaces;
using StackPlan.Domain.Entities;
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace StackPlan.Common.Infrasctructure.Configuration
{
    /// <summary>
    /// Provides configuration settings for database connections and application settings.
    /// This sealed class implements <see cref="IAppDbSettings"/> and loads connection strings from app.config.
    /// </summary>
    public sealed class AppDbSettings : IAppDbSettings
    {
        /// <summary>
        /// Gets the database configuration for the Enterprise Data Warehouse (EDW) connection.
        /// </summary>
        public DatabaseConfig Edw { get; }

        /// <summary>
        /// Gets the database configuration for the StackPlan source database connection.
        /// </summary>
        public DatabaseConfig StackPlanSourceDb { get; }

        /// <summary>
        /// Gets the database configuration for the StackPlan target database connection.
        /// </summary>
        public DatabaseConfig StackPlanTargetDb { get; }


        /// <summary>
        /// Initializes a new instance of the <see cref="AppDbSettings"/> class.
        /// Loads all database connection configurations from the app.config file.
        /// </summary>
        /// <exception cref="ConfigurationErrorsException">
        /// Thrown when a required connection string is not found or is empty in app.config.
        /// </exception>
        public AppDbSettings() {
            Edw = LoadConnection("Edw");
            StackPlanSourceDb = LoadConnection("StackPlanSourceDb");
            StackPlanTargetDb = LoadConnection("StackPlanTargetDb");
        }

        /// <summary>
        /// Loads a database connection configuration from the app.config file.
        /// </summary>
        /// <param name="name">The name of the connection string in the app.config file.</param>
        /// <returns>A <see cref="DatabaseConfig"/> object containing the parsed connection details.</returns>
        /// <exception cref="ConfigurationErrorsException">
        /// Thrown when the connection string with the specified name is not found or is empty.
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
        /// <param name="key">The key name in the appSettings section.</param>
        /// <param name="defaultValue">The default value to return if the key is not found or cannot be parsed. Default is false.</param>
        /// <returns>The boolean value from the configuration, or the default value if not found or invalid.</returns>
        public static bool GetBool(string key, bool defaultValue = false) {
            string raw = ConfigurationManager.AppSettings[key];
            return bool.TryParse(raw, out bool v) ? v : defaultValue;
        }

        /// <summary>
        /// Retrieves a string value from the application settings.
        /// </summary>
        /// <param name="key">The key name in the appSettings section.</param>
        /// <param name="defaultValue">The default value to return if the key is not found or is empty. Default is an empty string.</param>
        /// <returns>The trimmed string value from the configuration, or the default value if not found or empty.</returns>
        public static string GetString(string key, string defaultValue = "") {
            string v = ConfigurationManager.AppSettings[key];
            return string.IsNullOrWhiteSpace(v) ? defaultValue : v.Trim();
        }

        /// <summary>
        /// Gets the start position for the main application form from the configuration.
        /// </summary>
        /// <value>
        /// The <see cref="FormStartPosition"/> enum value from the "MainFormStartPosition" app setting.
        /// Defaults to <see cref="FormStartPosition.CenterScreen"/> if the setting is not found or invalid.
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
        /// <param name="key">The key name in the appSettings section.</param>
        /// <param name="defaultValue">The default value to return if the key is not found or cannot be parsed. Default is 0.</param>
        /// <returns>The integer value from the configuration, or the default value if not found or invalid.</returns>
        public static int GetInt(string key, int defaultValue = 0) {
            string raw = ConfigurationManager.AppSettings[key];
            return int.TryParse(raw, out int v) ? v : defaultValue;
        }


    }
}
