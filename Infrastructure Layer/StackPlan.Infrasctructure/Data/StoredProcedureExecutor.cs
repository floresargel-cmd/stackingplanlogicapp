using StackPlan.Application.Abstraction;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides a sealed implementation of <see cref="IStoredProcedureExecutor"/> that executes
    /// SQL Server stored procedures using <see cref="SqlConnection"/> and <see cref="SqlCommand"/>.
    /// </summary>
    public sealed class StoredProcedureExecutor : IStoredProcedureExecutor
    {
        /// <summary>
        /// Executes a SQL Server stored procedure that does not return a result set.
        /// Opens a connection, runs the specified stored procedure, and disposes of all resources upon completion.
        /// </summary>
        /// <param name="connectionString">
        /// The SQL Server connection string used to establish the database connection.
        /// Must not be <see langword="null"/>, empty, or whitespace.
        /// </param>
        /// <param name="storedProcedureName">
        /// The name of the stored procedure to execute.
        /// Must not be <see langword="null"/>, empty, or whitespace.
        /// </param>
        /// <param name="commandTimeoutSeconds">
        /// The time in seconds to wait for the command to execute before timing out. Defaults to 300 seconds (5 minutes).
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="connectionString"/> or <paramref name="storedProcedureName"/> is
        /// <see langword="null"/>, empty, or consists only of whitespace.
        /// </exception>
        /// <exception cref="SqlException">
        /// Thrown when a SQL Server error occurs while opening the connection or executing the stored procedure.
        /// </exception>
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
