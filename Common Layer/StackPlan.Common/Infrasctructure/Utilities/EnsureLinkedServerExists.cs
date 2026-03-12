using StackPlan.Common.Data;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Common.Infrasctructure.Utilities
{
    /// <summary>
    /// Provides validation utilities for SQL Server linked server operations.
    /// </summary>
    /// <remarks>
    /// This static utility class is used to verify the existence and availability of SQL Server linked servers
    /// before attempting operations that depend on them. Linked servers enable access to distributed data
    /// sources and queries across multiple SQL Server instances or heterogeneous data sources.
    /// </remarks>
    public static class LinkedServerValidator
    {
        /// <summary>
        /// Validates that a specified linked server exists in the SQL Server instance.
        /// </summary>
        /// <param name="connection">
        /// The active SQL connection to the SQL Server instance where the linked server should exist.
        /// Must be in an open state before calling this method.
        /// </param>
        /// <param name="transaction">
        /// The SQL transaction context for the validation query. This ensures the validation
        /// is performed within the same transactional boundary as other database operations.
        /// </param>
        /// <param name="linkedServerName">
        /// The name of the linked server to validate. Maximum length is 128 characters.
        /// This should match the exact name of the linked server as configured in SQL Server.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the specified linked server does not exist in the SQL Server instance.
        /// The exception message includes the name of the missing linked server.
        /// </exception>
        /// <exception cref="SqlException">
        /// Thrown when a database error occurs during the validation query execution.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the required parameters (connection, transaction, or linkedServerName) are null.
        /// </exception>
        /// <remarks>
        /// <para>
        /// This method executes a scalar query against the SQL Server system catalog to check for
        /// the existence of the specified linked server. The validation is performed within the
        /// provided transaction context with a 60-second command timeout.
        /// </para>
        /// <para>
        /// The method queries the sys.servers system view to determine if a linked server with the
        /// specified name exists. A result greater than 0 indicates the linked server exists.
        /// </para>
        /// <para>
        /// This validation should be called before attempting to execute distributed queries or
        /// operations that require the linked server to be available.
        /// </para>
        /// </remarks>
        /// <example>
        /// <code>
        /// using (var connection = new SqlConnection(connectionString))
        /// {
        ///     connection.Open();
        ///     using (var transaction = connection.BeginTransaction())
        ///     {
        ///         try
        ///         {
        ///             LinkedServerValidator.EnsureLinkedServerExists(
        ///                 connection, 
        ///                 transaction, 
        ///                 "MyLinkedServer");
        ///             
        ///             // Proceed with operations requiring the linked server
        ///             transaction.Commit();
        ///         }
        ///         catch (InvalidOperationException ex)
        ///         {
        ///             // Handle missing linked server
        ///             transaction.Rollback();
        ///             throw;
        ///         }
        ///     }
        /// }
        /// </code>
        /// </example>
        /// <seealso cref="SqlCommandHelper"/>
        /// <seealso cref="SqlParameterMapper"/>
        /// <seealso cref="LinkedServerSqlScripts"/>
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
