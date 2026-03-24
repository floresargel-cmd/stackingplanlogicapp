using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;

namespace StackPlan.Application.Services
{
    public sealed class ProfileCodeSyncService : IProfileCodeSyncService
    {
        private readonly string _edwConnectionString;

        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        private readonly ILogger _logger;

        public ProfileCodeSyncService(
            string edwConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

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
