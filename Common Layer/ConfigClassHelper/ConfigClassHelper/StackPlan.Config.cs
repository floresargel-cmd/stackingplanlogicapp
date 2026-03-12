using System;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;

namespace ConfigClassHelper
{
    /// <summary>
    /// Provides centralized access to application configuration values used by the StackPlan components.
    /// </summary>
    /// <remarks>
    /// This static helper exposes connection string values and retry/delay configuration loaded from
    /// the application's configuration file (<c>app.config</c> or <c>web.config</c>).
    /// Consumers should not cache the returned connection string values if the application supports
    /// configuration reloads at runtime.
    /// </remarks>
    public static class StackPlan
    {
        /// <summary>
        /// Gets the connection string or named entity configuration for the EWDEntities entry.
        /// </summary>
        /// <value>
        /// The connection string value defined under the <c>EWDEntities</c> entry in the application's configuration
        /// file (for example, <c>app.config</c> or <c>web.config</c>). This property accesses
        /// <c>ConfigurationManager.ConnectionStrings["EWDEntities"].ConnectionString</c>.
        /// </value>
        /// <exception cref="System.Configuration.ConfigurationErrorsException">
        /// Thrown if there is a configuration system error while retrieving connection strings.
        /// </exception>
        /// <exception cref="System.NullReferenceException">
        /// Thrown if the <c>EWDEntities</c> entry is not present in <see cref="ConfigurationManager.ConnectionStrings"/>.
        /// </exception>
        /// <remarks>
        /// Note: the implementation currently reads the connection string using the key <c>"EDWEntities"</c>.
        /// Ensure the configuration file contains the expected key. The naming used by this property summary
        /// and the actual configuration key should match for predictable behavior.
        /// </remarks>
        public static string EWDEntities { get { return ConfigurationManager.ConnectionStrings["EDWEntities"].ConnectionString; } }


        /// <summary>
        /// Gets the connection string for the primary StackPlan database.
        /// </summary>
        /// <value>
        /// The connection string value defined under the <c>StackPlanConnection</c> entry in the application's configuration file.
        /// </value>
        /// <exception cref="System.Configuration.ConfigurationErrorsException">
        /// Thrown if there is a configuration system error while retrieving connection strings.
        /// </exception>
        /// <exception cref="System.NullReferenceException">
        /// Thrown if the <c>StackPlanConnection</c> entry is not present in <see cref="ConfigurationManager.ConnectionStrings"/>.
        /// </exception>
        public static string ConnectionString_stackplan { get { return ConfigurationManager.ConnectionStrings["StackPlanConnection"].ConnectionString; } }

        /// <summary>
        /// Gets the connection string for the Test Stacked Plan database.
        /// </summary>
        /// <value>
        /// The connection string value defined under the <c>TestStackedPlanConnection</c> entry in the application's configuration file.
        /// </value>
        /// <exception cref="System.Configuration.ConfigurationErrorsException">
        /// Thrown if there is a configuration system error while retrieving connection strings.
        /// </exception>
        /// <exception cref="System.NullReferenceException">
        /// Thrown if the <c>TestStackedPlanConnection</c> entry is not present in <see cref="ConfigurationManager.ConnectionStrings"/>.
        /// </exception>
        public static string ConnectionString_Teststackedplan { get { return ConfigurationManager.ConnectionStrings["TestStackedPlanConnection"].ConnectionString; } }

        /// <summary>
        /// The default maximum number of retry attempts for transient operations.
        /// </summary>
        /// <remarks>
        /// Value is read from <c>appSettings["DefaultMaxRetries"]</c>. If the key is missing or not an integer,
        /// the fallback value of <c>5</c> is used.
        /// </remarks>
        public static readonly int DefaultMaxRetries = GetInt("DefaultMaxRetries", 5);

        /// <summary>
        /// The base backoff delay used when retrying transient operations.
        /// </summary>
        /// <remarks>
        /// Value is read from <c>appSettings["BaseDelayMilliseconds"]</c> and converted to milliseconds.
        /// If the key is missing or invalid, the fallback is <c>200</c> milliseconds.
        /// This value is intended to be combined with an exponential factor when implementing retries.
        /// </remarks>
        public static readonly TimeSpan BaseDelay = TimeSpan.FromMilliseconds(GetInt("BaseDelayMilliseconds", 200));

        /// <summary>
        /// The maximum backoff delay allowed for retry policies.
        /// </summary>
        /// <remarks>
        /// Value is read from <c>appSettings["MaxDelaySeconds"]</c> and converted to seconds.
        /// If the key is missing or invalid, the fallback is <c>5</c> seconds.
        /// </remarks>
        public static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(GetInt("MaxDelaySeconds", 5));

        /// <summary>
        /// Compares two SQL connection string builders to determine whether they refer to the same server
        /// and use the same authentication mode and credentials.
        /// </summary>
        /// <param name="edw">The first connection string builder (typically EDW).</param>
        /// <param name="stackplan">The second connection string builder (typically StackPlan).</param>
        /// <returns>
        /// <c>true</c> if both connection builders reference the same server (<see cref="SqlConnectionStringBuilder.DataSource"/>)
        /// and have equivalent authentication settings (both use integrated security or both use the same SQL user id);
        /// otherwise, <c>false</c>.
        /// </returns>
        /// <remarks>
        /// - Server comparison is case-insensitive.
        /// - Authentication is considered the same when <see cref="SqlConnectionStringBuilder.IntegratedSecurity"/>
        ///   matches for both builders and either integrated security is enabled or the <see cref="SqlConnectionStringBuilder.UserID"/>
        ///   values match (case-insensitive).
        /// </remarks>
        public static bool IsSameServerSameAuth(SqlConnectionStringBuilder edw, SqlConnectionStringBuilder stackplan)
        {
            bool sameServer = string.Equals(edw.DataSource, stackplan.DataSource, StringComparison.OrdinalIgnoreCase);
            bool sameAuth = edw.IntegratedSecurity == stackplan.IntegratedSecurity && (edw.IntegratedSecurity || string.Equals(edw.UserID, stackplan.UserID, StringComparison.OrdinalIgnoreCase));

            if (!sameServer || !sameAuth)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Helper that reads an integer from <c>ConfigurationManager.AppSettings</c> with a fallback.
        /// </summary>
        /// <param name="key">The app setting key to read.</param>
        /// <param name="defaultValue">The fallback value to return if the key is missing or not an integer.</param>
        /// <returns>The parsed integer value or <paramref name="defaultValue"/> when parsing fails.</returns>
        /// <remarks>
        /// This method centralizes robust parsing of integer app settings and avoids throwing exceptions
        /// for invalid or missing values; instead it returns a sensible default.
        /// </remarks>
        private static int GetInt(string key, int defaultValue)
        {
            var value = ConfigurationManager.AppSettings[key];
            return int.TryParse(value, out int result)
                ? result
                : defaultValue;
        }

        public static string GetLogDirectory()
        {
            string subFolder = ConfigurationManager.AppSettings["LogSubFolder"];

            if (string.IsNullOrWhiteSpace(subFolder))
                subFolder = "Logs"; // fallback safety

            string appPath = AppDomain.CurrentDomain.BaseDirectory;

            string fullPath = Path.Combine(appPath, subFolder);

            Directory.CreateDirectory(fullPath); // auto create if missing

            return fullPath;
        }

        public static string AppName
        {
            get
            {
                var value = ConfigurationManager.AppSettings["AppName"];
                return string.IsNullOrWhiteSpace(value) ? "Application" : value;
            }
        }
    }
}
