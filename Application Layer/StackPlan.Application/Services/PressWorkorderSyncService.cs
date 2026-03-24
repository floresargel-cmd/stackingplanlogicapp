using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;

namespace StackPlan.Application.Services
{
    public sealed class PressWorkorderSyncService : IPressWorkorderSyncService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public PressWorkorderSyncService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void SyncAllConfiguredPressWorkorders() {
            SyncPressWorkorders("SAE01PRESS01");
            SyncPressWorkorders("SAE01PRESS02");
        }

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

        private static string SanitizeServerName(string serverName) {
            return serverName.Replace("]", "]]");
        }
    }
}
