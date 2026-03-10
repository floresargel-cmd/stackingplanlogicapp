using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for managing production order operations including reordering and basket management.
    /// </summary>
    public sealed class ProductionOrderService : IProductionOrderService
    {
        /// <summary>
        /// The connection string for the StackPlan database.
        /// </summary>
        private readonly string _stackPlanConnectionString;

        /// <summary>
        /// Strategy for executing SQL commands with transaction support.
        /// </summary>
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Logger instance for recording service operations and events.
        /// </summary>
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductionOrderService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for StackPlan operations.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for managing database transactions.</param>
        /// <param name="logger">The logger instance for recording service activity.</param>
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
        /// This method executes the following operations in sequence within a READ COMMITTED transaction:
        /// <list type="number">
        /// <item><description>Reorders production orders for press 1</description></item>
        /// <item><description>Reorders production orders for press 2</description></item>
        /// <item><description>Resets all basket assignments to null</description></item>
        /// </list>
        /// The operation is logged upon successful completion.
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
                }, IsolationLevel.ReadCommitted);

            _logger.Info("Production order reordering and basket reset completed.");
        }

        /// <summary>
        /// Reorders production orders for a specific press within an active database transaction.
        /// </summary>
        /// <param name="connection">The active SQL connection to the database.</param>
        /// <param name="transaction">The SQL transaction context for the operation.</param>
        /// <param name="pressNum">The press number (1 or 2) for which production orders should be reordered.</param>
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
