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
    /// Provides services for updating basket status and production data related to press operations.
    /// Manages current basket shift status updates and production updates based on basket information.
    /// </summary>
    public sealed class BasketStatusService : IBasketStatusService
    {
        private readonly string _edwConnectionString;
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="BasketStatusService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string for the EDW (Enterprise Data Warehouse) database.</param>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for database operations.</param>
        /// <param name="logger">The logger instance for recording operation details.</param>
        /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
        public BasketStatusService(
            string edwConnectionString,
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Updates the current basket shift status when a basket change is detected.
        /// Validates the request, retrieves the piece count sum for the layer, and updates the current job status
        /// while marking prior jobs as completed within a transaction.
        /// </summary>
        /// <param name="request">The request containing current basket shift status information.</param>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when no current job row was updated.</exception>
        /// <remarks>
        /// The update is skipped if:
        /// - Current basket is empty or unchanged from previous basket
        /// - Layer ID is invalid
        /// - Die or current position is invalid
        /// - Current job number is missing
        /// </remarks>
        public void UpdateCurrentBasketShiftStatus(CurrentBasketShiftStatusRequest request) {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            string currentBasket = request.CurrentBasketText?.Trim();
            string previousBasket = request.PreviousBasketText?.Trim();

            if (string.IsNullOrWhiteSpace(currentBasket) || string.Equals(currentBasket, previousBasket, StringComparison.Ordinal))
            {
                _logger.Info("Skipped current basket shift status update because basket values are invalid or unchanged.");
                return;
            }

            if (!int.TryParse(request.LayerIdText, out int layerId))
            {
                _logger.Info("Skipped current basket shift status update because layer ID is invalid.");
                return;
            }

            if (!int.TryParse(request.DieText?.Trim(), out int die) ||
                !int.TryParse(request.CurrentPositionText?.Trim(), out int currentPosition))
            {
                _logger.Info("Skipped current basket shift status update because die or current position is invalid.");
                return;
            }

            string soNum = request.CurrentSoNum?.Trim();
            if (string.IsNullOrWhiteSpace(soNum))
            {
                _logger.Info("Skipped current basket shift status update because current job number is missing.");
                return;
            }

            int sumPcs = GetLayerPcsSum(request.PressServerName, currentBasket, layerId);

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int currentUpdated = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        BasketStatusSqlScripts.UpdateCurrentJobBasketStatus,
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
                        BasketStatusSqlScripts.UpdatePriorJobsToCompletedStatus,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                            SqlParameterMapper.Add(parameters, "@cpos", SqlDbType.Int, currentPosition);
                        });

                    if (currentUpdated == 0)
                    {
                        throw new InvalidOperationException("No current job row was updated for basket shift status.");
                    }
                });

            _logger.Info($"Updated current basket shift status for press {request.PressNum}.");
        }

        /// <summary>
        /// Retrieves the sum of pieces (PCS) for a specific layer and basket from the EDW database.
        /// </summary>
        /// <param name="pressServerName">The press server name used to construct the SQL query.</param>
        /// <param name="currentBasket">The current basket identifier.</param>
        /// <param name="layerId">The layer ID to query.</param>
        /// <returns>The sum of pieces for the layer, or 0 if no data is found.</returns>
        /// <exception cref="ArgumentException">Thrown when press server name is null or whitespace.</exception>
        private int GetLayerPcsSum(string pressServerName, string currentBasket, int layerId) {
            if (string.IsNullOrWhiteSpace(pressServerName))
            {
                throw new ArgumentException("Press server name is required.", nameof(pressServerName));
            }

            string sql = string.Format(
                BasketStatusSqlScripts.SelectLayerPcsSumTemplate,
                SanitizeServerName(pressServerName));

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _edwConnectionString,
                sql,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@currentBasket", SqlDbType.VarChar, currentBasket, 50);
                    SqlParameterMapper.Add(parameters, "@layerId", SqlDbType.Int, layerId);
                });

            if (table.Rows.Count == 0 || table.Columns.Count == 0)
            {
                return 0;
            }

            object value = table.Rows[0][0];
            return value == null || value == DBNull.Value
                ? 0
                : Convert.ToInt32(value);
        }


        /// <summary>
        /// Updates the production data based on basket information when the basket remains the same.
        /// Validates the request, retrieves the piece count sum for the basket, and updates the previous production
        /// record while updating prior statuses within a transaction.
        /// </summary>
        /// <param name="request">The request containing production from basket information.</param>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when no previous production row was updated.</exception>
        /// <remarks>
        /// The update is skipped if:
        /// - Previous basket is empty
        /// - Current and previous baskets do not match
        /// - Layer ID is invalid
        /// - Die or previous position is invalid
        /// - Previous SONum is missing
        /// - No PCS sum was found for the basket
        /// </remarks>
        public void UpdateProductionFromBasket(ProductionFromBasketRequest request) {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            string currentBasket = request.CurrentBasketText?.Trim();
            string previousBasket = request.PreviousBasketText?.Trim();

            if (string.IsNullOrWhiteSpace(previousBasket))
            {
                _logger.Info("Skipped production-from-basket update because previous basket is empty.");
                return;
            }

            if (!string.Equals(currentBasket, previousBasket, StringComparison.Ordinal))
            {
                _logger.Info("Skipped production-from-basket update because current and previous baskets do not match.");
                return;
            }

            if (!int.TryParse(request.LayerIdText?.Trim(), out int layerId))
            {
                _logger.Info("Skipped production-from-basket update because layer ID is invalid.");
                return;
            }

            if (!int.TryParse(request.PreviousDieText?.Trim(), out int die) ||
                !int.TryParse(request.PreviousPositionText?.Trim(), out int previousPosition))
            {
                _logger.Info("Skipped production-from-basket update because die or previous position is invalid.");
                return;
            }

            string soNum = request.PreviousSoNum?.Trim();
            if (string.IsNullOrWhiteSpace(soNum))
            {
                _logger.Info("Skipped production-from-basket update because previous SONum is missing.");
                return;
            }

            int sumPcs = GetLayerPcsSumForBasket(request.PressServerName, previousBasket, layerId);
            if (sumPcs <= 0)
            {
                _logger.Info("Skipped production-from-basket update because no PCS sum was found.");
                return;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int updated = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        BasketStatusSqlScripts.UpdatePreviousProductionFromBasket,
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
                        BasketStatusSqlScripts.UpdatePriorStatusesBeforeProductionOrder,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                            SqlParameterMapper.Add(parameters, "@ppos", SqlDbType.Int, previousPosition);
                        });

                    if (updated == 0)
                    {
                        throw new InvalidOperationException("No previous production row was updated from basket information.");
                    }
                });

            _logger.Info($"Updated production from basket for press {request.PressNum}.");
        }

        /// <summary>
        /// Retrieves the sum of pieces (PCS) for a specific basket and layer from the EDW database.
        /// </summary>
        /// <param name="pressServerName">The press server name used to construct the SQL query.</param>
        /// <param name="basketId">The basket identifier.</param>
        /// <param name="layerId">The layer ID to query.</param>
        /// <returns>The sum of pieces for the basket and layer, or 0 if no data is found.</returns>
        private int GetLayerPcsSumForBasket(string pressServerName, string basketId, int layerId) {
            string sql = string.Format(
                BasketStatusSqlScripts.SelectBasketLayerPcsSumTemplate,
                SanitizeServerName(pressServerName));

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _edwConnectionString,
                sql,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@basketId", SqlDbType.VarChar, basketId, 50);
                    SqlParameterMapper.Add(parameters, "@layerId", SqlDbType.Int, layerId);
                });

            if (table.Rows.Count == 0 || table.Columns.Count == 0)
            {
                return 0;
            }

            object value = table.Rows[0][0];
            return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
        }


        /// <summary>
        /// Sanitizes a SQL server name for safe use in dynamic SQL queries by escaping closing brackets.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name with escaped closing brackets.</returns>
        private static string SanitizeServerName(string serverName) {
            return serverName.Replace("]", "]]");
        }
    }
}
