using StackPlan.Application.Abstraction;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides functionality to execute SQL Server stored procedures without parameters.
    /// </summary>
    /// <remarks>
    /// This class implements <see cref="IStoredProcedureExecutor"/> and is intended for executing
    /// stored procedures that do not require input or output parameters. It validates the provided
    /// connection string and stored procedure name before execution. The command timeout can be customized.
    /// </remarks>
    public sealed class StoredProcedureExecutor : IStoredProcedureExecutor
    {
        /// <summary>
        /// Executes a stored procedure on the specified SQL Server database.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database.</param>
        /// <param name="storedProcedureName">The name of the stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">
        /// The command timeout in seconds. Defaults to 300 seconds (5 minutes).
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown if <paramref name="connectionString"/> or <paramref name="storedProcedureName"/> is null, empty, or whitespace.
        /// </exception>
        /// <remarks>
        /// This method opens a new SQL connection, executes the specified stored procedure using <see cref="SqlCommand.ExecuteNonQuery"/>, 
        /// and then closes the connection. No parameters are passed to the stored procedure.
        /// </remarks>
        public void Execute(string connectionString, string storedProcedureName, int commandTimeoutSeconds = 300) {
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
