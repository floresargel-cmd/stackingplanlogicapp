using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides basket and layer lookup operations for press servers in the StackPlan system.
    /// </summary>
    public sealed class BasketLookupService : IBasketLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="BasketLookupService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for StackPlan.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for database operations.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/> or <paramref name="sqlExecutionStrategy"/> is null.
        /// </exception>
        public BasketLookupService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

        /// <summary>
        /// Retrieves the last basket ID for the specified press server.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>The last basket ID, or an empty string if not found.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="pressServerName"/> is null, empty, or whitespace.</exception>
        public string GetLastBasketId(string pressServerName) {
            string sql = string.Format(
                BasketLookupSqlScripts.SelectLastBasketIdTemplate,
                SanitizeServerName(pressServerName));

            return ExecuteSingleValueLookup(sql);
        }

        /// <summary>
        /// Retrieves the last completed basket ID for the specified press server.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>The last completed basket ID, or an empty string if not found.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="pressServerName"/> is null, empty, or whitespace.</exception>
        public string GetLastCompletedBasketId(string pressServerName) {
            string sql = string.Format(
                BasketLookupSqlScripts.SelectLastCompletedBasketIdTemplate,
                SanitizeServerName(pressServerName));

            return ExecuteSingleValueLookup(sql);
        }

        /// <summary>
        /// Retrieves the last completed layer ID for the specified press server.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>The last completed layer ID, or an empty string if not found.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="pressServerName"/> is null, empty, or whitespace.</exception>
        public string GetLastCompletedLayerId(string pressServerName) {
            string sql = string.Format(
                BasketLookupSqlScripts.SelectLastCompletedLayerIdTemplate,
                SanitizeServerName(pressServerName));

            return ExecuteSingleValueLookup(sql);
        }

        /// <summary>
        /// Retrieves the last layer ID for the specified press server.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>The last layer ID, or an empty string if not found.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="pressServerName"/> is null, empty, or whitespace.</exception>
        public string GetLastLayerId(string pressServerName) {
            string sql = string.Format(
                BasketLookupSqlScripts.SelectLastLayerIdTemplate,
                SanitizeServerName(pressServerName));

            return ExecuteSingleValueLookup(sql);
        }

        /// <summary>
        /// Executes a SQL query and returns the first column value of the first row as a string.
        /// </summary>
        /// <param name="sql">The SQL query to execute.</param>
        /// <returns>
        /// The string representation of the first column value in the first row, 
        /// or an empty string if no data is returned or the value is null.
        /// </returns>
        private string ExecuteSingleValueLookup(string sql) {
            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                sql,
                120);

            if (table.Rows.Count == 0 || table.Columns.Count == 0)
            {
                return string.Empty;
            }

            object value = table.Rows[0][0];
            return value == null || value == DBNull.Value
                ? string.Empty
                : Convert.ToString(value);
        }

        /// <summary>
        /// Sanitizes the server name for safe SQL injection in dynamic SQL queries by escaping square brackets.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name with escaped square brackets.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="serverName"/> is null, empty, or whitespace.</exception>
        private static string SanitizeServerName(string serverName) {
            return string.IsNullOrWhiteSpace(serverName)
                ? throw new ArgumentException("Press server name is required.", nameof(serverName))
                : serverName.Replace("]", "]]");
        }
    }
}
