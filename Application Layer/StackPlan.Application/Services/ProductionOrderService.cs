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
    /// Provides services for managing production order operations including reordering and basket management.
    /// This service executes database operations within transactions to ensure data consistency.
    /// </summary>
    public sealed class ProductionOrderService : IProductionOrderService
    {
        /// <summary>
        /// The connection string for the StackPlan database.
        /// </summary>
        private readonly string _stackPlanConnectionString;

        /// <summary>
        /// The strategy for executing SQL commands with retry logic and transaction support.
        /// </summary>
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// The logger for recording service operations and diagnostics.
        /// </summary>
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductionOrderService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for StackPlan operations.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands with transaction support.</param>
        /// <param name="logger">The logger instance for recording operational information.</param>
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
        /// Reorders production orders for both press 1 and press 2, then resets all basket assignments to null.
        /// This operation is executed within a single database transaction using ReadCommitted isolation level
        /// to ensure data consistency across all operations.
        /// </summary>
        /// <remarks>
        /// The method performs the following operations in sequence:
        /// <list type="number">
        /// <item><description>Reorders production orders for press 1</description></item>
        /// <item><description>Reorders production orders for press 2</description></item>
        /// <item><description>Resets all basket assignments to null</description></item>
        /// </list>
        /// All operations are executed with a 120-second timeout. An informational log entry is recorded upon completion.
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
        /// Reorders production orders for a specific press within an existing database transaction.
        /// </summary>
        /// <param name="connection">The active SQL database connection.</param>
        /// <param name="transaction">The SQL transaction context for the operation.</param>
        /// <param name="pressNum">The press number (1 or 2) for which to reorder production orders.</param>
        /// <remarks>
        /// This method executes a SQL script with a 120-second timeout and passes the press number as a parameter.
        /// The operation is part of a larger transaction managed by the calling method.
        /// </remarks>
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
