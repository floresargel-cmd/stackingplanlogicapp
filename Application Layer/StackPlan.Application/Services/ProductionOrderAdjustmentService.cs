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
    /// Provides services for adjusting production order sequences for jobs on a press.
    /// This service manages the reordering of production jobs by updating their positions
    /// in the production schedule through transactional database operations.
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
        /// <param name="sqlExecutionStrategy">The strategy used to execute SQL commands and transactions.</param>
        /// <param name="logger">The logger instance for recording operational information.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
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
        /// Adjusts the production order for two jobs when a job is moved to an earlier position in the schedule.
        /// This method reorders jobs when the previous job's position is greater than the current job's position,
        /// setting the previous job to the current position and the current job to the next sequential position.
        /// </summary>
        /// <param name="previousPosition">The position of the previous job in the production order (must be greater than 0).</param>
        /// <param name="currentPosition">The position of the current job in the production order (must be greater than 0).</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier for the previous job.</param>
        /// <param name="currentSoNum">The sales order number of the current job.</param>
        /// <param name="currentDie">The die identifier for the current job.</param>
        /// <param name="pressNum">The press number where the jobs are scheduled.</param>
        /// <remarks>
        /// The adjustment is skipped if:
        /// <list type="bullet">
        /// <item>Either position is less than or equal to 0</item>
        /// <item>The previous position is not greater than the current position</item>
        /// <item>Any required string parameter is null, empty, or whitespace</item>
        /// </list>
        /// Both job updates are executed within a single database transaction using ReadCommitted isolation level.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// Thrown when one or both jobs cannot be found in the database during the update operation.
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
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info("Finished adjusting production order successfully.");
        }

        /// <summary>
        /// Adjusts the production order of a previous job to fill gaps in the production sequence.
        /// This method moves the previous job to immediately before the current job when a gap greater than 1 exists.
        /// </summary>
        /// <param name="currentPosition">The position of the current job in the production order (must be greater than 0).</param>
        /// <param name="previousPosition">The position of the previous job in the production order (must be 0 or greater).</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier for the previous job.</param>
        /// <param name="pressNum">The press number where the job is scheduled.</param>
        /// <remarks>
        /// The adjustment is skipped if:
        /// <list type="bullet">
        /// <item>The current position is less than or equal to 0, or the previous position is less than 0</item>
        /// <item>The gap between positions is 1 or less (currentPosition - previousPosition &lt;= 1)</item>
        /// <item>The previous job's sales order number or die identifier is null, empty, or whitespace</item>
        /// </list>
        /// The previous job is moved to position (currentPosition - 1) to eliminate gaps in the sequence.
        /// The operation is executed within a database transaction using ReadCommitted isolation level.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no matching row is found for the previous job in the database.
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
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info("Finished adjusting previous job production order successfully.");
        }

        /// <summary>
        /// Adjusts the production order of a previous job when it needs to be moved backward in the schedule.
        /// This method handles the scenario where a job is moved to a later position, requiring the previous job
        /// to be repositioned to immediately before the current job to maintain sequence continuity.
        /// </summary>
        /// <param name="currentPosition">The position of the current job in the production order (must be greater than 0).</param>
        /// <param name="previousPosition">The position of the previous job in the production order (must be greater than 0).</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier for the previous job.</param>
        /// <param name="pressNum">The press number where the job is scheduled.</param>
        /// <remarks>
        /// The adjustment is skipped if:
        /// <list type="bullet">
        /// <item>Either position is less than or equal to 0</item>
        /// <item>The reverse gap between positions is 1 or less (previousPosition - currentPosition &lt;= 1)</item>
        /// <item>The previous job's sales order number or die identifier is null, empty, or whitespace</item>
        /// </list>
        /// This method handles the opposite scenario from <see cref="AdjustPreviousJobIfNeeded"/>, where the previous
        /// position is greater than the current position, indicating backward movement in the schedule.
        /// The operation is executed within a database transaction using ReadCommitted isolation level.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no matching row is found for the previous job in the database.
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
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info("Finished negative adjustment of previous job production order successfully.");
        }
    }
}
