using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality to mark a user for update in the StackPlan system.
    /// </summary>
    /// <remarks>
    /// This service encapsulates the logic for updating user records by executing
    /// a SQL script within a transaction and logging the operation. It ensures
    /// that the required dependencies are provided and validates input parameters.
    /// </remarks>
    public sealed class UserUpdateService : IUserUpdateService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserUpdateService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy to use for database operations.</param>
        /// <param name="logger">The logger for logging informational messages.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if any of the constructor parameters are null.
        /// </exception>
        public UserUpdateService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Marks the specified user for update in the database.
        /// </summary>
        /// <param name="login">The login identifier of the user to mark for update.</param>
        /// <exception cref="ArgumentException">
        /// Thrown if the <paramref name="login"/> is null, empty, or whitespace.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown if no user record was updated for the specified login.
        /// </exception>
        public void MarkUserForUpdate(string login) {
            if (string.IsNullOrWhiteSpace(login))
            {
                throw new ArgumentException("Login is required.", nameof(login));
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        UserSqlScripts.MarkUserForUpdate,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@login", SqlDbType.VarChar, login.Trim(), 100);
                        });

                    if (rows == 0)
                    {
                        throw new InvalidOperationException($"No user record was updated for login '{login}'.");
                    }
                });

            _logger.Info($"User '{login}' marked for update successfully.");
        }
    }
}
