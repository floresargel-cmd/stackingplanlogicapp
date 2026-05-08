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
    /// Provides operations for updating and retrieving the current basket shift status in the stacking plan application.
    /// Handles validation, logging, and transactional updates to the target database, as well as auxiliary queries to the source database.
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
        /// <param name="sourceConnectionString">The connection string for the source database.</param>
        /// <param name="targetConnectionString">The connection string for the target database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for database operations.</param>
        /// <param name="logger">The logger for logging informational and error messages.</param>
        /// <exception cref="ArgumentException">Thrown if any connection string is null or whitespace.</exception>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="sqlExecutionStrategy"/> or <paramref name="logger"/> is null.</exception>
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
        /// Updates the current basket shift status based on the provided request.
        /// Performs validation, logs reasons for skipping updates, and executes transactional updates to the target database.
        /// </summary>
        /// <param name="request">The request containing current and previous basket information, layer, die, position, and press details.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="request"/> is null.</exception>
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
        /// Retrieves the sum of pieces (PCS) for baskets other than the current one, for a given press server and layer.
        /// </summary>
        /// <param name="pressServerName">The name of the press server.</param>
        /// <param name="currentBasket">The identifier of the current basket.</param>
        /// <param name="layerId">The layer ID.</param>
        /// <returns>The sum of pieces for other baskets, or 0 if none found.</returns>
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
                    SqlParameterMapper.Add(parameters, "@layerID", SqlDbType.Int, layerId);
                    SqlParameterMapper.Add(parameters, "@currentBasket", SqlDbType.VarChar, currentBasket, 50);
                });

            if (table.Rows.Count == 0 || table.Columns.Count == 0)
            {
                return 0;
            }

            object value = table.Rows[0][0];
            return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
        }

        /// <summary>
        /// Sanitizes a SQL identifier by escaping closing brackets.
        /// Throws an exception if the value is null or whitespace.
        /// </summary>
        /// <param name="value">The SQL identifier to sanitize.</param>
        /// <returns>The sanitized SQL identifier.</returns>
        /// <exception cref="ArgumentException">Thrown if <paramref name="value"/> is null or whitespace.</exception>
        private static string SanitizeSqlIdentifier(string value) {
            return string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("Press server name is required.", nameof(value))
                : value.Replace("]", "]]");
        }
    }
}
