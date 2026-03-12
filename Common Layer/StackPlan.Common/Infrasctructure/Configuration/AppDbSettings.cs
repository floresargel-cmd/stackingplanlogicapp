using StackPlan.Common.Application.Interfaces;
using StackPlan.Domain.Entities;
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace StackPlan.Common.Infrasctructure.Configuration
{
    /// <summary>
    /// Provides centralized access to database connection settings and application configuration values.
    /// This sealed class loads and manages connection strings from the app.config file and provides
    /// utility methods for retrieving typed configuration settings.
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
        /// Initializes a new instance of the <see cref="AppDbSettings"/> class.
        /// Loads the EDW and StackPlanLive connection strings from the app.config file.
        /// </summary>
        /// <exception cref="ConfigurationErrorsException">
        /// Thrown when a required connection string is not found or is empty in the app.config.
        /// </exception>
        public AppDbSettings() {
            Edw = LoadConnection("Edw");
            StackPlan = LoadConnection("StackPlanLive");

        }

        /// <summary>
        /// Loads and parses a connection string from the app.config by name.
        /// </summary>
        /// <param name="name">The name of the connection string to load.</param>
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
        /// <param name="key">The configuration key to retrieve.</param>
        /// <param name="defaultValue">The default value to return if the key is not found or cannot be parsed. Default is false.</param>
        /// <returns>The boolean value from the configuration, or the default value if not found or invalid.</returns>
        public static bool GetBool(string key, bool defaultValue = false) {
            string raw = ConfigurationManager.AppSettings[key];
            return bool.TryParse(raw, out bool v) ? v : defaultValue;
        }

        /// <summary>
        /// Retrieves a string value from the application settings.
        /// </summary>
        /// <param name="key">The configuration key to retrieve.</param>
        /// <param name="defaultValue">The default value to return if the key is not found or is empty. Default is an empty string.</param>
        /// <returns>The trimmed string value from the configuration, or the default value if not found or empty.</returns>
        public static string GetString(string key, string defaultValue = "") {
            string v = ConfigurationManager.AppSettings[key];
            return string.IsNullOrWhiteSpace(v) ? defaultValue : v.Trim();
        }

        /// <summary>
        /// Gets the main form's start position from the application settings.
        /// Reads the "MainFormStartPosition" key and parses it to a <see cref="FormStartPosition"/> enum value.
        /// </summary>
        /// <returns>
        /// The <see cref="FormStartPosition"/> value specified in the configuration,
        /// or <see cref="FormStartPosition.CenterScreen"/> if not found or invalid.
        /// </returns>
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
        /// <param name="key">The configuration key to retrieve.</param>
        /// <param name="defaultValue">The default value to return if the key is not found or cannot be parsed. Default is 0.</param>
        /// <returns>The integer value from the configuration, or the default value if not found or invalid.</returns>
        public static int GetInt(string key, int defaultValue = 0) {
            string raw = ConfigurationManager.AppSettings[key];
            return int.TryParse(raw, out int v) ? v : defaultValue;
        }


    }
}
