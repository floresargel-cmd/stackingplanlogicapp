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
    /// Provides services for updating profile code information in the database.
    /// This service handles die-related updates with transactional integrity.
    /// </summary>
    public sealed class ProfileCodeUpdateService : IProfileCodeUpdateService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProfileCodeUpdateService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string for the EDW (Enterprise Data Warehouse) database.</param>
        /// <param name="sqlExecutionStrategy">The strategy used to execute SQL commands and transactions.</param>
        /// <param name="logger">The logger instance for recording operational information.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="edwConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, or <paramref name="logger"/> is null.
        /// </exception>
        public ProfileCodeUpdateService(
            string edwConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Applies die updates to the database using the provided die values.
        /// Empty or whitespace die values are replaced with a sentinel value (-999999).
        /// The operation is executed within a database transaction with ReadCommitted isolation level.
        /// </summary>
        /// <param name="die1">The first die value to update. Can be null or whitespace.</param>
        /// <param name="die2">The second die value to update. Can be null or whitespace.</param>
        /// <remarks>
        /// If both <paramref name="die1"/> and <paramref name="die2"/> are null or whitespace, 
        /// the method will skip the update operation and log an informational message.
        /// Empty die values are automatically converted to "-999999" before database execution.
        /// The method logs the number of rows affected by the update operation.
        /// </remarks>
        public void ApplyDieUpdates(string die1, string die2) {
            if (string.IsNullOrWhiteSpace(die1) && string.IsNullOrWhiteSpace(die2))
            {
                _logger.Info("Skipped die updates because both die values are empty.");
                return;
            }

            string safeDie1 = string.IsNullOrWhiteSpace(die1) ? "-999999" : die1.Trim();
            string safeDie2 = string.IsNullOrWhiteSpace(die2) ? "-999999" : die2.Trim();

            _sqlExecutionStrategy.ExecuteInTransaction(
                _edwConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        ProfileCodeSqlScripts.ApplyDieUpdates,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@die1", SqlDbType.VarChar, safeDie1, 50);
                            SqlParameterMapper.Add(parameters, "@die2", SqlDbType.VarChar, safeDie2, 50);
                        });

                    _logger.Info($"ApplyDieUpdates completed. Rows affected: {rows}.");
                },
                DataIsolationLevel.ReadCommitted);
        }
    }
}
