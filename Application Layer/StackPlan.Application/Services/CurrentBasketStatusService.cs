using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Manages the current basket status for production presses by tracking basket shifts 
    /// and updating status information across source and target databases.
    /// </summary>
    public sealed class CurrentBasketStatusService : ICurrentBasketStatusService
    {
        private readonly string _sourceConnectionString;
        private readonly string _targetConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="CurrentBasketStatusService"/> class.
        /// </summary>
        /// <param name="sourceConnectionString">The connection string for the source database used to query basket data.</param>
        /// <param name="targetConnectionString">The connection string for the target database used to update basket status.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and managing transactions.</param>
        /// <param name="logger">The logger for recording operational information and diagnostics.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sourceConnectionString"/> or <paramref name="targetConnectionString"/> is null, empty, or whitespace.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="sqlExecutionStrategy"/> or <paramref name="logger"/> is null.</exception>
        public CurrentBasketStatusService(
            string sourceConnectionString,
            string targetConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            if (string.IsNullOrWhiteSpace(sourceConnectionString))
            {
                throw new ArgumentException("Source connection string is required.", nameof(sourceConnectionString));
            }

            if (string.IsNullOrWhiteSpace(targetConnectionString))
            {
                throw new ArgumentException("Target connection string is required.", nameof(targetConnectionString));
            }

            _sourceConnectionString = sourceConnectionString;
            _targetConnectionString = targetConnectionString;
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Updates the current basket shift status for a production press when the basket changes.
        /// Validates the request, calculates piece counts from other baskets, and updates the current 
        /// job basket status and prior statuses within a transaction. Logs informational messages for 
        /// skipped updates or completion.
        /// </summary>
        /// <param name="request">The request containing basket shift information including current and previous basket identifiers, 
        /// layer ID, die, position, sales order number, and press details.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <remarks>
        /// The update is skipped if:
        /// <list type="bullet">
        /// <item><description>The current basket is empty</description></item>
        /// <item><description>The current basket matches the previous basket</description></item>
        /// <item><description>The layer ID is invalid or cannot be parsed</description></item>
        /// <item><description>The die or position values are invalid or cannot be parsed</description></item>
        /// <item><description>The sales order number (SONum) is empty</description></item>
        /// </list>
        /// </remarks>
        public void UpdateCurrentBasketShiftStatus(CurrentBasketShiftStatusRequest request) {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            string currentBasket = (request.CurrentBasketText ?? string.Empty).Trim();
            string previousBasket = (request.PreviousBasketText ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(currentBasket))
            {
                _logger.Info("Skipped current basket shift update because current basket is empty.");
                return;
            }

            if (string.Equals(currentBasket, previousBasket, StringComparison.Ordinal))
            {
                _logger.Info("Skipped current basket shift update because basket has not changed.");
                return;
            }

            if (!int.TryParse(request.LayerIdText, out int layerId))
            {
                _logger.Info("Skipped current basket shift update because layer ID is invalid.");
                return;
            }


            if (!int.TryParse((request.CurrentDieText ?? string.Empty).Trim(), out int die) ||
                !int.TryParse((request.CurrentPositionText ?? string.Empty).Trim(), out int currentPosition))
            {
                _logger.Info("Skipped current basket shift update because die or position is invalid.");
                return;
            }

            string soNum = (request.CurrentSoNum ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(soNum))
            {
                _logger.Info("Skipped current basket shift update because SONum is empty.");
                return;
            }

            int sumPcs = GetOtherBasketPcsSum(
                request.PressServerName,
                currentBasket,
                layerId);

            _sqlExecutionStrategy.ExecuteInTransaction(
                _targetConnectionString,
                (connection, transaction) =>
                {
                    int updatedRows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        CurrentBasketStatusSqlScripts.UpdateCurrentJobBasketStatus,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@sumPCS", SqlDbType.Int, sumPcs);
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum, 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.Int, die);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                        });

                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        CurrentBasketStatusSqlScripts.UpdatePriorStatusesForCurrentBasket,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                            SqlParameterMapper.Add(parameters, "@cpos", SqlDbType.Int, currentPosition);
                        });

                    if (updatedRows == 0)
                    {
                        _logger.Info("No current production row was updated for basket shift status.");
                    }
                });

            _logger.Info("Current basket shift update completed for press " + request.PressNum + ".");
        }

        /// <summary>
        /// Retrieves the sum of pieces (PCS) from other baskets for the specified press server, 
        /// excluding the current basket.
        /// </summary>
        /// <param name="pressServerName">The name of the press server database to query.</param>
        /// <param name="currentBasket">The identifier of the current basket to exclude from the sum.</param>
        /// <param name="layerId">The layer ID to filter the basket data.</param>
        /// <returns>The sum of pieces from other baskets, or 0 if no data is found or the value is null.</returns>
        private int GetOtherBasketPcsSum(string pressServerName, string currentBasket, int layerId) {
            string sql = string.Format(
                CurrentBasketStatusSqlScripts.SelectOtherBasketPcsSumTemplate,
                SanitizeSqlIdentifier(pressServerName));

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _sourceConnectionString,
                sql,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@currentBasket", SqlDbType.VarChar, currentBasket, 50);
                    SqlParameterMapper.Add(parameters, "@layerID", SqlDbType.Int, layerId);
                });

            if (table.Rows.Count == 0 || table.Columns.Count == 0)
            {
                return 0;
            }

            object value = table.Rows[0][0];
            return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
        }

        /// <summary>
        /// Sanitizes a SQL identifier by escaping closing square brackets to prevent SQL injection 
        /// when used in dynamic SQL queries.
        /// </summary>
        /// <param name="value">The SQL identifier value to sanitize.</param>
        /// <returns>The sanitized SQL identifier with closing square brackets escaped.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is null, empty, or whitespace.</exception>
        private static string SanitizeSqlIdentifier(string value) {
            return string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("Press server name is required.", nameof(value))
                : value.Replace("]", "]]");
        }
    }
}
