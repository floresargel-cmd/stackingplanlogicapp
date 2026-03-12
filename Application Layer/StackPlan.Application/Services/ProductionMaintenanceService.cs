using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides production maintenance operations for updating and synchronizing production-related data.
    /// </summary>
    public sealed class ProductionMaintenanceService : IProductionMaintenanceService
    {
        private readonly ILogger _logger;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly string _stackPlanConnectionString;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductionMaintenanceService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for StackPlan database operations.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger instance for recording operation information.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
        /// </exception>
        public ProductionMaintenanceService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ??
                                         throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy =
                sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Updates linear density values based on die weight data.
        /// </summary>
        /// <remarks>
        /// Executes a transactional update operation with a 180-second timeout.
        /// Logs the number of rows affected by the operation.
        /// </remarks>
        public void UpdateLinearDensityFromDieWeights() {
            _logger.Info("Starting linear density update from die weights.");

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProductionMaintenanceSqlScripts.UpdateLinearDensityFromDieWeights,
                        180);

                    _logger.Info($"Linear density update completed. Rows affected: {rows}.");
                });
        }

        /// <summary>
        /// Updates total quantity values from the LayerSummary data.
        /// </summary>
        /// <remarks>
        /// Executes a transactional update operation with a 180-second timeout.
        /// Logs the number of rows affected by the operation.
        /// </remarks>
        public void UpdateTotalQuantityFromLayerSummary() {
            _logger.Info("Starting total quantity update from LayerSummary.");

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProductionMaintenanceSqlScripts.UpdateTotalQuantityFromLayerSummary,
                        180);

                    _logger.Info($"Total quantity update from LayerSummary completed. Rows affected: {rows}.");
                });
        }

        /// <summary>
        /// Updates profile code spacer information by executing a stored procedure.
        /// </summary>
        /// <remarks>
        /// Executes a transactional stored procedure operation with a 180-second timeout.
        /// Logs the number of rows affected by the operation.
        /// </remarks>
        public void UpdateProfileCodeSpacers() {
            _logger.Info("Starting profile code spacer update.");

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProductionMaintenanceSqlScripts.UpdateProfileCodeSpacersStoredProcedure,
                        180,
                        null,
                        CommandType.StoredProcedure);

                    _logger.Info($"Profile code spacer update completed. Rows affected: {rows}.");
                });
        }

        /// <summary>
        /// Marks rows with long lengths as being placed on the next basket.
        /// </summary>
        /// <remarks>
        /// Executes a transactional update operation with a 180-second timeout.
        /// Logs the number of rows affected by the operation.
        /// </remarks>
        public void MarkLongLengthRowsAsOnNextBasket() {
            _logger.Info("Starting onNextBasket update for long-length rows.");

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProductionMaintenanceSqlScripts.MarkLongLengthRowsAsOnNextBasket,
                        180);

                    _logger.Info($"onNextBasket update for long-length rows completed. Rows affected: {rows}.");
                });
        }
    }
}