using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality to update length information for sales orders by querying data from linked servers.
    /// </summary>
    public sealed class LengthUpdateService : ILengthUpdateService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="LengthUpdateService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The strategy used to execute SQL commands and transactions.</param>
        /// <param name="logger">The logger for recording operations and diagnostics.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
        /// </exception>
        public LengthUpdateService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Updates the length information for a specific sales order number by retrieving data from a linked server.
        /// </summary>
        /// <param name="linkedServerName">The name of the SQL Server linked server to query.</param>
        /// <param name="soNum">The sales order number to update length information for.</param>
        /// <remarks>
        /// This method executes within a transaction and logs the operation details including the number of rows affected.
        /// If <paramref name="soNum"/> is null or whitespace, the method returns without performing any updates.
        /// The update operation has a timeout of 180 seconds.
        /// </remarks>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="linkedServerName"/> is null or whitespace.
        /// </exception>
        public void UpdateLengthForSoNum(string linkedServerName, string soNum) {
            if (string.IsNullOrWhiteSpace(linkedServerName))
            {
                throw new ArgumentException("Linked server name is required.", nameof(linkedServerName));
            }

            if (string.IsNullOrWhiteSpace(soNum))
            {
                return;
            }

            string sql = string.Format(
                LengthUpdateSqlScripts.UpdateLengthForSoNumTemplate,
                SanitizeServerName(linkedServerName));

            _logger.Info($"Updating length for SONum {soNum} using linked server {linkedServerName}.");

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        sql,
                        180,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@SoNum", SqlDbType.VarChar, soNum.Trim(), 100);
                        });

                    _logger.Info($"Length update completed for SONum {soNum}. Rows affected: {rows}.");
                });
        }

        /// <summary>
        /// Sanitizes a SQL Server linked server name by escaping closing bracket characters.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name with closing brackets escaped for use in SQL identifiers.</returns>
        /// <remarks>
        /// This method escapes closing bracket characters (]) by replacing them with double closing brackets (]]) 
        /// to prevent SQL injection when the server name is used in dynamic SQL statements.
        /// </remarks>
        private static string SanitizeServerName(string serverName) {
            return serverName.Replace("]", "]]");
        }
    }
}
