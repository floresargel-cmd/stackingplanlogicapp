using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides production maintenance operations for the StackPlan application.
    /// This service encapsulates database maintenance tasks such as updating linear density,
    /// total quantity, profile code spacers, and marking long-length rows as "on next basket".
    /// All operations are executed within database transactions and are logged for traceability.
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
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for transactional operations.</param>
        /// <param name="logger">The logger for recording operation details and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if any constructor argument is null.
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
        /// Updates the linear density values in the database based on die weights.
        /// Executes the corresponding SQL script within a transaction and logs the operation.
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
        /// Updates the total quantity values in the database from the LayerSummary table.
        /// Executes the corresponding SQL script within a transaction and logs the operation.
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
                });
        }

        /// <summary>
        /// Updates profile code spacers in the database by executing a stored procedure.
        /// Executes the operation within a transaction and logs the result.
        /// </summary>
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
        /// Marks long-length rows as "on next basket" in the database.
        /// Opens a SQL connection, executes the update within a transaction, and logs the outcome.
        /// Errors are logged and rethrown.
        /// </summary>
        public void MarkLongLengthRowsAsOnNextBasket() {
            _logger.Info("Starting onNextBasket update for long-length rows.");

            using (SqlConnection connection = new SqlConnection(_stackPlanConnectionString))
            {
                connection.Open();

                try
                {
                    _sqlExecutionStrategy.ExecuteInTransaction(
                        connection,
                        (conn, transaction) =>
                        {
                            int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                                conn,
                                transaction,
                                ProductionMaintenanceSqlScripts.MarkLongLengthRowsAsOnNextBasket,
                                180);

                            _logger.Info($"onNextBasket update for long-length rows completed. Rows affected: {rows}.");
                        }
                    );
                }
                catch (Exception ex)
                {
                    _logger.Error($"Failed to update onNextBasket for long-length rows. {ex}");
                    throw;
                }
            }
        }
    }
}