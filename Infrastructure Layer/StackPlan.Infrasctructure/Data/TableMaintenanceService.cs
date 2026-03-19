using StackPlan.Application.Abstraction;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides maintenance operations for database tables, such as truncation.
    /// Implements <see cref="ITableMaintenanceService"/> and restricts operations
    /// to a predefined whitelist of allowed table names for safety.
    /// </summary>
    public sealed class TableMaintenanceService : ITableMaintenanceService
    {
        /// <summary>
        /// The set of table names that are permitted to be truncated.
        /// Comparisons are case-insensitive.
        /// </summary>
        private static readonly HashSet<string> AllowedTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "epicsProduction2"
        };

        /// <summary>
        /// Truncates the specified table within the provided SQL connection and transaction,
        /// removing all rows without logging individual row deletions.
        /// Only tables listed in <see cref="AllowedTables"/> may be truncated.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> to the target database.</param>
        /// <param name="tx">The <see cref="SqlTransaction"/> under which the truncate command executes.</param>
        /// <param name="tableName">
        /// The name of the table to truncate. Must be a non-empty string and must exist
        /// in the <see cref="AllowedTables"/> whitelist.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="conn"/> or <paramref name="tx"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="tableName"/> is <c>null</c>, empty, or whitespace.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <paramref name="tableName"/> is not in the allowed tables whitelist.
        /// </exception>
        public void TruncateTable(SqlConnection conn, SqlTransaction tx, string tableName) {
            if (conn == null)
            {
                throw new ArgumentNullException(nameof(conn));
            }

            if (tx == null)
            {
                throw new ArgumentNullException(nameof(tx));
            }

            if (string.IsNullOrWhiteSpace(tableName))
            {
                throw new ArgumentException("Table name is required.", nameof(tableName));
            }

            if (!AllowedTables.Contains(tableName))
            {
                throw new InvalidOperationException($"Table '{tableName}' is not allowed for truncate.");
            }

            string sql = $"TRUNCATE TABLE dbo.[{tableName}]";

            using (SqlCommand cmd = new SqlCommand(sql, conn, tx))
            {
                _ = cmd.ExecuteNonQuery();
            }
        }
    }
}
