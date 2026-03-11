using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using DataIsolationLevel = System.Data.IsolationLevel;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides services for managing and updating basket status information during press operations.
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
        /// <param name="edwConnectionString">The connection string for the EDW database.</param>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for database operations.</param>
        /// <param name="logger">The logger for recording operation information and errors.</param>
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
        /// Updates the basket shift status for the current job on a press.
        /// This method validates the request, calculates the layer piece sum, and updates the current job status 
        /// and marks prior jobs as completed within a database transaction.
        /// </summary>
        /// <param name="request">The request containing basket shift status information.</param>
        /// <exception cref="ArgumentNullException">Thrown when the request is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when no current job row is updated.</exception>
        /// <remarks>
        /// The method performs validation on basket values, layer ID, die, position, and job number.
        /// If validation fails, the operation is skipped and logged.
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
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info($"Updated current basket shift status for press {request.PressNum}.");
        }

        /// <summary>
        /// Retrieves the sum of pieces for a specific layer and basket from the EDW database.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <param name="currentBasket">The current basket identifier.</param>
        /// <param name="layerId">The layer ID to query.</param>
        /// <returns>The sum of pieces for the specified layer and basket, or 0 if no data is found.</returns>
        /// <exception cref="ArgumentException">Thrown when the press server name is null or whitespace.</exception>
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
        /// Sanitizes a server name by escaping right bracket characters to prevent SQL injection.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name with brackets properly escaped.</returns>
        private static string SanitizeServerName(string serverName) {
            return serverName.Replace("]", "]]");
        }
    }
}
