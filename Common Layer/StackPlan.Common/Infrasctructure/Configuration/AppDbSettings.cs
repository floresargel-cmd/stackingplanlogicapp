using StackPlan.Application.Interfaces;
using StackPlan.Domain.Entities;
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace StackPlan.Infrasctructure.Configuration
{
    /// <summary>
    /// Provides access to application database connection settings.
    /// </summary>
    /// <remarks>
    /// Implementations expose strongly-typed <see cref="DatabaseConfig"/> objects
    /// for each data store used by the application.
    /// </remarks>
    public sealed class AppDbSettings : IAppDbSettings
    {
        public DatabaseConfig Edw { get; }
        public DatabaseConfig StackPlan { get; }
        public DatabaseConfig StackPlanTest { get; }

        public AppDbSettings() {
            Edw = LoadConnection("Edw");
            StackPlan = LoadConnection("StackPlanLive");

        }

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

        public static bool GetBool(string key, bool defaultValue = false) {
            string raw = ConfigurationManager.AppSettings[key];
            return bool.TryParse(raw, out bool v) ? v : defaultValue;
        }

        public static string GetString(string key, string defaultValue = "") {
            string v = ConfigurationManager.AppSettings[key];
            return string.IsNullOrWhiteSpace(v) ? defaultValue : v.Trim();
        }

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


        public static int GetInt(string key, int defaultValue = 0) {
            string raw = ConfigurationManager.AppSettings[key];
            return int.TryParse(raw, out int v) ? v : defaultValue;
        }


    }
}
