using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class StatusUpdateService : IStatusUpdateService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public StatusUpdateService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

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
