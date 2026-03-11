using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using DataIsolationLevel = System.Data.IsolationLevel;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides services for updating user records in the StackPlan system.
    /// This service manages database operations related to marking users for updates
    /// with transactional integrity and comprehensive error handling.
    /// </summary>
    public sealed class UserUpdateService : IUserUpdateService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserUpdateService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for StackPlan database operations.</param>
        /// <param name="sqlExecutionStrategy">The strategy used to execute SQL commands with transaction support.</param>
        /// <param name="logger">The logger instance for recording service operations and diagnostics.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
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
        /// Marks a user record for update in the database based on the provided login identifier.
        /// The operation is executed within a database transaction using Read Committed isolation level
        /// to ensure data consistency.
        /// </summary>
        /// <param name="login">The login identifier of the user to mark for update. Leading and trailing whitespace will be trimmed.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="login"/> is null, empty, or contains only whitespace.</exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no user record is found or updated for the specified login, 
        /// indicating the user does not exist in the database.
        /// </exception>
        /// <remarks>
        /// This method executes a SQL command with a timeout of 120 seconds.
        /// The login parameter is limited to 100 characters and is automatically trimmed before processing.
        /// Upon successful completion, an informational log entry is recorded.
        /// </remarks>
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
                },
                DataIsolationLevel.ReadCommitted);

            _logger.Info($"User '{login}' marked for update successfully.");
        }
    }
}
