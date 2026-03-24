using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides services for adjusting production order positions within the StackPlan system.
    /// Handles logic for updating, shifting, and correcting production order values for jobs on a press,
    /// ensuring data consistency and correct sequencing in the database.
    /// </summary>
    public sealed class ProductionOrderAdjustmentService : IProductionOrderAdjustmentService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductionOrderAdjustmentService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for transactional operations.</param>
        /// <param name="logger">The logger for recording informational and error messages.</param>
        /// <exception cref="ArgumentNullException">Thrown if any dependency is null.</exception>
        public ProductionOrderAdjustmentService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Adjusts the production order of two jobs by updating their positions in the database.
        /// Only executes if the previous job's position is greater than the current job's position and all required values are provided.
        /// Throws an exception if either job is not found.
        /// </summary>
        /// <param name="previousPosition">The production order of the previous job.</param>
        /// <param name="currentPosition">The production order of the current job.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="currentSoNum">The sales order number of the current job.</param>
        /// <param name="currentDie">The die identifier of the current job.</param>
        /// <param name="pressNum">The press number.</param>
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

        /// <summary>
        /// Adjusts the production order of the previous job if there is a gap between the current and previous positions.
        /// Only executes if the gap is greater than one and all required values are provided.
        /// Throws an exception if the previous job is not found.
        /// </summary>
        /// <param name="currentPosition">The production order of the current job.</param>
        /// <param name="previousPosition">The production order of the previous job.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number.</param>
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

        /// <summary>
        /// Adjusts the production order of the previous job in the negative direction if there is a reverse gap.
        /// Only executes if the previous position is sufficiently greater than the current position and all required values are provided.
        /// Throws an exception if the previous job is not found.
        /// </summary>
        /// <param name="currentPosition">The production order of the current job.</param>
        /// <param name="previousPosition">The production order of the previous job.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number.</param>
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

        /// <summary>
        /// Shifts up the production orders of jobs matching the specified press, sales order, and die,
        /// starting from the given production order value.
        /// Only executes if all required values are valid and provided.
        /// </summary>
        /// <param name="pressNum">The press number.</param>
        /// <param name="productionOrderText">The production order value as a string.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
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
