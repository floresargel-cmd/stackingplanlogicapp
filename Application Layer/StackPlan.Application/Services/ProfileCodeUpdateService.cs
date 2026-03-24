using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class ProfileCodeUpdateService : IProfileCodeUpdateService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public ProfileCodeUpdateService(
            string edwConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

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
