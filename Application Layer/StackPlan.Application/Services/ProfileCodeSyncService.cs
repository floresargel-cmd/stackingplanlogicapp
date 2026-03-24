using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality to synchronize profile codes from the die source to the target system.
    /// </summary>
    /// <remarks>
    /// This service executes a SQL script within a transaction to update profile codes,
    /// and logs the operation result. It is intended for use within the application's
    /// data synchronization workflows.
    /// </remarks>
    public sealed class ProfileCodeSyncService : IProfileCodeSyncService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProfileCodeSyncService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string for the EDW database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for transactional operations.</param>
        /// <param name="logger">The logger instance for logging information and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if any constructor argument is <c>null</c>.
        /// </exception>
        public ProfileCodeSyncService(
            string edwConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Updates the profile codes in the target system by executing the relevant SQL script from the die source.
        /// </summary>
        /// <remarks>
        /// The update is performed within a transaction to ensure data consistency.
        /// Logs a success message upon completion.
        /// </remarks>
        public void UpdateProfileCodeFromDie() {
            _sqlExecutionStrategy.ExecuteInTransaction(
                _edwConnectionString,
                (connection, transaction) =>
                {
                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProfileSqlScripts.UpdateProfileCodeFromDie,
                        300);
                });

            _logger.Info("Profile code updated from die successfully.");
        }
    }
}
