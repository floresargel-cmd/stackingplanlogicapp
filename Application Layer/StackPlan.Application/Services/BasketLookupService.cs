using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides lookup operations for basket-related identifiers in the database.
    /// </summary>
    /// <remarks>
    /// This service executes SQL queries to retrieve the latest basket and basket layer IDs,
    /// as well as their completed counterparts, from a specified SQL Server instance.
    /// It uses an <see cref="ISqlExecutionStrategy"/> for database access and logs operations via <see cref="ILogger"/>.
    /// </remarks>
    public sealed class BasketLookupService : IBasketLookupService
    {
        private readonly string _connectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="BasketLookupService"/> class.
        /// </summary>
        /// <param name="connectionString">The database connection string.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for running queries.</param>
        /// <param name="logger">The logger for logging information and diagnostics.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if any constructor argument is <c>null</c>.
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
        /// Retrieves the last basket ID from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server instance.</param>
        /// <returns>The last basket ID as a string, or an empty string if not found.</returns>
        public string GetLastBasketId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastBasketIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastBasketId({sqlServerName})");
        }

        /// <summary>
        /// Retrieves the last basket layer ID from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server instance.</param>
        /// <returns>The last basket layer ID as a string, or an empty string if not found.</returns>
        public string GetLastBasketLayerId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastBasketLayerIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastBasketLayerId({sqlServerName})");
        }

        /// <summary>
        /// Retrieves the last completed basket ID from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server instance.</param>
        /// <returns>The last completed basket ID as a string, or an empty string if not found.</returns>
        public string GetLastCompletedBasketId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastCompletedBasketIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastCompletedBasketId({sqlServerName})");
        }

        /// <summary>
        /// Retrieves the last completed basket layer ID from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server instance.</param>
        /// <returns>The last completed basket layer ID as a string, or an empty string if not found.</returns>
        public string GetLastCompletedBasketLayerId(string sqlServerName) {
            string sql = string.Format(BasketLookupSqlScripts.SelectLastCompletedBasketLayerIdTemplate, SanitizeServerName(sqlServerName));
            return ExecuteSingleValue(sql, $"GetLastCompletedBasketLayerId({sqlServerName})");
        }

        /// <summary>
        /// Executes a SQL query and returns the first value from the result set.
        /// </summary>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="operationName">A descriptive name for the operation, used in logging.</param>
        /// <returns>The first value as a string, or an empty string if no value is found.</returns>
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
            return value;
        }

        /// <summary>
        /// Sanitizes the SQL Server name to prevent SQL injection or formatting issues.
        /// </summary>
        /// <param name="sqlServerName">The SQL Server name to sanitize.</param>
        /// <returns>The sanitized server name.</returns>
        /// <exception cref="ArgumentException">Thrown if the server name is null or whitespace.</exception>
        private static string SanitizeServerName(string sqlServerName) {
            return string.IsNullOrWhiteSpace(sqlServerName)
                ? throw new ArgumentException("SQL Server name is required.", nameof(sqlServerName))
                : sqlServerName.Replace("]", "]]");
        }
    }
}
