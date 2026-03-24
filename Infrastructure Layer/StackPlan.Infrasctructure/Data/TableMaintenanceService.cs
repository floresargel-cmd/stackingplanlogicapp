using StackPlan.Application.Abstraction;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides table maintenance operations for the application, specifically allowing truncation of permitted tables.
    /// </summary>
    /// <remarks>
    /// This service restricts truncation to a predefined set of allowed tables for safety.
    /// </remarks>
    public sealed class TableMaintenanceService : ITableMaintenanceService
    {
        /// <summary>
        /// The set of table names that are permitted to be truncated.
        /// </summary>
        private static readonly HashSet<string> AllowedTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "epicsProduction2"
        };

        /// <summary>
        /// Truncates the specified table within the context of an existing SQL connection and transaction.
        /// </summary>
        /// <param name="conn">The open <see cref="SqlConnection"/> to use for the operation.</param>
        /// <param name="tx">The <see cref="SqlTransaction"/> under which the truncate operation will be executed.</param>
        /// <param name="tableName">The name of the table to truncate. Must be in the allowed tables list.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="conn"/> or <paramref name="tx"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown if <paramref name="tableName"/> is null, empty, or whitespace.</exception>
        /// <exception cref="InvalidOperationException">Thrown if the specified table is not allowed to be truncated.</exception>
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
