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
    /// Service responsible for updating production order statuses in the stack plan system.
    /// Handles status transitions for production orders based on position changes and basket states.
    /// </summary>
    public sealed class StatusUpdateService : IStatusUpdateService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="StatusUpdateService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the stack plan database.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger for recording service operations.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the parameters are null.
        /// </exception>
        public StatusUpdateService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Updates the completed status for production orders positioned before a specified position.
        /// Only executes if the previous position is greater than 1 and can be parsed as an integer.
        /// </summary>
        /// <param name="pressNum">The press number identifying the production line.</param>
        /// <param name="previousPositionText">The previous position as a text value to be parsed.</param>
        /// <remarks>
        /// This method does nothing if:
        /// - The previous position text cannot be parsed as an integer
        /// - The previous position equals 1
        /// Updates are executed within a database transaction using ReadCommitted isolation level.
        /// </remarks>
        public void UpdateStatusIfNeeded(int pressNum, string previousPositionText) {
            if (!int.TryParse(previousPositionText?.Trim(), out int previousPosition))
            {
                return;
            }

            if (previousPosition == 1)
            {
                return;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        StatusUpdateSqlScripts.UpdateCompletedStatusBeforeProductionOrder,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@ppos", SqlDbType.Int, previousPosition);
                            SqlParameterMapper.Add(parameters, "@pressnum", SqlDbType.Int, pressNum);
                        });
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info($"Updated completed statuses before production order for press {pressNum}.");
        }

        /// <summary>
        /// Updates the active status for production orders positioned after a specified position.
        /// Only executes if the current position is greater than 1 and can be parsed as an integer.
        /// </summary>
        /// <param name="pressNum">The press number identifying the production line.</param>
        /// <param name="currentPositionText">The current position as a text value to be parsed.</param>
        /// <remarks>
        /// This method does nothing if:
        /// - The current position text cannot be parsed as an integer
        /// - The current position equals 1
        /// Updates are executed within a database transaction using ReadCommitted isolation level.
        /// </remarks>
        public void UpdateStatusForProductionOrder(int pressNum, string currentPositionText) {
            if (!int.TryParse(currentPositionText?.Trim(), out int currentPosition))
            {
                return;
            }

            if (currentPosition == 1)
            {
                return;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        StatusUpdateSqlScripts.UpdateActiveStatusAfterProductionOrder,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@ppos", SqlDbType.Int, currentPosition);
                            SqlParameterMapper.Add(parameters, "@pressnum", SqlDbType.Int, pressNum);
                        });
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info($"Updated active statuses after production order for press {pressNum}.");
        }

        /// <summary>
        /// Updates the completed status for a production order when the last basket field is empty.
        /// Only executes when the last basket is empty/whitespace and both sales order number and die are provided.
        /// </summary>
        /// <param name="pressNum">The press number identifying the production line.</param>
        /// <param name="soNum">The sales order number identifying the production order.</param>
        /// <param name="die">The die identifier for the production order.</param>
        /// <param name="lastBasket">The last basket value to check for emptiness.</param>
        /// <remarks>
        /// This method does nothing if:
        /// - The last basket parameter is not empty or whitespace
        /// - Either sales order number or die is empty or whitespace
        /// Logs a warning if no rows are affected by the update operation.
        /// Updates are executed within a database transaction using ReadCommitted isolation level.
        /// </remarks>
        public void UpdateStatusIfLastBasketEmpty(int pressNum, string soNum, string die, string lastBasket) {
            if (!string.IsNullOrWhiteSpace(lastBasket?.Trim()))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(soNum) || string.IsNullOrWhiteSpace(die))
            {
                return;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        StatusUpdateSqlScripts.UpdateCompletedStatusIfLastBasketEmpty,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, die.Trim(), 50);
                            SqlParameterMapper.Add(parameters, "@pressnum", SqlDbType.Int, pressNum);
                        });

                    if (rows == 0)
                    {
                        _logger.Info($"No rows matched for empty-last-basket status update. Press={pressNum}, SONum={soNum}, Die={die}");
                    }
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info($"Updated completed status because last basket is empty for press {pressNum}.");
        }
    }
}
