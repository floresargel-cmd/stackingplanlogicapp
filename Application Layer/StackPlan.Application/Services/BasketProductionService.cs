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
    /// Provides services for updating production records based on basket data from press operations.
    /// </summary>
    /// <remarks>
    /// This service validates basket information, retrieves piece counts from source database,
    /// and updates production records in the target database within a transactional context.
    /// </remarks>
    public sealed class BasketProductionService : IBasketProductionService
    {
        private readonly string _sourceConnectionString;
        private readonly string _targetConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="BasketProductionService"/> class.
        /// </summary>
        /// <param name="sourceConnectionString">The connection string to the source database containing basket data.</param>
        /// <param name="targetConnectionString">The connection string to the target database containing production records.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger for recording operation information and diagnostics.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the parameters is null.
        /// </exception>
        public BasketProductionService(
            string sourceConnectionString,
            string targetConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _sourceConnectionString = sourceConnectionString ?? throw new ArgumentNullException(nameof(sourceConnectionString));
            _targetConnectionString = targetConnectionString ?? throw new ArgumentNullException(nameof(targetConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Updates production records based on basket data from press operations.
        /// </summary>
        /// <param name="request">The request containing basket and production information.</param>
        /// <remarks>
        /// This method performs the following validations before updating:
        /// <list type="bullet">
        /// <item><description>Validates that current and previous basket IDs match.</description></item>
        /// <item><description>Validates that layer ID is a valid integer.</description></item>
        /// <item><description>Validates that die and previous position are valid integers.</description></item>
        /// <item><description>Validates that previous SO number is not empty.</description></item>
        /// <item><description>Validates that basket piece count sum is greater than zero.</description></item>
        /// </list>
        /// If validation succeeds, updates are performed within a transaction using <see cref="IsolationLevel.ReadCommitted"/>.
        /// The operation updates both production records and prior statuses.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        public void UpdateProductionFromBasket(BasketProductionUpdateRequest request) {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            string basketCurrent = (request.BasketCurrentText ?? string.Empty).Trim();
            string basketPrevious = (request.BasketPreviousText ?? string.Empty).Trim();

            if (!string.Equals(basketCurrent, basketPrevious, StringComparison.Ordinal))
            {
                _logger.Info("Skipped basket production update because current basket and previous basket do not match.");
                return;
            }

            if (!int.TryParse(request.LayerIdText, out int layerId))
            {
                _logger.Info("Skipped basket production update because layer ID is invalid.");
                return;
            }

            if (!int.TryParse((request.PreviousDieText ?? string.Empty).Trim(), out int die) ||
                !int.TryParse((request.PreviousPositionText ?? string.Empty).Trim(), out int previousPosition))
            {
                _logger.Info("Skipped basket production update because die or production position is invalid.");
                return;
            }

            string soNum = (request.PreviousSoNum ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(soNum))
            {
                _logger.Info("Skipped basket production update because previous SONum is empty.");
                return;
            }

            int sumPcs = GetBasketPcsSum(
                request.PressServerName,
                basketPrevious,
                layerId);

            if (sumPcs <= 0)
            {
                _logger.Info("Skipped basket production update because no PCS sum was found.");
                return;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _targetConnectionString,
                (connection, transaction) =>
                {
                    int updatedRows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        BasketProductionSqlScripts.UpdateProductionFromBasket,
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
                        BasketProductionSqlScripts.UpdatePriorStatuses,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                            SqlParameterMapper.Add(parameters, "@ppos", SqlDbType.Int, previousPosition);
                        });

                    if (updatedRows == 0)
                    {
                        _logger.Info("No matching production row was updated from basket data.");
                    }
                });

            _logger.Info($"Basket production update completed for press {request.PressNum}.");
        }

        /// <summary>
        /// Retrieves the sum of piece counts (PCS) for a specific basket and layer from the source database.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <param name="basketId">The identifier of the basket.</param>
        /// <param name="layerId">The identifier of the layer.</param>
        /// <returns>
        /// The sum of piece counts for the specified basket and layer, or 0 if no data is found or the result is null.
        /// </returns>
        private int GetBasketPcsSum(string pressServerName, string basketId, int layerId) {
            string sql = string.Format(
                BasketProductionSqlScripts.SelectBasketPcsSumTemplate,
                SanitizeSqlIdentifier(pressServerName));

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _sourceConnectionString,
                sql,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@basketId", SqlDbType.VarChar, basketId, 50);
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
        /// Sanitizes a SQL identifier by escaping closing brackets to prevent SQL injection.
        /// </summary>
        /// <param name="value">The SQL identifier to sanitize.</param>
        /// <returns>The sanitized SQL identifier with closing brackets escaped.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is null, empty, or whitespace.</exception>
        private static string SanitizeSqlIdentifier(string value) {
            return string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("SQL identifier is required.", nameof(value))
                : value.Replace("]", "]]");
        }
    }
}
