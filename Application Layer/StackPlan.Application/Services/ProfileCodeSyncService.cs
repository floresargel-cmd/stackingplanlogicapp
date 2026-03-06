using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides services for synchronizing profile codes from die data in the Enterprise Data Warehouse (EDW).
    /// This service executes SQL operations within transactions to ensure data consistency.
    /// </summary>
    public sealed class ProfileCodeSyncService : IProfileCodeSyncService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProfileCodeSyncService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string to the Enterprise Data Warehouse (EDW) database.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands with transaction support.</param>
        /// <param name="logger">The logger instance for recording operational information and errors.</param>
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
        /// Updates profile codes based on die data by executing a SQL script within a database transaction.
        /// The operation uses a 300-second command timeout and Read Committed isolation level.
        /// </summary>
        /// <remarks>
        /// This method executes the SQL script defined in <see cref="ProfileSqlScripts.UpdateProfileCodeFromDie"/>
        /// within a transaction to ensure atomicity. Upon successful completion, an informational log entry is recorded.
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
                }, IsolationLevel.ReadCommitted);

            _logger.Info("Profile code updated from die successfully.");
        }
    }
}
