using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Common.Infrasctructure.Utilities;
using StackPlan.Domain.Constants;
using System;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for synchronizing length data from linked SQL servers to the StackPlan database.
    /// </summary>
    public sealed class LinkedServerLengthSyncService : ILinkedServerLengthSyncService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="LinkedServerLengthSyncService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for managing database operations.</param>
        /// <param name="logger">The logger for recording synchronization events and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
        /// </exception>
        public LinkedServerLengthSyncService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Updates length data from all configured linked servers in sequence.
        /// Currently synchronizes from SAE01PRESS02 and SAE01PRESS01.
        /// </summary>
        public void UpdateLengthsFromAllLinkedServers() {
            UpdateLengthFromLinkedServer("SAE01PRESS02");
            UpdateLengthFromLinkedServer("SAE01PRESS01");
        }

        /// <summary>
        /// Updates length data from a specific linked server.
        /// Validates the linked server exists and is accessible before performing the update operation.
        /// The operation is executed within a transaction to ensure data consistency.
        /// </summary>
        /// <param name="linkedServerName">The name of the linked server to synchronize from.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="linkedServerName"/> is null, empty, or whitespace.
        /// </exception>
        /// <remarks>
        /// This method performs the following operations:
        /// 1. Validates the linked server exists
        /// 2. Verifies communication with the linked server
        /// 3. Executes the length update query (timeout: 300 seconds)
        /// 4. Logs the completion status
        /// All operations are executed within a transactional context.
        /// </remarks>
        public void UpdateLengthFromLinkedServer(string linkedServerName) {
            if (string.IsNullOrWhiteSpace(linkedServerName))
            {
                throw new ArgumentException("Linked server name is required.", nameof(linkedServerName));
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    LinkedServerValidator.EnsureLinkedServerExists(connection, transaction, linkedServerName);
                    EnsureLinkedServerCommunication(connection, transaction, linkedServerName);

                    string sql = string.Format(
                        LinkedServerSqlScripts.UpdateLengthFromLinkedServerTemplate,
                        SanitizeLinkedServerName(linkedServerName));

                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        sql,
                        300);
                });

            _logger.Info($"Length update completed from linked server '{linkedServerName}'.");
        }

        /// <summary>
        /// Ensures that the linked server is accessible and can respond to queries.
        /// </summary>
        /// <param name="connection">The active SQL connection.</param>
        /// <param name="transaction">The current SQL transaction.</param>
        /// <param name="linkedServerName">The name of the linked server to verify.</param>
        /// <remarks>
        /// Executes a communication check query with a 60-second timeout.
        /// </remarks>
        private void EnsureLinkedServerCommunication(SqlConnection connection, SqlTransaction transaction, string linkedServerName) {
            string sql = string.Format(
                LinkedServerSqlScripts.CheckLinkedServerCommunicationTemplate,
                SanitizeLinkedServerName(linkedServerName));

            _ = _sqlExecutionStrategy.ExecuteScalar<int>(
                connection,
                transaction,
                sql,
                60);
        }

        /// <summary>
        /// Sanitizes a linked server name to prevent SQL injection by escaping square brackets.
        /// </summary>
        /// <param name="linkedServerName">The linked server name to sanitize.</param>
        /// <returns>The sanitized linked server name with escaped square brackets.</returns>
        /// <remarks>
        /// Replaces ']' with ']]' to properly escape brackets in SQL identifiers.
        /// </remarks>
        private static string SanitizeLinkedServerName(string linkedServerName) {
            return linkedServerName.Replace("]", "]]");
        }
    }
}
