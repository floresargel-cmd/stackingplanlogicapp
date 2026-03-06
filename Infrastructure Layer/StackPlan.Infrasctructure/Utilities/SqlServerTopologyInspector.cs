using System;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Utilities
{
    /// <summary>
    /// Provides helper methods to extract SQL Server topology information from a connection string.
    /// </summary>
    public static class SqlServerTopologyInspector
    {
        /// <summary>
        /// Extracts the <c>Data Source</c> (server name or network address) from a SQL Server connection string.
        /// </summary>
        /// <param name="connectionString">A SQL Server connection string. Must not be <c>null</c>, empty, or whitespace.</param>
        /// <returns>The <c>Data Source</c> value from the connection string, or an empty string if the builder returns <c>null</c>.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is <c>null</c>, empty, or consists only of white-space characters.</exception>
        public static string GetDataSource(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(connectionString);
            return builder.DataSource ?? string.Empty;
        }

        /// <summary>
        /// Extracts the <c>Initial Catalog</c> (database name) from a SQL Server connection string.
        /// </summary>
        /// <param name="connectionString">A SQL Server connection string. Must not be <c>null</c>, empty, or whitespace.</param>
        /// <returns>The <c>Initial Catalog</c> (database) value from the connection string, or an empty string if the builder returns <c>null</c>.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is <c>null</c>, empty, or consists only of white-space characters.</exception>
        public static string GetInitialCatalog(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(connectionString);
            return builder.InitialCatalog ?? string.Empty;
        }

        /// <summary>
        /// Determines whether two connection strings target the same SQL Server instance.
        /// </summary>
        /// <param name="firstConnectionString">The first SQL Server connection string. Must not be <c>null</c>, empty, or whitespace.</param>
        /// <param name="secondConnectionString">The second SQL Server connection string. Must not be <c>null</c>, empty, or whitespace.</param>
        /// <returns><c>true</c> if both connection strings have the same normalized <c>Data Source</c>; otherwise, <c>false</c>.</returns>
        /// <exception cref="ArgumentException">Thrown when either connection string is <c>null</c>, empty, or whitespace (propagated from <see cref="GetDataSource"/>).</exception>
        /// <remarks>
        /// Comparison is case-insensitive and ignores leading/trailing whitespace. Only the <c>Data Source</c> portion of the
        /// connection strings is compared; port numbers or instance names embedded in the data source are compared as part of the string.
        /// </remarks>
        public static bool IsSameSqlServerInstance(string firstConnectionString, string secondConnectionString)
        {
            string first = NormalizeServerName(GetDataSource(firstConnectionString));
            string second = NormalizeServerName(GetDataSource(secondConnectionString));

            return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Normalizes a server name by trimming and converting to upper invariant.
        /// </summary>
        /// <param name="value">Server name to normalize.</param>
        /// <returns>Normalized server name or an empty string if <paramref name="value"/> is <c>null</c>, empty, or whitespace.</returns>
        private static string NormalizeServerName(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Trim().ToUpperInvariant();
        }
    }
}
