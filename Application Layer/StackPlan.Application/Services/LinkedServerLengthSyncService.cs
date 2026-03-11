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
    /// Provides functionality to synchronize length data from linked SQL servers.
    /// This service coordinates the retrieval and update of length information from remote database servers.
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
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL operations.</param>
        /// <param name="logger">The logger instance for recording service operations.</param>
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
        /// Updates length data from all configured linked servers.
        /// Sequentially processes updates from SAE01PRESS02 and SAE01PRESS01 servers.
        /// </summary>
        public void UpdateLengthsFromAllLinkedServers() {
            UpdateLengthFromLinkedServer("SAE01PRESS02");
            UpdateLengthFromLinkedServer("SAE01PRESS01");
        }

        /// <summary>
        /// Updates length data from a specific linked server.
        /// This operation validates the linked server existence and communication before performing the update
        /// within a transactional context.
        /// </summary>
        /// <param name="linkedServerName">The name of the linked server to synchronize data from.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="linkedServerName"/> is null, empty, or whitespace.</exception>
        /// <remarks>
        /// The operation is performed within a ReadCommitted transaction with a 300-second timeout for the update operation.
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
        /// Verifies communication with the specified linked server by executing a test query.
        /// </summary>
        /// <param name="connection">The active SQL connection.</param>
        /// <param name="transaction">The SQL transaction context.</param>
        /// <param name="linkedServerName">The name of the linked server to test communication with.</param>
        /// <remarks>
        /// The communication check is performed with a 60-second timeout.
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
        /// Sanitizes the linked server name to prevent SQL injection by escaping bracket characters.
        /// </summary>
        /// <param name="linkedServerName">The linked server name to sanitize.</param>
        /// <returns>The sanitized linked server name with escaped bracket characters.</returns>
        private static string SanitizeLinkedServerName(string linkedServerName) {
            return linkedServerName.Replace("]", "]]");
        }
    }
}
