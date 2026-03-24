using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality to synchronize press work orders from configured press servers
    /// into the StackPlan system using a SQL execution strategy.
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
        /// <param name="sqlExecutionStrategy">The SQL execution strategy to use for database operations.</param>
        /// <param name="logger">The logger for logging sync operations.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if any of the constructor parameters are null.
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
        /// Synchronizes work orders for all configured press servers.
        /// </summary>
        public void SyncAllConfiguredPressWorkorders() {
            SyncPressWorkorders("SAE01PRESS01");
            SyncPressWorkorders("SAE01PRESS02");
        }

        /// <summary>
        /// Synchronizes work orders for a specific press server.
        /// </summary>
        /// <param name="pressServer">The name of the press server to synchronize.</param>
        /// <exception cref="ArgumentException">
        /// Thrown if <paramref name="pressServer"/> is null, empty, or whitespace.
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
        /// Sanitizes the server name for safe use in SQL scripts by escaping closing brackets.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name.</returns>
        private static string SanitizeServerName(string serverName) {
            return serverName.Replace("]", "]]");
        }
    }
}
