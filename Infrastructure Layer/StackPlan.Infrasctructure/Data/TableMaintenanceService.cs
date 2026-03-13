using StackPlan.Application.Abstraction;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides database table maintenance operations with built-in security controls.
    /// </summary>
    /// <remarks>
    /// This service enforces a whitelist approach to table maintenance operations,
    /// allowing only pre-approved tables to be modified. All operations are executed
    /// within the context of a provided transaction.
    /// </remarks>
    public sealed class TableMaintenanceService : ITableMaintenanceService
    {
        /// <summary>
        /// Defines the whitelist of table names that are allowed for maintenance operations.
        /// </summary>
        /// <remarks>
        /// Table name comparisons are case-insensitive. Only tables in this set can be
        /// truncated using the <see cref="TruncateTable"/> method.
        /// </remarks>
        private static readonly HashSet<string> AllowedTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "epicsProduction2"
        };

        /// <summary>
        /// Truncates the specified database table within a transactional context.
        /// </summary>
        /// <param name="conn">The open SQL connection to use for the operation.</param>
        /// <param name="tx">The SQL transaction within which to execute the truncate operation.</param>
        /// <param name="tableName">The name of the table to truncate. Must be in the allowed tables list.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="conn"/> or <paramref name="tx"/> is null.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="tableName"/> is null, empty, or whitespace.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <paramref name="tableName"/> is not in the allowed tables whitelist.
        /// </exception>
        /// <remarks>
        /// This operation removes all rows from the specified table using the SQL TRUNCATE TABLE command.
        /// The table name is validated against a whitelist to prevent unauthorized table modifications.
        /// The operation is performed in the dbo schema.
        /// </remarks>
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
