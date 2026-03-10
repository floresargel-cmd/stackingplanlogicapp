using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Logging;
using StackPlan.Infrasctructure.Utilities;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for synchronizing length data from linked SQL servers.
    /// Coordinates transaction-based updates and validates linked server connectivity.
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
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger instance for recording operation results.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the parameters is null.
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
        /// Updates length data from all configured linked servers sequentially.
        /// Currently processes SAE01PRESS02 and SAE01PRESS01 servers.
        /// </summary>
        public void UpdateLengthsFromAllLinkedServers() {
            UpdateLengthFromLinkedServer("SAE01PRESS02");
            UpdateLengthFromLinkedServer("SAE01PRESS01");
        }

        /// <summary>
        /// Updates length data from a specific linked server within a database transaction.
        /// Validates linked server existence and communication before executing the update.
        /// </summary>
        /// <param name="linkedServerName">The name of the linked server to synchronize from.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="linkedServerName"/> is null, empty, or whitespace.
        /// </exception>
        /// <remarks>
        /// The operation is executed within a ReadCommitted transaction with a 300-second timeout.
        /// Logs completion information after successful update.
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
                }, IsolationLevel.ReadCommitted);

            _logger.Info($"Length update completed from linked server '{linkedServerName}'.");
        }

        /// <summary>
        /// Verifies that the linked server is reachable and responsive by executing a test query.
        /// </summary>
        /// <param name="connection">The active SQL connection.</param>
        /// <param name="transaction">The transaction context for the operation.</param>
        /// <param name="linkedServerName">The name of the linked server to test.</param>
        /// <remarks>
        /// Executes with a 60-second timeout. Throws an exception if communication fails.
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
        /// Sanitizes the linked server name for safe use in SQL queries by escaping bracket characters.
        /// </summary>
        /// <param name="linkedServerName">The linked server name to sanitize.</param>
        /// <returns>A sanitized version of the linked server name with escaped brackets.</returns>
        /// <remarks>
        /// Replaces single right brackets (]) with double right brackets (]]) to prevent SQL injection.
        /// </remarks>
        private static string SanitizeLinkedServerName(string linkedServerName) {
            return linkedServerName.Replace("]", "]]");
        }
    }
}
