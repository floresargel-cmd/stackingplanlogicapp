using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides methods to update and reset job statuses in the StackPlan system.
    /// Handles status transitions for production orders, completed jobs, and empty baskets,
    /// using transactional SQL execution and logging.
    /// </summary>
    public sealed class StatusUpdateService : IStatusUpdateService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="StatusUpdateService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for transactional operations.</param>
        /// <param name="logger">The logger for recording status update operations.</param>
        /// <exception cref="ArgumentNullException">Thrown if any dependency is null.</exception>
        public StatusUpdateService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Updates the status of jobs to 'completed' before a production order, if the previous position is valid and not the first.
        /// </summary>
        /// <param name="pressNum">The press number.</param>
        /// <param name="previousPositionText">The previous position as a string.</param>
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
        /// Updates the status of jobs to 'active' after a production order, if the current position is valid and not the first.
        /// </summary>
        /// <param name="pressNum">The press number.</param>
        /// <param name="currentPositionText">The current position as a string.</param>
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
        /// Updates the status to 'completed' if the last basket is empty for a given job.
        /// </summary>
        /// <param name="pressNum">The press number.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="lastBasket">The last basket value.</param>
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
        /// Resets the status to 0 for the current job if it is present in the stack plan.
        /// </summary>
        /// <param name="isCurrentJobInStackPlan">Indicates if the current job is in the stack plan.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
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
