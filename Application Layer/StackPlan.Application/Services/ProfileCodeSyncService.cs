using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;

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
            ILogger logger)
        {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void UpdateProfileCodeFromDie()
        {
            _sqlExecutionStrategy.ExecuteInTransaction(
                _edwConnectionString,
                IsolationLevel.ReadCommitted,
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
