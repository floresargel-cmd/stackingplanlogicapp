using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    public sealed class ProductionMaintenanceService : IProductionMaintenanceService
    {
        private readonly ILogger _logger;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly string _stackPlanConnectionString;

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