using StackPlan.Application.Abstraction;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Transactions;
using SqlIsolationLevel = System.Data.IsolationLevel;

namespace StackPlan.Infrasctructure.Data
{
    public sealed class SqlExecutionStrategy : ISqlExecutionStrategy
    {
        private readonly IDeadlockRetry _deadlockRetry;
        private readonly ILogger _logger;

        public SqlExecutionStrategy(IDeadlockRetry deadlockRetry, ILogger logger)
        {
            _deadlockRetry = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public int ExecuteNonQuery(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text)
        {
            return _deadlockRetry.Execute(() =>
                SqlCommandHelper.ExecuteNonQuery(connection, transaction, sql, commandTimeoutSeconds, parameterize, commandType));
        }

        public T ExecuteScalar<T>(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text)
        {
            return _deadlockRetry.Execute(() =>
                SqlCommandHelper.ExecuteScalar<T>(connection, transaction, sql, commandTimeoutSeconds, parameterize, commandType));
        }

        public DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text)
        {
            return _deadlockRetry.Execute(() =>
                SqlCommandHelper.FillDataTable(connectionString, sql, commandTimeoutSeconds, parameterize, commandType));
        }

        public void ExecuteInTransaction(
            string connectionString,
            SqlIsolationLevel isolationLevel,
            Action<SqlConnection, SqlTransaction> action)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            _deadlockRetry.Execute(() =>
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    using (SqlTransaction transaction = connection.BeginTransaction(isolationLevel))
                    {
                        try
                        {
                            action(connection, transaction);
                            transaction.Commit();
                        }
                        catch (Exception ex)
                        {
                            try
                            {
                                transaction.Rollback();
                            }
                            catch (Exception rollbackEx)
                            {
                                _logger.Error("Rollback failed.", rollbackEx);
                            }

                            _logger.Error("Transaction failed.", ex);
                            throw;
                        }
                    }
                }
            });
        }

        public void ExecuteInTransactionScope(
            TransactionScopeOption scopeOption,
            System.Transactions.IsolationLevel isolationLevel,
            TimeSpan timeout,
            Action action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            _deadlockRetry.Execute(() =>
            {
                TransactionOptions options = new TransactionOptions
                {
                    IsolationLevel = isolationLevel,
                    Timeout = timeout
                };

                using (TransactionScope scope = new TransactionScope(
                    scopeOption,
                    options,
                    TransactionScopeAsyncFlowOption.Enabled))
                {
                    action();
                    scope.Complete();
                }
            });
        }

    }
}
