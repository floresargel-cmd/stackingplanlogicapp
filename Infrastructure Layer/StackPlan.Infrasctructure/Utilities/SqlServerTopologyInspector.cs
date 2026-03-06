using System;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Utilities
{
    public static class SqlServerTopologyInspector
    {
        public static string GetDataSource(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(connectionString);
            return builder.DataSource ?? string.Empty;
        }

        public static string GetInitialCatalog(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(connectionString);
            return builder.InitialCatalog ?? string.Empty;
        }

        public static bool IsSameSqlServerInstance(string firstConnectionString, string secondConnectionString)
        {
            string first = NormalizeServerName(GetDataSource(firstConnectionString));
            string second = NormalizeServerName(GetDataSource(secondConnectionString));

            return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeServerName(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Trim().ToUpperInvariant();
        }
    }
}
