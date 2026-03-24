using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class ProductionOrderAdjustmentService : IProductionOrderAdjustmentService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public ProductionOrderAdjustmentService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void AdjustProductionOrder(
            int previousPosition,
            int currentPosition,
            string previousSoNum,
            string previousDie,
            string currentSoNum,
            string currentDie,
            int pressNum) {
            _logger.Info("Adjusting production order based on previous and current job positions.");

            if (previousPosition <= 0 || currentPosition <= 0)
            {
                _logger.Info("Skipped production order adjustment because one or both positions are invalid.");
                return;
            }

            if (previousPosition <= currentPosition)
            {
                _logger.Info("Skipped production order adjustment because previous position is not greater than current position.");
                return;
            }

            if (string.IsNullOrWhiteSpace(previousSoNum) ||
                string.IsNullOrWhiteSpace(previousDie) ||
                string.IsNullOrWhiteSpace(currentSoNum) ||
                string.IsNullOrWhiteSpace(currentDie))
            {
                _logger.Info("Skipped production order adjustment because one or more required values are missing.");
                return;
            }

            int newProductionOrder = previousPosition;

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int previousUpdated = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProductionOrderSqlScripts.UpdatePreviousJobProductionOrder,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@newProductionOrder", SqlDbType.Int, newProductionOrder);
                            SqlParameterMapper.Add(parameters, "@prevSonum", SqlDbType.VarChar, previousSoNum, 100);
                            SqlParameterMapper.Add(parameters, "@prevDie", SqlDbType.VarChar, previousDie, 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });

                    int currentUpdated = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProductionOrderSqlScripts.UpdateCurrentJobProductionOrder,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@nextProductionOrder", SqlDbType.Int, newProductionOrder + 1);
                            SqlParameterMapper.Add(parameters, "@currSonum", SqlDbType.VarChar, currentSoNum, 100);
                            SqlParameterMapper.Add(parameters, "@currDie", SqlDbType.VarChar, currentDie, 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });

                    if (previousUpdated == 0 || currentUpdated == 0)
                    {
                        throw new InvalidOperationException("Unable to adjust production order because one or both jobs were not found.");
                    }
                });

            _logger.Info("Finished adjusting production order successfully.");
        }

        public void AdjustPreviousJobIfNeeded(
            int currentPosition,
            int previousPosition,
            string previousSoNum,
            string previousDie,
            int pressNum) {
            _logger.Info("Checking whether previous job production order needs adjustment.");

            if (currentPosition <= 0 || previousPosition < 0)
            {
                _logger.Info("Skipped previous job adjustment because position values are invalid.");
                return;
            }

            if ((currentPosition - previousPosition) <= 1)
            {
                _logger.Info("Skipped previous job adjustment because no gap exists.");
                return;
            }

            if (string.IsNullOrWhiteSpace(previousSoNum) || string.IsNullOrWhiteSpace(previousDie))
            {
                _logger.Info("Skipped previous job adjustment because previous job values are missing.");
                return;
            }

            int newProductionOrder = currentPosition - 1;

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProductionOrderSqlScripts.AdjustPreviousJobProductionOrder,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@newProductionOrder", SqlDbType.Int, newProductionOrder);
                            SqlParameterMapper.Add(parameters, "@prevSonum", SqlDbType.VarChar, previousSoNum, 100);
                            SqlParameterMapper.Add(parameters, "@prevDie", SqlDbType.VarChar, previousDie, 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });

                    if (rows == 0)
                    {
                        throw new InvalidOperationException("Unable to adjust previous job because no matching row was found.");
                    }
                });

            _logger.Info("Finished adjusting previous job production order successfully.");
        }

        public void AdjustPreviousJobIfNeededNegative(
          int currentPosition,
          int previousPosition,
          string previousSoNum,
          string previousDie,
          int pressNum) {
            _logger.Info("Checking whether previous job production order needs negative adjustment.");

            if (currentPosition <= 0 || previousPosition <= 0)
            {
                _logger.Info("Skipped negative previous job adjustment because position values are invalid.");
                return;
            }

            if ((previousPosition - currentPosition) <= 1)
            {
                _logger.Info("Skipped negative previous job adjustment because no reverse gap exists.");
                return;
            }

            if (string.IsNullOrWhiteSpace(previousSoNum) || string.IsNullOrWhiteSpace(previousDie))
            {
                _logger.Info("Skipped negative previous job adjustment because previous job values are missing.");
                return;
            }

            int newProductionOrder = currentPosition - 1;

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProductionOrderSqlScripts.AdjustPreviousJobProductionOrderNegative,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@newProductionOrder", SqlDbType.Int, newProductionOrder);
                            SqlParameterMapper.Add(parameters, "@prevSonum", SqlDbType.VarChar, previousSoNum, 100);
                            SqlParameterMapper.Add(parameters, "@prevDie", SqlDbType.VarChar, previousDie, 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });

                    if (rows == 0)
                    {
                        throw new InvalidOperationException("Unable to negatively adjust previous job because no matching row was found.");
                    }
                });

            _logger.Info("Finished negative adjustment of previous job production order successfully.");
        }

        public void ShiftMatchingProductionOrdersUp(
              int pressNum,
              string productionOrderText,
              string soNum,
              string die) {
            _logger.Info($"Shifting matching production orders up for press {pressNum}.");

            if (pressNum <= 0)
            {
                _logger.Info("Skipped production order shift because press number is invalid.");
                return;
            }

            if (!int.TryParse(productionOrderText?.Trim(), out int productionOrder))
            {
                _logger.Info("Skipped production order shift because production order is invalid.");
                return;
            }

            if (string.IsNullOrWhiteSpace(soNum) || string.IsNullOrWhiteSpace(die))
            {
                _logger.Info("Skipped production order shift because job key values are missing.");
                return;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProductionOrderSqlScripts.ShiftMatchingProductionOrdersUp,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@Pressnum", SqlDbType.Int, pressNum);
                            SqlParameterMapper.Add(parameters, "@ProductionOrder", SqlDbType.Int, productionOrder);
                            SqlParameterMapper.Add(parameters, "@Sonum", SqlDbType.VarChar, soNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@Die", SqlDbType.VarChar, die.Trim(), 50);
                        });
                });

            _logger.Info($"Finished shifting matching production orders up for press {pressNum}.");
        }
    }
}
