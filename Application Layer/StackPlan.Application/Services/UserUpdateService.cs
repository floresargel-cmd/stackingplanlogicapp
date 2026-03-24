using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class UserUpdateService : IUserUpdateService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public UserUpdateService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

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
                });

            _logger.Info($"User '{login}' marked for update successfully.");
        }
    }
}
