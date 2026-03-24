using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for applying updates to profile code die values in the database.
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
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for database operations.</param>
        /// <param name="logger">The logger instance for logging information and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if <paramref name="edwConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, or <paramref name="logger"/> is null.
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
        /// Applies updates to the die values in the profile code table.
        /// If both <paramref name="die1"/> and <paramref name="die2"/> are empty or whitespace, the update is skipped.
        /// </summary>
        /// <param name="die1">The first die value to update. If null or whitespace, a default value is used.</param>
        /// <param name="die2">The second die value to update. If null or whitespace, a default value is used.</param>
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
