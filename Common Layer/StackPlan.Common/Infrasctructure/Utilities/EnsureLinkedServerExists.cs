using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Utilities
{
    /// <summary>
    /// Provides validation utilities for SQL Server linked server operations.
    /// </summary>
    public static class LinkedServerValidator
    {
        /// <summary>
        /// Validates that a specified linked server exists in the SQL Server instance.
        /// </summary>
        /// <param name="connection">The SQL connection to use for validation.</param>
        /// <param name="transaction">The SQL transaction context for the validation query.</param>
        /// <param name="linkedServerName">The name of the linked server to validate.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the specified linked server does not exist.
        /// </exception>
        /// <remarks>
        /// This method executes a scalar query to check for the existence of the linked server.
        /// The validation is performed within the provided transaction context with a 60-second timeout.
        /// </remarks>
        public static void EnsureLinkedServerExists(
            SqlConnection connection,
            SqlTransaction transaction,
            string linkedServerName) {
            int exists = SqlCommandHelper.ExecuteScalar<int>(
                connection,
                transaction,
                 LinkedServerSqlScripts.CheckLinkedServerExists,
                60,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@linkedServerName", SqlDbType.VarChar, linkedServerName, 128);
                });

            if (exists <= 0)
            {
                throw new InvalidOperationException($"Linked server '{linkedServerName}' does not exist.");
            }
        }
    }
}
