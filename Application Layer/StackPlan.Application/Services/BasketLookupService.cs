using StackPlan.Application.Abstraction;
using StackPlan.Application.Abstractions;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides services for retrieving basket and basket layer identifiers from a SQL Server database.
    /// </summary>
    public sealed class BasketLookupService : IBasketLookupService
    {
        private readonly string _connectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="BasketLookupService"/> class.
        /// </summary>
        /// <param name="connectionString">The database connection string used for SQL operations.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and queries.</param>
        /// <param name="logger">The logger instance for recording operational information.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="connectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
        /// </exception>
        public BasketLookupService(
            string connectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Retrieves the most recent basket identifier from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server to query.</param>
        /// <returns>
        /// The last basket identifier as a string, or an empty string if no basket is found or the value is null.
        /// </returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sqlServerName"/> is null or whitespace.</exception>
        public string GetLastBasketId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastBasketIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastBasketId({sqlServerName})");
        }

        /// <summary>
        /// Retrieves the most recent basket layer identifier from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server to query.</param>
        /// <returns>
        /// The last basket layer identifier as a string, or an empty string if no basket layer is found or the value is null.
        /// </returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sqlServerName"/> is null or whitespace.</exception>
        public string GetLastBasketLayerId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastBasketLayerIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastBasketLayerId({sqlServerName})");
        }

        /// <summary>
        /// Retrieves the most recent completed basket identifier from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server to query.</param>
        /// <returns>
        /// The last completed basket identifier as a string, or an empty string if no completed basket is found or the value is null.
        /// </returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sqlServerName"/> is null or whitespace.</exception>
        public string GetLastCompletedBasketId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastCompletedBasketIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastCompletedBasketId({sqlServerName})");
        }

        /// <summary>
        /// Retrieves the most recent completed basket layer identifier from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server to query.</param>
        /// <returns>
        /// The last completed basket layer identifier as a string, or an empty string if no completed basket layer is found or the value is null.
        /// </returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sqlServerName"/> is null or whitespace.</exception>
        public string GetLastCompletedBasketLayerId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastCompletedBasketLayerIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastCompletedBasketLayerId({sqlServerName})");
        }

        /// <summary>
        /// Executes a SQL query and retrieves a single scalar value from the first row and first column of the result set.
        /// </summary>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="operationName">The name of the operation being performed, used for logging purposes.</param>
        /// <returns>
        /// The value from the first cell of the result set as a string, or an empty string if no data is returned or the value is null.
        /// </returns>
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

        /// <summary>
        /// Sanitizes the SQL Server name by escaping closing square brackets to prevent SQL injection attacks.
        /// </summary>
        /// <param name="sqlServerName">The SQL Server name to sanitize.</param>
        /// <returns>The sanitized SQL Server name with escaped square brackets.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sqlServerName"/> is null or whitespace.</exception>
        private static string SanitizeServerName(string sqlServerName) {
            return string.IsNullOrWhiteSpace(sqlServerName)
                ? throw new ArgumentException("SQL Server name is required.", nameof(sqlServerName))
                : sqlServerName.Replace("]", "]]");
        }
    }
}
