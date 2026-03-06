using StackPlan.Application.Abstraction;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    public sealed class StoredProcedureExecutor : IStoredProcedureExecutor
    {
        public void Execute(string connectionString, string storedProcedureName, int commandTimeoutSeconds = 300)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            if (string.IsNullOrWhiteSpace(storedProcedureName))
            {
                throw new ArgumentException("Stored procedure name is required.", nameof(storedProcedureName));
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(storedProcedureName, conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = commandTimeoutSeconds;

                conn.Open();
                _ = cmd.ExecuteNonQuery();
            }
        }
    }
}
