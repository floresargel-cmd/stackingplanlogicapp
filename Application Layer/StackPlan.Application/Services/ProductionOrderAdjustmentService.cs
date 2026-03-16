using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides services to adjust production order sequences for jobs on manufacturing presses.
    /// 
    /// Responsibilities:
    /// - Reorder two jobs when one must be moved ahead of another.
    /// - Close gaps in a production sequence by moving the previous job immediately before the current job.
    /// - Handle negative adjustments when a job must move backward in the sequence.
    /// - Shift production order values up when inserting a job into the sequence.
    /// 
    /// Implementation notes:
    /// - All database updates are executed inside transactions via <see cref="ISqlExecutionStrategy.ExecuteInTransaction"/>.
    /// - SQL command text is provided by <see cref="ProductionOrderSqlScripts"/> constants.
    /// - The service logs start/finish and skipped conditions using the injected <see cref="ILogger"/>.
    /// - Methods perform basic parameter validation and will no-op (return) when input is invalid.
    /// 
    /// Thread-safety:
    /// - The class is stateless except for readonly dependencies and is safe for concurrent use from multiple threads,
    ///   provided the underlying <see cref="ISqlExecutionStrategy"/> and <see cref="ILogger"/> implementations are thread-safe.
    /// </summary>
    public sealed class ProductionOrderAdjustmentService : IProductionOrderAdjustmentService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductionOrderAdjustmentService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for the StackPlan database. Required.</param>
        /// <param name="sqlExecutionStrategy">Strategy used to execute SQL commands and transactions. Required.</param>
        /// <param name="logger">Logger used to record informational and error events. Required.</param>
        /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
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
        /// </summary>
        /// <param name="previousPosition">
        /// The current position of the previous job in the production sequence.
        /// Must be greater than 0 and strictly greater than <paramref name="currentPosition"/>.
        /// </param>
        /// <param name="currentPosition">The current position of the current job. Must be greater than 0.</param>
        /// <param name="previousSoNum">Sales order number of the previous job. Required, non-empty.</param>
        /// <param name="previousDie">Die identifier of the previous job. Required, non-empty.</param>
        /// <param name="currentSoNum">Sales order number of the current job. Required, non-empty.</param>
        /// <param name="currentDie">Die identifier of the current job. Required, non-empty.</param>
        /// <param name="pressNum">Press number where the jobs are located.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when one or both jobs could not be located or updated by the SQL scripts executed in the transaction.
        /// </exception>
        /// <remarks>
        /// Behavior:
        /// - Validates inputs and logs a skip when inputs are invalid.
        /// - Sets the previous job's production order to <paramref name="previousPosition"/> and the current job's production
        ///   order to <c>previousPosition + 1</c>.
        /// - Executes two update statements in a single transaction:
        ///     - <see cref="ProductionOrderSqlScripts.UpdatePreviousJobProductionOrder"/>
        ///     - <see cref="ProductionOrderSqlScripts.UpdateCurrentJobProductionOrder"/>
        /// - If either update affects 0 rows, the transaction rolls back and an <see cref="InvalidOperationException"/> is thrown.
        /// - Uses a 120 second command timeout for each statement.
        /// 
        /// Side effects:
        /// - Alters rows in the StackPlan database. Caller should ensure concurrent callers won't create inconsistent state.
        /// </remarks>
        /// <example>
        /// Example usage:
        /// <code>
        /// var svc = new ProductionOrderAdjustmentService(conn, sqlStrategy, logger);
        /// svc.AdjustProductionOrder(previousPosition: 5, currentPosition: 3, previousSoNum: "SO123", previousDie: "D1", currentSoNum: "SO124", currentDie: "D2", pressNum: 2);
        /// </code>
        /// </example>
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
        /// Moves the previous job to be immediately before the current job to close a positive gap in the sequence.
        /// </summary>
        /// <param name="currentPosition">The current job position. Must be greater than 0.</param>
        /// <param name="previousPosition">The previous job position. Must be greater than or equal to 0.</param>
        /// <param name="previousSoNum">Sales order number of the previous job. Required, non-empty.</param>
        /// <param name="previousDie">Die identifier of the previous job. Required, non-empty.</param>
        /// <param name="pressNum">Press number where the job resides.</param>
        /// <exception cref="InvalidOperationException">Thrown when the SQL update did not affect any rows for the specified job.</exception>
        /// <remarks>
        /// Behavior:
        /// - Validates input and returns when invalid.
        /// - If the gap (currentPosition - previousPosition) is greater than 1, sets the previous job's production order to <c>currentPosition - 1</c>.
        /// - Executes <see cref="ProductionOrderSqlScripts.AdjustPreviousJobProductionOrder"/> inside a transaction with a 120s timeout.
        /// - Throws <see cref="InvalidOperationException"/> when no rows are updated (indicating the specified job was not found).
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
        /// Adjusts the previous job when it must move backward in the sequence (negative adjustment).
        /// </summary>
        /// <param name="currentPosition">The current job position. Must be greater than 0.</param>
        /// <param name="previousPosition">The previous job position. Must be greater than 0.</param>
        /// <param name="previousSoNum">Sales order number of the previous job. Required, non-empty.</param>
        /// <param name="previousDie">Die identifier of the previous job. Required, non-empty.</param>
        /// <param name="pressNum">Press number where the job resides.</param>
        /// <exception cref="InvalidOperationException">Thrown when the SQL update did not affect any rows for the specified job.</exception>
        /// <remarks>
        /// Behavior:
        /// - Validates input and returns when invalid.
        /// - If (previousPosition - currentPosition) &gt; 1, sets the previous job's production order to <c>currentPosition - 1</c>.
        /// - Executes <see cref="ProductionOrderSqlScripts.AdjustPreviousJobProductionOrderNegative"/> inside a transaction.
        /// - Throws <see cref="InvalidOperationException"/> when no rows are updated.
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
        /// Shifts all production orders up by one for jobs on a specified press whose production order is
        /// greater than or equal to the provided threshold, excluding the job identified by <paramref name="soNum"/> and <paramref name="die"/>.
        /// </summary>
        /// <param name="pressNum">Press number where the jobs are located. Must be greater than 0.</param>
        /// <param name="productionOrderText">Production order threshold as text; parsed with <see cref="int.TryParse(string,out int)"/>. Required.</param>
        /// <param name="soNum">Sales order number of the job to exclude from shifting. Required, non-empty.</param>
        /// <param name="die">Die identifier of the job to exclude from shifting. Required, non-empty.</param>
        /// <remarks>
        /// Behavior:
        /// - Validates inputs and returns when invalid.
        /// - Parses <paramref name="productionOrderText"/> to an integer and executes
        ///   <see cref="ProductionOrderSqlScripts.ShiftMatchingProductionOrdersUp"/> inside a transaction to increment
        ///   production order values (>= parsed value) by 1, excluding the specified job.
        /// - Uses a 120s timeout for the command.
        /// 
        /// Usage notes:
        /// - Useful when inserting a job into a sequence to make room at the given production order.
        /// - Caller should ensure concurrency control to avoid race conditions with concurrent inserts/updates.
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
