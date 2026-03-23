using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Infrasctructure.Data
{
    public sealed class SqlExecutionStrategy : ISqlExecutionStrategy
    {
        private const int DefaultMaxRetries = 3;
        private const int MaxDelayMilliseconds = 5000;

        private readonly ILogger _logger;
        private readonly int _maxRetries;

        public SqlExecutionStrategy(IDeadlockRetry deadlockRetry, ILogger logger) {
            _ = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry)); // kept for DI compatibility
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _maxRetries = GetMaxRetriesFromConfig();
        }

        public DataTable ExecuteDataTable(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text) {
            ValidateConnection(connection);
            ValidateSql(sql);

            return ExecuteWithRetry(
                () => SqlCommandHelper.ExecuteDataTable(
                    connection,
                    transaction,
                    sql,
                    commandTimeoutSeconds,
                    parameterize,
                    commandType),
                sql);
        }

        public T ExecuteScalar<T>(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameters = null,
            CommandType commandType = CommandType.Text) {
            ValidateConnection(connection);
            ValidateSql(sql);

            return ExecuteWithRetry(() =>
            {
                using (SqlCommand command = CreateCommand(connection, transaction, sql, commandTimeoutSeconds, parameters, commandType))
                {
                    object result = command.ExecuteScalar();

                    if (result == null || result == DBNull.Value)
                    {
                        return default;
                    }

                    Type targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
                    return (T)Convert.ChangeType(result, targetType);
                }
            }, sql);
        }

        public int ExecuteNonQuery(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameters = null,
            CommandType commandType = CommandType.Text) {
            ValidateConnection(connection);
            ValidateSql(sql);

            return transaction != null
                ? ExecuteNonQueryInternal(connection, transaction, sql, commandTimeoutSeconds, parameters, commandType)
                : ExecuteWithRetry(
                    () => ExecuteNonQueryInternal(connection, null, sql, commandTimeoutSeconds, parameters, commandType),
                    sql);
        }

        private int ExecuteNonQueryInternal(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameters,
            CommandType commandType) {
            using (SqlCommand command = CreateCommand(connection, transaction, sql, commandTimeoutSeconds, parameters, commandType))
            {
                return command.ExecuteNonQuery();
            }
        }

        public DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text) {
            ValidateConnectionString(connectionString);
            ValidateSql(sql);

            return ExecuteWithRetry(
                () => SqlCommandHelper.FillDataTable(
                    connectionString,
                    sql,
                    commandTimeoutSeconds,
                    parameterize,
                    commandType),
                sql);
        }

        public async Task<DataTable> FillDataTableAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default) {
            ValidateConnectionString(connectionString);
            ValidateSql(sql);

            return await ExecuteWithRetryAsync(
                () => SqlCommandHelper.FillDataTableAsync(
                    connectionString,
                    sql,
                    commandTimeoutSeconds,
                    parameterize,
                    commandType,
                    cancellationToken),
                cancellationToken,
                sql).ConfigureAwait(false);
        }

        public T ExecuteInTransaction<T>(
            string connectionString,
            Func<SqlConnection, SqlTransaction, T> action,
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted) {
            ValidateConnectionString(connectionString);

            return action == null
                ? throw new ArgumentNullException(nameof(action))
                : ExecuteWithRetry(() =>
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    return ExecuteInTransactionInternal(connection, action, isolationLevel);
                }
            });
        }

        public void ExecuteInTransaction(
            string connectionString,
            Action<SqlConnection, SqlTransaction> action,
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted) {
            ValidateConnectionString(connectionString);

            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            _ = ExecuteWithRetry(() =>
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    _ = ExecuteInTransactionInternal(
                        connection,
                        (conn, tx) =>
                        {
                            action(conn, tx);
                            return true;
                        },
                        isolationLevel);

                    return true;
                }
            });
        }

        public void ExecuteInTransaction(
            SqlConnection connection,
            Action<SqlConnection, SqlTransaction> action,
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted) {
            ValidateConnection(connection);

            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            _ = ExecuteWithRetry(() =>
            {
                _ = ExecuteInTransactionInternal(
                    connection,
                    (conn, tx) =>
                    {
                        action(conn, tx);
                        return true;
                    },
                    isolationLevel);

                return true;
            });
        }

        private T ExecuteInTransactionInternal<T>(
            SqlConnection connection,
            Func<SqlConnection, SqlTransaction, T> action,
            IsolationLevel isolationLevel) {
            using (SqlTransaction transaction = connection.BeginTransaction(isolationLevel))
            {
                try
                {
                    T result = action(connection, transaction);
                    transaction.Commit();
                    return result;
                }
                catch (Exception ex)
                {
                    _logger.Warn("Transaction execution failed. Attempting rollback.", ex);
                    TryRollback(transaction);

                    throw;
                }
            }
        }

        private T ExecuteWithRetry<T>(Func<T> action, string sqlScript = null) {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            int attempt = 0;

            while (true)
            {
                try
                {
                    attempt++;

                    if (attempt > 1)
                    {
                        _logger.Warn(
                            $"Retry attempt {attempt} of {_maxRetries} started." +
                            (!string.IsNullOrWhiteSpace(sqlScript)
                                ? $"{Environment.NewLine}SQL Script:{Environment.NewLine}{sqlScript}"
                                : string.Empty));
                    }

                    T result = action();

                    if (attempt > 1)
                    {
                        _logger.Info(
                            $"SQL operation succeeded on retry attempt {attempt} of {_maxRetries}." +
                            (!string.IsNullOrWhiteSpace(sqlScript)
                                ? $"{Environment.NewLine}SQL Script:{Environment.NewLine}{sqlScript}"
                                : string.Empty));
                    }

                    return result;
                }
                catch (Exception ex) when (IsRetryable(ex) && attempt < _maxRetries)
                {
                    int delayMilliseconds = GetRetryDelay(attempt);
                    string reason = GetRetryReason(ex);

                    _logger.Warn(
                        $"[{reason}] Operation failed on attempt {attempt} of {_maxRetries}. " +
                        $"Retrying after {delayMilliseconds} ms." +
                        (!string.IsNullOrWhiteSpace(sqlScript)
                            ? $"{Environment.NewLine}SQL Script:{Environment.NewLine}{sqlScript}"
                            : string.Empty));

                    Thread.Sleep(delayMilliseconds);
                }
                catch (Exception ex) when (IsRetryable(ex))
                {
                    string reason = GetRetryReason(ex);

                    _logger.Error(
                        $"[{reason}] Operation failed on final attempt {attempt} of {_maxRetries}." +
                        (!string.IsNullOrWhiteSpace(sqlScript)
                            ? $"{Environment.NewLine}SQL Script:{Environment.NewLine}{sqlScript}"
                            : string.Empty),
                        ex);

                    throw;
                }
            }
        }

        private async Task<T> ExecuteWithRetryAsync<T>(
            Func<Task<T>> action,
            CancellationToken cancellationToken,
            string sqlScript = null) {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            int attempt = 0;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    attempt++;

                    if (attempt > 1)
                    {
                        _logger.Warn(
                            $"Async retry attempt {attempt} of {_maxRetries} started." +
                            (!string.IsNullOrWhiteSpace(sqlScript)
                                ? $"{Environment.NewLine}SQL Script:{Environment.NewLine}{sqlScript}"
                                : string.Empty));
                    }

                    T result = await action().ConfigureAwait(false);

                    if (attempt > 1)
                    {
                        _logger.Info(
                            $"Async SQL operation succeeded on retry attempt {attempt} of {_maxRetries}." +
                            (!string.IsNullOrWhiteSpace(sqlScript)
                                ? $"{Environment.NewLine}SQL Script:{Environment.NewLine}{sqlScript}"
                                : string.Empty));
                    }

                    return result;
                }
                catch (Exception ex) when (IsRetryable(ex) && attempt < _maxRetries)
                {
                    int delayMilliseconds = GetRetryDelay(attempt);
                    string reason = GetRetryReason(ex);

                    _logger.Warn(
                        $"[{reason}] Async operation failed on attempt {attempt} of {_maxRetries}. " +
                        $"Retrying after {delayMilliseconds} ms." +
                        (!string.IsNullOrWhiteSpace(sqlScript)
                            ? $"{Environment.NewLine}SQL Script:{Environment.NewLine}{sqlScript}"
                            : string.Empty));

                    await Task.Delay(delayMilliseconds, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (IsRetryable(ex))
                {
                    string reason = GetRetryReason(ex);

                    _logger.Error(
                        $"[{reason}] Async operation failed on final attempt {attempt} of {_maxRetries}." +
                        (!string.IsNullOrWhiteSpace(sqlScript)
                            ? $"{Environment.NewLine}SQL Script:{Environment.NewLine}{sqlScript}"
                            : string.Empty),
                        ex);

                    throw;
                }
            }
        }

        private static bool IsRetryable(Exception ex) {
            return IsDeadlock(ex) || IsSqlTimeout(ex) || IsConnectionTimeout(ex);
        }

        private static string GetRetryReason(Exception ex) {
            return IsDeadlock(ex)
                ? "DEADLOCK"
                : IsSqlTimeout(ex) ? "SQL TIMEOUT" : IsConnectionTimeout(ex) ? "CONNECTION TIMEOUT" : "RETRYABLE ERROR";
        }

        private static bool IsDeadlock(Exception ex) {
            return ex is SqlException sqlEx && sqlEx.Number == 1205;
        }

        private static bool IsSqlTimeout(Exception ex) {
            return ex is SqlException sqlEx && sqlEx.Number == -2;
        }

        private static bool IsConnectionTimeout(Exception ex) {
            if (ex is InvalidOperationException invalidOpEx &&
                !string.IsNullOrWhiteSpace(invalidOpEx.Message) &&
                invalidOpEx.Message.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (ex is SqlException sqlEx)
            {
                string message = sqlEx.Message ?? string.Empty;

                return message.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0 &&
                       message.IndexOf("connection", StringComparison.OrdinalIgnoreCase) >= 0;
            }

            return false;
        }

        private SqlCommand CreateCommand(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameters,
            CommandType commandType) {
            SqlCommand command = new SqlCommand(sql, connection, transaction)
            {
                CommandType = commandType,
                CommandTimeout = commandTimeoutSeconds
            };

            parameters?.Invoke(command.Parameters);
            return command;
        }

        private void TryRollback(SqlTransaction transaction) {
            if (transaction == null)
            {
                return;
            }

            try
            {
                transaction.Rollback();
            }
            catch (InvalidOperationException ex)
            {
                _logger.Warn("Rollback skipped because transaction is already completed. " + ex.Message);
            }
            catch (Exception ex)
            {
                _logger.Error("Transaction rollback failed.", ex);
            }
        }

        private static int GetRetryDelay(int attempt) {
            return Math.Min(1000 * attempt, MaxDelayMilliseconds);
        }

        private static void ValidateConnection(SqlConnection connection) {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }
        }

        private static void ValidateConnectionString(string connectionString) {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }
        }

        private static void ValidateSql(string sql) {
            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new ArgumentException("SQL is required.", nameof(sql));
            }
        }

        private static int GetMaxRetriesFromConfig() {
            string rawValue = ConfigurationManager.AppSettings["SqlRetryMaxRetries"];
            return int.TryParse(rawValue, out int parsedValue) && parsedValue > 0
                ? parsedValue
                : DefaultMaxRetries;
        }
    }
}