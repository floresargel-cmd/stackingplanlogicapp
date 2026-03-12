using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides synchronization services for updating profile codes from die information.
    /// </summary>
    /// <remarks>
    /// This service executes database operations within transactions to ensure data consistency
    /// when synchronizing profile codes from die records.
    /// </remarks>
    public sealed class ProfileCodeSyncService : IProfileCodeSyncService
    {
        /// <summary>
        /// The connection string for the Enterprise Data Warehouse (EDW) database.
        /// </summary>
        private readonly string _edwConnectionString;

        /// <summary>
        /// The strategy used for executing SQL commands and managing transactions.
        /// </summary>
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// The logger instance for recording operational information and errors.
        /// </summary>
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProfileCodeSyncService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string for the EDW database.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL operations.</param>
        /// <param name="logger">The logger for recording service activities.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="edwConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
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
        /// Updates profile codes by synchronizing them from die information in the database.
        /// </summary>
        /// <remarks>
        /// This operation executes within a database transaction with a timeout of 300 seconds
        /// to ensure data consistency. Upon successful completion, an informational log entry is created.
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
