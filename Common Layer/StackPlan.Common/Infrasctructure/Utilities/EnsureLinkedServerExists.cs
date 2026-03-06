using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Utilities
{
    /// <summary>
    /// Provides validation methods for SQL Server linked servers.
    /// </summary>
    public static class LinkedServerValidator
    {
        /// <summary>
        /// Validates that a specified linked server exists in the SQL Server instance.
        /// </summary>
        /// <param name="connection">The SQL connection to use for the validation query.</param>
        /// <param name="transaction">The SQL transaction context for the validation query.</param>
        /// <param name="linkedServerName">The name of the linked server to validate.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the specified linked server does not exist.
        /// </exception>
        /// <remarks>
        /// This method executes a query to check the existence of the linked server with a 60-second timeout.
        /// If the linked server is not found, an <see cref="InvalidOperationException"/> is thrown with details about the missing server.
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
                    SqlParameterMapper.Add(parameters, "@serverName", SqlDbType.VarChar, linkedServerName, 128);
                });

            if (exists <= 0)
            {
                throw new InvalidOperationException($"Linked server '{linkedServerName}' does not exist.");
            }
        }
    }
}
