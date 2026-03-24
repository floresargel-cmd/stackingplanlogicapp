using StackPlan.Common.Data;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Common.Infrasctructure.Utilities
{
    /// <summary>
    /// Provides utility methods for validating the existence of SQL Server linked servers.
    /// </summary>
    public static class LinkedServerValidator
    {
        /// <summary>
        /// Ensures that a specified linked server exists in the SQL Server instance.
        /// Executes a scalar query to check for the existence of the linked server using the provided
        /// <paramref name="connection"/> and <paramref name="transaction"/> context.
        /// Throws an <see cref="InvalidOperationException"/> if the linked server does not exist.
        /// </summary>
        /// <param name="connection">The <see cref="SqlConnection"/> to use for the query.</param>
        /// <param name="transaction">The <see cref="SqlTransaction"/> to use for the query.</param>
        /// <param name="linkedServerName">The name of the linked server to check.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown if the specified linked server does not exist.
        /// </exception>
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
