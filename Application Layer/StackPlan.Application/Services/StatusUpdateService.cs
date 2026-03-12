using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for managing production order status updates in the stack plan system.
    /// Handles status transitions based on position changes, basket states, and job completion.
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
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL operations with transaction support.</param>
        /// <param name="logger">The logger instance for recording service operations.</param>
        /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
        public StatusUpdateService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Updates the status to completed for production orders that precede the specified position.
        /// Only performs the update if the previous position is valid and greater than 1.
        /// </summary>
        /// <param name="pressNum">The press number for which to update statuses.</param>
        /// <param name="previousPositionText">The previous position in text format to parse.</param>
        /// <remarks>
        /// The method returns early without updating if:
        /// - The previousPositionText cannot be parsed to an integer.
        /// - The previous position is 1.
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
                });

            _logger.Info($"Updated completed statuses before production order for press {pressNum}.");
        }

        /// <summary>
        /// Updates the status to active for production orders that follow the specified position.
        /// Only performs the update if the current position is valid and greater than 1.
        /// </summary>
        /// <param name="pressNum">The press number for which to update statuses.</param>
        /// <param name="currentPositionText">The current position in text format to parse.</param>
        /// <remarks>
        /// The method returns early without updating if:
        /// - The currentPositionText cannot be parsed to an integer.
        /// - The current position is 1.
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
                });

            _logger.Info($"Updated active statuses after production order for press {pressNum}.");
        }

        /// <summary>
        /// Updates the status to completed for a production order when its last basket is empty.
        /// Only performs the update if the last basket is empty and required identifiers are provided.
        /// </summary>
        /// <param name="pressNum">The press number associated with the production order.</param>
        /// <param name="soNum">The sales order number identifying the production order.</param>
        /// <param name="die">The die identifier for the production order.</param>
        /// <param name="lastBasket">The last basket value to check for emptiness.</param>
        /// <remarks>
        /// The method returns early without updating if:
        /// - The lastBasket parameter is not empty or whitespace.
        /// - The soNum or die parameters are null, empty, or whitespace.
        /// Logs an informational message if no rows are affected by the update.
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
                });

            _logger.Info($"Updated completed status because last basket is empty for press {pressNum}.");
        }

        /// <summary>
        /// Resets the status to 0 for the current job if it exists in the stack plan.
        /// Only performs the reset if the job is in the stack plan and valid identifiers are provided.
        /// </summary>
        /// <param name="isCurrentJobInStackPlan">Indicates whether the current job exists in the stack plan.</param>
        /// <param name="soNum">The sales order number identifying the job.</param>
        /// <param name="die">The die identifier for the job.</param>
        /// <param name="pressNum">The press number associated with the job.</param>
        /// <remarks>
        /// The method returns early without updating if:
        /// - The isCurrentJobInStackPlan parameter is false.
        /// - The soNum or die parameters are null, empty, or whitespace.
        /// Logs an informational message if no rows are affected by the reset.
        /// </remarks>
        public void ResetStatusIfNeeded(bool isCurrentJobInStackPlan, string soNum, string die, int pressNum) {
            if (!isCurrentJobInStackPlan)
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
                        StatusUpdateSqlScripts.ResetStatusForCurrentJob,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, die.Trim(), 50);
                        });

                    if (rows == 0)
                    {
                        _logger.Info($"No rows matched for reset status. Press={pressNum}, SONum={soNum}, Die={die}");
                    }
                });

            _logger.Info($"Reset status to 0 for current job on press {pressNum}.");
        }
    }
}
