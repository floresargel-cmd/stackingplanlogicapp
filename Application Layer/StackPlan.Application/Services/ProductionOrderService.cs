using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    public sealed class ProductionOrderService : IProductionOrderService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public ProductionOrderService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger)
        {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void ReorderProductionOrdersAndResetBaskets()
        {
            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                IsolationLevel.ReadCommitted,
                (connection, transaction) =>
                {
                    ReorderProductionOrderByPress(connection, transaction, 1);
                    ReorderProductionOrderByPress(connection, transaction, 2);

                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProductionSqlScripts.SetBasketsToNull,
                        120);
                });

            _logger.Info("Production order reordering and basket reset completed.");
        }

        private void ReorderProductionOrderByPress(SqlConnection connection, SqlTransaction transaction, int pressNum)
        {
            _ = _sqlExecutionStrategy.ExecuteNonQuery(
                connection,
                transaction,
                ProductionSqlScripts.ReorderProductionOrderByPress,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                });
        }
    }
}
