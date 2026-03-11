using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using DataIsolationLevel = System.Data.IsolationLevel;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for adjusting production order sequences for jobs on a press.
    /// Handles reordering operations, gap adjustments, and position shifts within a transactional context.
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
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger for recording operations and diagnostics.</param>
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
        /// Adjusts the production order when a job is moved to an earlier position in the sequence.
        /// Sets the previous job to the current position and the current job to the position immediately after.
        /// </summary>
        /// <param name="previousPosition">The position of the job being moved (must be greater than currentPosition).</param>
        /// <param name="currentPosition">The target position where the job is being moved to.</param>
        /// <param name="previousSoNum">The sales order number of the job being moved.</param>
        /// <param name="previousDie">The die identifier of the job being moved.</param>
        /// <param name="currentSoNum">The sales order number of the job at the target position.</param>
        /// <param name="currentDie">The die identifier of the job at the target position.</param>
        /// <param name="pressNum">The press number where the adjustment occurs.</param>
        /// <remarks>
        /// This method performs validation and skips adjustment if:
        /// - Either position is invalid (≤ 0)
        /// - The previous position is not greater than the current position
        /// - Any required string values are missing
        /// The operation is performed within a database transaction with ReadCommitted isolation level.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Thrown when one or both jobs cannot be found in the database.</exception>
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
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info("Finished adjusting production order successfully.");
        }

        /// <summary>
        /// Adjusts the production order of a previous job if a gap exists between it and the current position.
        /// Closes the gap by setting the previous job's order to one position before the current.
        /// </summary>
        /// <param name="currentPosition">The position of the current job in the sequence.</param>
        /// <param name="previousPosition">The position of the previous job in the sequence.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number where the adjustment occurs.</param>
        /// <remarks>
        /// This method performs validation and skips adjustment if:
        /// - Current position is ≤ 0 or previous position is &lt; 0
        /// - The gap between positions is ≤ 1 (no gap to close)
        /// - Previous job identifiers are missing
        /// The operation is performed within a database transaction with ReadCommitted isolation level.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Thrown when no matching previous job is found in the database.</exception>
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
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info("Finished adjusting previous job production order successfully.");
        }

        /// <summary>
        /// Adjusts the production order of a previous job when a reverse gap exists (previous position is greater than current).
        /// Moves the previous job closer to the current position by setting it to one position before the current.
        /// </summary>
        /// <param name="currentPosition">The position of the current job in the sequence.</param>
        /// <param name="previousPosition">The position of the previous job in the sequence (expected to be greater than current).</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number where the adjustment occurs.</param>
        /// <remarks>
        /// This method performs validation and skips adjustment if:
        /// - Either position is ≤ 0
        /// - The reverse gap between positions is ≤ 1
        /// - Previous job identifiers are missing
        /// The operation is performed within a database transaction with ReadCommitted isolation level.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Thrown when no matching previous job is found in the database.</exception>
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
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info("Finished negative adjustment of previous job production order successfully.");
        }

        /// <summary>
        /// Shifts production orders up (increments them) for all jobs matching or exceeding a specific production order,
        /// excluding the specified job identified by sales order and die.
        /// </summary>
        /// <param name="pressNum">The press number where the shift occurs.</param>
        /// <param name="productionOrderText">The production order threshold as a string (will be parsed to integer).</param>
        /// <param name="soNum">The sales order number of the job to exclude from the shift.</param>
        /// <param name="die">The die identifier of the job to exclude from the shift.</param>
        /// <remarks>
        /// This method performs validation and skips the shift if:
        /// - Press number is ≤ 0
        /// - Production order text cannot be parsed to a valid integer
        /// - Sales order or die identifiers are missing
        /// The operation is performed within a database transaction with ReadCommitted isolation level.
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
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info($"Finished shifting matching production orders up for press {pressNum}.");
        }
    }
}
