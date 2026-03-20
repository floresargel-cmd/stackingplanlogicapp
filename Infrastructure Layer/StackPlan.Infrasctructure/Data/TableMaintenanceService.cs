using StackPlan.Application.Abstraction;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides maintenance operations for database tables, such as truncation.
    /// Only tables explicitly listed in the <see cref="AllowedTables"/> whitelist can be targeted,
    /// preventing accidental or unauthorized data loss.
    /// </summary>
    public sealed class TableMaintenanceService : ITableMaintenanceService
    {
        /// <summary>
        /// The set of table names that are permitted for truncation operations.
        /// Comparisons are case-insensitive.
        /// </summary>
        private static readonly HashSet<string> AllowedTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "epicsProduction2"
        };

        /// <summary>
        /// Truncates all rows from the specified table within the given transaction.
        /// The table name must be present in the <see cref="AllowedTables"/> whitelist;
        /// otherwise, an <see cref="InvalidOperationException"/> is thrown.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> to the target database.</param>
        /// <param name="tx">The <see cref="SqlTransaction"/> under which the truncate command is executed.</param>
        /// <param name="tableName">
        /// The name of the table to truncate. Must match an entry in <see cref="AllowedTables"/>.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="conn"/> or <paramref name="tx"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="tableName"/> is <see langword="null"/>, empty, or whitespace.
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
