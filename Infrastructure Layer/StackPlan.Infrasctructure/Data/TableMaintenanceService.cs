using StackPlan.Application.Abstraction;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    public sealed class TableMaintenanceService : ITableMaintenanceService
    {
        private static readonly HashSet<string> AllowedTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "epicsProduction2"
        };

        public void TruncateTable(SqlConnection conn, SqlTransaction tx, string tableName)
        {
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
