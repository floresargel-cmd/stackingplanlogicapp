using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Logging;
using System;
using DataIsolationLevel = System.Data.IsolationLevel;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for performing production maintenance operations on the StackPlan database.
    /// </summary>
    public sealed class ProductionMaintenanceService : IProductionMaintenanceService
    {
        private readonly ILogger _logger;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly string _stackPlanConnectionString;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductionMaintenanceService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger instance for recording operation details.</param>
        /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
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
        /// Updates linear density values in the database based on die weights.
        /// Executes the update within a transaction with a 180-second timeout.
        /// </summary>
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
        /// Updates total quantity values in the database from the LayerSummary data.
        /// Executes the update within a transaction using ReadCommitted isolation level with a 180-second timeout.
        /// </summary>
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
                },
                DataIsolationLevel.ReadCommitted);
        }

    }
}