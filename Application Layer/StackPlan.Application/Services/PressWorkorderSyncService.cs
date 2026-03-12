using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality to synchronize press workorder data from external press servers 
    /// to the StackPlan database.
    /// </summary>
    public sealed class PressWorkorderSyncService : IPressWorkorderSyncService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="PressWorkorderSyncService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The strategy used to execute SQL commands and transactions.</param>
        /// <param name="logger">The logger instance for recording synchronization events and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
        /// </exception>
        public PressWorkorderSyncService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Synchronizes press workorders from all configured press servers (SAE01PRESS01 and SAE01PRESS02).
        /// </summary>
        public void SyncAllConfiguredPressWorkorders() {
            SyncPressWorkorders("SAE01PRESS01");
            SyncPressWorkorders("SAE01PRESS02");
        }

        /// <summary>
        /// Synchronizes press workorder data from the specified press server to the StackPlan database.
        /// The operation is executed within a database transaction and logs the sync progress.
        /// </summary>
        /// <param name="pressServer">The name of the press server to synchronize workorders from.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="pressServer"/> is null, empty, or contains only whitespace.
        /// </exception>
        public void SyncPressWorkorders(string pressServer) {
            if (string.IsNullOrWhiteSpace(pressServer))
            {
                throw new ArgumentException("Press server is required.", nameof(pressServer));
            }

            string sql = string.Format(
                PressWorkorderSqlScripts.SyncPressWorkordersTemplate,
                SanitizeServerName(pressServer));

            _logger.Info($"Starting press workorder sync for {pressServer}.");

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        sql,
                        300);

                    _logger.Info($"Press workorder sync completed for {pressServer}. Rows inserted: {rows}.");
                });
        }

        /// <summary>
        /// Sanitizes the server name by escaping right bracket characters to prevent SQL injection 
        /// when the server name is used in dynamic SQL statements.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name with right brackets escaped.</returns>
        private static string SanitizeServerName(string serverName) {
            return serverName.Replace("]", "]]");
        }
    }
}
