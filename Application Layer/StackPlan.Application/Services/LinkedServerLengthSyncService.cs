using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Common.Infrasctructure.Utilities;
using StackPlan.Domain.Constants;
using System;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality to synchronize length data from linked SQL servers into the StackPlan database.
    /// Handles validation, communication checks, and execution of update scripts for specified linked servers.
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
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for transactional operations.</param>
        /// <param name="logger">The logger instance for logging information and errors.</param>
        /// <exception cref="ArgumentNullException">Thrown if any dependency is null.</exception>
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
        /// Invokes <see cref="UpdateLengthFromLinkedServer"/> for each known linked server.
        /// </summary>
        public void UpdateLengthsFromAllLinkedServers() {
            UpdateLengthFromLinkedServer("SAE01PRESS02");
            UpdateLengthFromLinkedServer("SAE01PRESS01");
        }

        /// <summary>
        /// Updates length data from a specific linked server.
        /// Validates the server, checks communication, and executes the update script within a transaction.
        /// </summary>
        /// <param name="linkedServerName">The name of the linked server to update from.</param>
        /// <exception cref="ArgumentException">Thrown if <paramref name="linkedServerName"/> is null or whitespace.</exception>
        public void UpdateLengthFromLinkedServer(string linkedServerName) {
            if (string.IsNullOrWhiteSpace(linkedServerName))
            {
                throw new ArgumentException("Linked server name is required.", nameof(linkedServerName));
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    // Ensure the linked server exists and is reachable
                    LinkedServerValidator.EnsureLinkedServerExists(connection, transaction, linkedServerName);
                    EnsureLinkedServerCommunication(connection, transaction, linkedServerName);

                    // Prepare and execute the update script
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
        /// Checks communication with the specified linked server by executing a test query.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">The SQL transaction to use.</param>
        /// <param name="linkedServerName">The name of the linked server to check.</param>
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
        /// Sanitizes the linked server name for safe use in SQL scripts by escaping closing brackets.
        /// </summary>
        /// <param name="linkedServerName">The linked server name to sanitize.</param>
        /// <returns>The sanitized linked server name.</returns>
        private static string SanitizeLinkedServerName(string linkedServerName) {
            return linkedServerName.Replace("]", "]]");
        }
    }
}
