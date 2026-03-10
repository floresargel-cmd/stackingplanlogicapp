using StackPlan.Application.Abstraction;
using StackPlan.Application.Abstractions;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class BasketLookupService : IBasketLookupService
    {
        private readonly string _connectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public BasketLookupService(
            string connectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public string GetLastBasketId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastBasketIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastBasketId({sqlServerName})");
        }

        public string GetLastBasketLayerId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastBasketLayerIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastBasketLayerId({sqlServerName})");
        }

        public string GetLastCompletedBasketId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastCompletedBasketIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastCompletedBasketId({sqlServerName})");
        }

        public string GetLastCompletedBasketLayerId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastCompletedBasketLayerIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastCompletedBasketLayerId({sqlServerName})");
        }

        private string ExecuteSingleValue(string sql, string operationName) {
            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _connectionString,
                sql,
                120);

            if (table.Rows.Count == 0 || table.Columns.Count == 0)
            {
                _logger.Info($"{operationName}: no rows returned.");
                return string.Empty;
            }

            object result = table.Rows[0][0];

            if (result == null || result == DBNull.Value)
            {
                _logger.Info($"{operationName}: value is null.");
                return string.Empty;
            }

            string value = Convert.ToString(result);
            _logger.Info($"{operationName}: value loaded successfully.");
            return value ?? string.Empty;
        }

        private static string SanitizeServerName(string sqlServerName) {
            return string.IsNullOrWhiteSpace(sqlServerName)
                ? throw new ArgumentException("SQL Server name is required.", nameof(sqlServerName))
                : sqlServerName.Replace("]", "]]");
        }
    }
}
