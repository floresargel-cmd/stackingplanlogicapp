using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality for updating user records in the StackPlan system.
    /// </summary>
    public sealed class UserUpdateService : IUserUpdateService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserUpdateService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands.</param>
        /// <param name="logger">The logger for recording operation information.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, 
        /// <paramref name="sqlExecutionStrategy"/>, or <paramref name="logger"/> is null.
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
        /// Marks a user for update in the database by their login identifier.
        /// </summary>
        /// <param name="login">The login identifier of the user to mark for update.</param>
        /// <remarks>
        /// This method executes a database update operation within a transaction.
        /// The login value is trimmed before being passed to the database.
        /// </remarks>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="login"/> is null, empty, or contains only whitespace.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no user record is found or updated for the specified login.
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
