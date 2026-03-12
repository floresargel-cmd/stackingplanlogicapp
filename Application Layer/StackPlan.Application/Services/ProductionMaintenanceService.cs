using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Logging;
using System;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides services for production maintenance operations, including linear density updates.
    /// </summary>
    public sealed class ProductionMaintenanceService : IProductionMaintenanceService
    {
        private readonly ILogger _logger;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly string _stackPlanConnectionString;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductionMaintenanceService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for StackPlan operations.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger for recording service operations and diagnostics.</param>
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
        /// Updates linear density values calculated from die weights in the production database.
        /// </summary>
        /// <remarks>
        /// This operation executes within a database transaction with a timeout of 180 seconds.
        /// Progress and results are logged for monitoring and diagnostics.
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
    }
}