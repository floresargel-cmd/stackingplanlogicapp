using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides operations for adjusting production order positions and managing job scheduling
    /// within a press schedule, persisted in the <c>epicsProduction2</c> table.
    /// </summary>
    /// <remarks>
    /// This service encapsulates all reordering logic for production orders on a given press.
    /// Each mutation is executed within a database transaction via <see cref="ISqlExecutionStrategy"/>
    /// to ensure atomicity. Input validation is performed before any database access; invalid or
    /// no-op scenarios are logged and silently skipped. When a required database update affects
    /// zero rows an <see cref="InvalidOperationException"/> is thrown to signal a schedule inconsistency.
    /// </remarks>
    public sealed class ProductionOrderAdjustmentService : IProductionOrderAdjustmentService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductionOrderAdjustmentService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">
        /// The connection string used to connect to the StackPlan database. Must not be <c>null</c>.
        /// </param>
        /// <param name="sqlExecutionStrategy">
        /// The SQL execution strategy that provides transaction management and deadlock retry logic. Must not be <c>null</c>.
        /// </param>
        /// <param name="logger">
        /// The logger used to record informational messages and diagnostics. Must not be <c>null</c>.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is <c>null</c>.
        /// </exception>
        public ProductionOrderAdjustmentService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Adjusts the production order by swapping the positions of a previous and current job when
        /// the previous position is greater than the current position (upward move in the schedule).
        /// </summary>
        /// <param name="previousPosition">
        /// The original position of the job being moved. Must be greater than zero and greater than <paramref name="currentPosition"/>.
        /// </param>
        /// <param name="currentPosition">
        /// The target position for the job being moved. Must be greater than zero.
        /// </param>
        /// <param name="previousSoNum">The sales order number of the previous (original) job. Must not be null or whitespace.</param>
        /// <param name="previousDie">The die identifier of the previous (original) job. Must not be null or whitespace.</param>
        /// <param name="currentSoNum">The sales order number of the current (target) job. Must not be null or whitespace.</param>
        /// <param name="currentDie">The die identifier of the current (target) job. Must not be null or whitespace.</param>
        /// <param name="pressNum">The press number that scopes the adjustment to a single press.</param>
        /// <remarks>
        /// <para>
        /// The method assigns the previous job's production order to <paramref name="previousPosition"/> and sets the
        /// current job's production order to <paramref name="previousPosition"/> + 1. Both updates are executed
        /// within a single transaction; if either update affects zero rows an <see cref="InvalidOperationException"/>
        /// is thrown and the transaction is rolled back.
        /// </para>
        /// <para>
        /// The method silently returns (no-op) when:
        /// <list type="bullet">
        ///   <item><description>Either position is less than or equal to zero.</description></item>
        ///   <item><description><paramref name="previousPosition"/> is less than or equal to <paramref name="currentPosition"/>.</description></item>
        ///   <item><description>Any of the SO number or die parameters are null or whitespace.</description></item>
        /// </list>
        /// </para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// Thrown when one or both jobs are not found in the database (zero rows updated).
        /// </exception>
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
        /// Adjusts the previous job's production order when a forward (positive) gap exists between
        /// the current and previous positions, closing the gap by moving the previous job to
        /// <paramref name="currentPosition"/> − 1.
        /// </summary>
        /// <param name="currentPosition">
        /// The current position in the schedule. Must be greater than zero.
        /// </param>
        /// <param name="previousPosition">
        /// The previous position in the schedule. Must be zero or greater. The gap
        /// (<paramref name="currentPosition"/> − <paramref name="previousPosition"/>) must be greater than 1
        /// for an adjustment to occur.
        /// </param>
        /// <param name="previousSoNum">The sales order number of the previous job. Must not be null or whitespace.</param>
        /// <param name="previousDie">The die identifier of the previous job. Must not be null or whitespace.</param>
        /// <param name="pressNum">The press number that scopes the adjustment to a single press.</param>
        /// <remarks>
        /// <para>
        /// The update is executed within a single transaction. If the update affects zero rows an
        /// <see cref="InvalidOperationException"/> is thrown and the transaction is rolled back.
        /// </para>
        /// <para>
        /// The method silently returns (no-op) when:
        /// <list type="bullet">
        ///   <item><description><paramref name="currentPosition"/> is less than or equal to zero, or <paramref name="previousPosition"/> is negative.</description></item>
        ///   <item><description>The gap between positions is 1 or less (no adjustment needed).</description></item>
        ///   <item><description><paramref name="previousSoNum"/> or <paramref name="previousDie"/> is null or whitespace.</description></item>
        /// </list>
        /// </para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no matching row is found in the database for the specified previous job.
        /// </exception>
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
        /// Adjusts the previous job's production order when a reverse (negative) gap exists between
        /// the previous and current positions, closing the gap by moving the previous job to
        /// <paramref name="currentPosition"/> − 1.
        /// </summary>
        /// <param name="currentPosition">
        /// The current position in the schedule. Must be greater than zero.
        /// </param>
        /// <param name="previousPosition">
        /// The previous position in the schedule. Must be greater than zero. The reverse gap
        /// (<paramref name="previousPosition"/> − <paramref name="currentPosition"/>) must be greater than 1
        /// for an adjustment to occur.
        /// </param>
        /// <param name="previousSoNum">The sales order number of the previous job. Must not be null or whitespace.</param>
        /// <param name="previousDie">The die identifier of the previous job. Must not be null or whitespace.</param>
        /// <param name="pressNum">The press number that scopes the adjustment to a single press.</param>
        /// <remarks>
        /// <para>
        /// This method is the complement of <see cref="AdjustPreviousJobIfNeeded"/> and handles the case where
        /// a job has moved downward in the schedule (from a smaller index to a larger index), requiring the
        /// neighboring previous job to be repositioned. The update is executed within a single transaction.
        /// </para>
        /// <para>
        /// The method silently returns (no-op) when:
        /// <list type="bullet">
        ///   <item><description>Either position is less than or equal to zero.</description></item>
        ///   <item><description>The reverse gap between positions is 1 or less (no adjustment needed).</description></item>
        ///   <item><description><paramref name="previousSoNum"/> or <paramref name="previousDie"/> is null or whitespace.</description></item>
        /// </list>
        /// </para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no matching row is found in the database for the specified previous job.
        /// </exception>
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
        /// Shifts all production orders that match the specified criteria upward (toward lower index values)
        /// on the given press to recompact the schedule after a removal or reorder.
        /// </summary>
        /// <param name="pressNum">
        /// The press number used to scope the shift. Must be greater than zero.
        /// </param>
        /// <param name="productionOrderText">
        /// A text representation of the production order to match. Must be parseable to an <see cref="int"/>;
        /// leading and trailing whitespace is trimmed before parsing.
        /// </param>
        /// <param name="soNum">The sales order number to match. Must not be null or whitespace.</param>
        /// <param name="die">The die identifier to match. Must not be null or whitespace.</param>
        /// <remarks>
        /// <para>
        /// The shift is executed within a single transaction. Unlike other methods on this service, a zero-row
        /// update is not treated as an error because there may be no matching rows to shift.
        /// </para>
        /// <para>
        /// The method silently returns (no-op) when:
        /// <list type="bullet">
        ///   <item><description><paramref name="pressNum"/> is less than or equal to zero.</description></item>
        ///   <item><description><paramref name="productionOrderText"/> cannot be parsed to an integer.</description></item>
        ///   <item><description><paramref name="soNum"/> or <paramref name="die"/> is null or whitespace.</description></item>
        /// </list>
        /// </para>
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
