using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for updating profile codes in the EDW database.
    /// </summary>
    public sealed class ProfileCodeUpdateService : IProfileCodeUpdateService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProfileCodeUpdateService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string for the EDW database.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and managing transactions.</param>
        /// <param name="logger">The logger for recording operation information and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="edwConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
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
        /// Applies die updates to the profile codes in the database within a transaction.
        /// If both die values are empty or whitespace, the operation is skipped.
        /// Empty die values are replaced with "-999999" as a sentinel value.
        /// </summary>
        /// <param name="die1">The first die value to update. Will be trimmed and replaced with "-999999" if empty.</param>
        /// <param name="die2">The second die value to update. Will be trimmed and replaced with "-999999" if empty.</param>
        /// <remarks>
        /// This method executes the die updates within a database transaction with a timeout of 120 seconds.
        /// The number of affected rows is logged upon completion.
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
                });
        }
    }
}
