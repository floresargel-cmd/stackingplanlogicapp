using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    public sealed class LinkedServerLengthSyncService : ILinkedServerLengthSyncService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public LinkedServerLengthSyncService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger)
        {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void UpdateLengthsFromAllLinkedServers()
        {
            UpdateLengthFromLinkedServer("SAE01PRESS02");
            UpdateLengthFromLinkedServer("SAE01PRESS01");
        }

        public void UpdateLengthFromLinkedServer(string linkedServerName)
        {
            if (string.IsNullOrWhiteSpace(linkedServerName))
            {
                throw new ArgumentException("Linked server name is required.", nameof(linkedServerName));
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                IsolationLevel.ReadCommitted,
                (connection, transaction) =>
                {
                    EnsureLinkedServerExists(connection, transaction, linkedServerName);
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

        private void EnsureLinkedServerExists(SqlConnection connection, SqlTransaction transaction, string linkedServerName)
        {
            int exists = _sqlExecutionStrategy.ExecuteScalar<int>(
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

        private void EnsureLinkedServerCommunication(SqlConnection connection, SqlTransaction transaction, string linkedServerName)
        {
            string sql = string.Format(
                LinkedServerSqlScripts.CheckLinkedServerCommunicationTemplate,
                SanitizeLinkedServerName(linkedServerName));

            _ = _sqlExecutionStrategy.ExecuteScalar<int>(
                connection,
                transaction,
                sql,
                60);
        }

        private static string SanitizeLinkedServerName(string linkedServerName)
        {
            return linkedServerName.Replace("]", "]]");
        }
    }
}
