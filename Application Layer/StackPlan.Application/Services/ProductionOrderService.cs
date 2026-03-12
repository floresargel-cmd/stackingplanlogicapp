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
    /// Provides services for managing production order operations including reordering and basket management.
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
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger instance for logging operations and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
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
        /// Reorders production orders for both presses and resets all basket assignments within a single transaction.
        /// </summary>
        /// <remarks>
        /// This method executes the following operations in a transactional manner:
        /// <list type="number">
        /// <item><description>Reorders production orders for Press 1</description></item>
        /// <item><description>Reorders production orders for Press 2</description></item>
        /// <item><description>Resets all basket assignments to null</description></item>
        /// </list>
        /// If any operation fails, the entire transaction is rolled back.
        /// </remarks>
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
        /// Reorders production orders for a specific press within an existing transaction.
        /// </summary>
        /// <param name="connection">The SQL connection to use for the operation.</param>
        /// <param name="transaction">The SQL transaction to execute the operation within.</param>
        /// <param name="pressNum">The press number to reorder production orders for (e.g., 1 or 2).</param>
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
