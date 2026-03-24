using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides operations related to production orders, including reordering and basket reset functionality.
    /// </summary>
    public sealed class ProductionOrderService : IProductionOrderService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductionOrderService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy to use for database operations.</param>
        /// <param name="logger">The logger instance for logging operations.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if any of the constructor parameters are null.
        /// </exception>
        public ProductionOrderService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Reorders production orders for each press and resets basket assignments to null.
        /// Executes all operations within a single database transaction.
        /// </summary>
        public void ReorderProductionOrdersAndResetBaskets() {
            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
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

        /// <summary>
        /// Reorders production orders for a specific press.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">The SQL transaction to use.</param>
        /// <param name="pressNum">The press number for which to reorder production orders.</param>
        private void ReorderProductionOrderByPress(SqlConnection connection, SqlTransaction transaction, int pressNum) {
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
