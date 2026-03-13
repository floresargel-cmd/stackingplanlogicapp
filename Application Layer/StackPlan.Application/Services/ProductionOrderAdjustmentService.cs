using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides services for adjusting production order sequences for jobs on manufacturing presses.
    /// This service handles reordering jobs, managing production order gaps, and shifting orders up when necessary.
    /// </summary>
    public sealed class ProductionOrderAdjustmentService : IProductionOrderAdjustmentService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductionOrderAdjustmentService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger for recording service operations.</param>
        /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
        public ProductionOrderAdjustmentService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Adjusts the production order for two jobs when the previous job needs to be moved ahead of the current job.
        /// This method updates both jobs in a single transaction, setting the previous job to the previous position
        /// and the current job to the next sequential position.
        /// </summary>
        /// <param name="previousPosition">The position of the previous job. Must be greater than 0 and greater than currentPosition.</param>
        /// <param name="currentPosition">The position of the current job. Must be greater than 0.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="currentSoNum">The sales order number of the current job.</param>
        /// <param name="currentDie">The die identifier of the current job.</param>
        /// <param name="pressNum">The press number where the jobs are located.</param>
        /// <exception cref="InvalidOperationException">Thrown when one or both jobs cannot be found in the database.</exception>
        /// <remarks>
        /// The method will skip adjustment if:
        /// - Either position is less than or equal to 0
        /// - Previous position is not greater than current position
        /// - Any required string parameter is null or whitespace
        /// </remarks>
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
        /// Adjusts the production order of the previous job to close gaps in the production sequence.
        /// This method moves the previous job to be immediately before the current job when a gap exists.
        /// </summary>
        /// <param name="currentPosition">The position of the current job. Must be greater than 0.</param>
        /// <param name="previousPosition">The position of the previous job. Must be greater than or equal to 0.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number where the jobs are located.</param>
        /// <exception cref="InvalidOperationException">Thrown when the previous job cannot be found in the database.</exception>
        /// <remarks>
        /// The method will skip adjustment if:
        /// - Current position is less than or equal to 0 or previous position is less than 0
        /// - The gap between positions is 1 or less (no adjustment needed)
        /// - Previous job identifiers are null or whitespace
        /// </remarks>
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
        /// Adjusts the production order of the previous job when it needs to move backward in the sequence.
        /// This method handles cases where the previous position is greater than the current position and a gap exists.
        /// </summary>
        /// <param name="currentPosition">The position of the current job. Must be greater than 0.</param>
        /// <param name="previousPosition">The position of the previous job. Must be greater than 0.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number where the jobs are located.</param>
        /// <exception cref="InvalidOperationException">Thrown when the previous job cannot be found in the database.</exception>
        /// <remarks>
        /// The method will skip adjustment if:
        /// - Either position is less than or equal to 0
        /// - The reverse gap between positions is 1 or less (no adjustment needed)
        /// - Previous job identifiers are null or whitespace
        /// </remarks>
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
        /// Shifts all production orders up by one for jobs on a specific press that have a production order 
        /// greater than or equal to the specified value, excluding the job identified by the provided sales order and die.
        /// </summary>
        /// <param name="pressNum">The press number where the jobs are located. Must be greater than 0.</param>
        /// <param name="productionOrderText">The production order threshold as a string. Must be parseable as an integer.</param>
        /// <param name="soNum">The sales order number of the job to exclude from the shift.</param>
        /// <param name="die">The die identifier of the job to exclude from the shift.</param>
        /// <remarks>
        /// The method will skip the shift if:
        /// - Press number is less than or equal to 0
        /// - Production order text cannot be parsed as an integer
        /// - Sales order number or die identifier is null or whitespace
        /// This operation is useful when inserting a job into the production sequence.
        /// </remarks>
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
