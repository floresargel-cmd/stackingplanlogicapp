using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality to update the length information for a specific Sales Order Number (SONum)
    /// in the StackPlan system using a specified linked server.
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
        /// <param name="sqlExecutionStrategy">The SQL execution strategy to use for database operations.</param>
        /// <param name="logger">The logger instance for logging information and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if any of the constructor parameters are null.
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
        /// Updates the length information for the specified Sales Order Number (SONum) using the provided linked server.
        /// </summary>
        /// <param name="linkedServerName">The name of the linked server to use for the update operation.</param>
        /// <param name="soNum">The Sales Order Number for which to update the length information.</param>
        /// <exception cref="ArgumentException">
        /// Thrown if <paramref name="linkedServerName"/> is null, empty, or whitespace.
        /// </exception>
        /// <remarks>
        /// If <paramref name="soNum"/> is null, empty, or whitespace, the method returns without performing any operation.
        /// The method logs the start and completion of the update operation, including the number of affected rows.
        /// </remarks>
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
        /// Sanitizes the server name by escaping closing square brackets.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name.</returns>
        private static string SanitizeServerName(string serverName) {
            return serverName.Replace("]", "]]");
        }
    }
}
