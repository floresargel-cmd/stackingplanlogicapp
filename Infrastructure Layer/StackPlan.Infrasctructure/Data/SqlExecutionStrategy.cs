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
    /// <summary>
    /// Provides a robust SQL execution strategy with built-in deadlock retry logic.
    /// Handles execution of SQL commands, queries, and transactions, supporting both synchronous and asynchronous operations.
    /// </summary>
    public sealed class SqlExecutionStrategy : ISqlExecutionStrategy
    {
        private const int DefaultMaxRetries = 3;
        private const int MaxDelayMilliseconds = 5000;

        private readonly ILogger _logger;
        private readonly int _maxRetries;

        /// <summary>
        /// Initializes a new instance of <see cref="SqlExecutionStrategy"/>.
        /// </summary>
        /// <param name="deadlockRetry">Dependency for deadlock retry logic (kept for DI compatibility).</param>
        /// <param name="logger">Logger for error and informational messages.</param>
        public SqlExecutionStrategy(IDeadlockRetry deadlockRetry, ILogger logger) {
            _ = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry)); // kept for DI compatibility
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _maxRetries = GetMaxRetriesFromConfig();
        }

        /// <summary>
        /// Executes a SQL query and returns the result as a <see cref="DataTable"/>.
        /// Retries on deadlock errors.
        /// </summary>
        /// <param name="connection">SQL connection.</param>
        /// <param name="transaction">Optional SQL transaction.</param>
        /// <param name="sql">SQL query string.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameterize">Optional parameterization action.</param>
        /// <param name="commandType">Type of SQL command.</param>
        /// <returns>Resulting <see cref="DataTable"/>.</returns>
        public DataTable ExecuteDataTable(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text) {
            ValidateConnection(connection);
            ValidateSql(sql);

            return ExecuteWithDeadlockRetry(() =>
                SqlCommandHelper.ExecuteDataTable(
                    connection,
                    transaction,
                    sql,
                    commandTimeoutSeconds,
                    parameterize,
                    commandType), sql);
        }

        /// <summary>
        /// Executes a SQL scalar query and returns the result as type <typeparamref name="T"/>.
        /// Retries on deadlock errors.
        /// </summary>
        /// <typeparam name="T">Type of the scalar result.</typeparam>
        /// <param name="connection">SQL connection.</param>
        /// <param name="transaction">Optional SQL transaction.</param>
        /// <param name="sql">SQL query string.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameters">Optional parameterization action.</param>
        /// <param name="commandType">Type of SQL command.</param>
        /// <returns>Scalar result of type <typeparamref name="T"/>.</returns>
        public T ExecuteScalar<T>(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameters = null,
            CommandType commandType = CommandType.Text) {
            ValidateConnection(connection);
            ValidateSql(sql);

            return ExecuteWithDeadlockRetry(() =>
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

        /// <summary>
        /// Executes a SQL non-query command and returns the number of affected rows.
        /// Retries on deadlock errors if not in a transaction.
        /// </summary>
        /// <param name="connection">SQL connection.</param>
        /// <param name="transaction">Optional SQL transaction.</param>
        /// <param name="sql">SQL command string.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameters">Optional parameterization action.</param>
        /// <param name="commandType">Type of SQL command.</param>
        /// <returns>Number of affected rows.</returns>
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
                : ExecuteWithDeadlockRetry(() =>
                ExecuteNonQueryInternal(connection, null, sql, commandTimeoutSeconds, parameters, commandType), sql);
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

        /// <summary>
        /// Executes a SQL query using a connection string and returns the result as a <see cref="DataTable"/>.
        /// Retries on deadlock errors.
        /// </summary>
        /// <param name="connectionString">SQL connection string.</param>
        /// <param name="sql">SQL query string.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameterize">Optional parameterization action.</param>
        /// <param name="commandType">Type of SQL command.</param>
        /// <returns>Resulting <see cref="DataTable"/>.</returns>
        public DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text) {
            ValidateConnectionString(connectionString);
            ValidateSql(sql);

            return ExecuteWithDeadlockRetry(() =>
                SqlCommandHelper.FillDataTable(
                    connectionString,
                    sql,
                    commandTimeoutSeconds,
                    parameterize,
                    commandType), sql);
        }

        /// <summary>
        /// Asynchronously executes a SQL query using a connection string and returns the result as a <see cref="DataTable"/>.
        /// Retries on deadlock errors.
        /// </summary>
        /// <param name="connectionString">SQL connection string.</param>
        /// <param name="sql">SQL query string.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameterize">Optional parameterization action.</param>
        /// <param name="commandType">Type of SQL command.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Resulting <see cref="DataTable"/>.</returns>
        public async Task<DataTable> FillDataTableAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default) {
            ValidateConnectionString(connectionString);
            ValidateSql(sql);

            return await ExecuteWithDeadlockRetryAsync(
                () => SqlCommandHelper.FillDataTableAsync(
                    connectionString,
                    sql,
                    commandTimeoutSeconds,
                    parameterize,
                    commandType,
                    cancellationToken),
                cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Executes a function within a SQL transaction using a connection string.
        /// Retries on deadlock errors.
        /// </summary>
        /// <typeparam name="T">Return type of the function.</typeparam>
        /// <param name="connectionString">SQL connection string.</param>
        /// <param name="action">Function to execute within the transaction.</param>
        /// <param name="isolationLevel">Transaction isolation level.</param>
        /// <returns>Result of the function.</returns>
        public T ExecuteInTransaction<T>(
            string connectionString,
            Func<SqlConnection, SqlTransaction, T> action,
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted) {
            ValidateConnectionString(connectionString);

            return action == null
                ? throw new ArgumentNullException(nameof(action))
                : ExecuteWithDeadlockRetry(() =>
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    return ExecuteInTransactionInternal(connection, action, isolationLevel);
                }
            });
        }

        /// <summary>
        /// Executes an action within a SQL transaction using a connection string.
        /// Retries on deadlock errors.
        /// </summary>
        /// <param name="connectionString">SQL connection string.</param>
        /// <param name="action">Action to execute within the transaction.</param>
        /// <param name="isolationLevel">Transaction isolation level.</param>
        public void ExecuteInTransaction(
            string connectionString,
            Action<SqlConnection, SqlTransaction> action,
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted) {
            ValidateConnectionString(connectionString);

            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            _ = ExecuteWithDeadlockRetry(() =>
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

        /// <summary>
        /// Executes an action within a SQL transaction using an existing connection.
        /// Retries on deadlock errors.
        /// </summary>
        /// <param name="connection">SQL connection.</param>
        /// <param name="action">Action to execute within the transaction.</param>
        /// <param name="isolationLevel">Transaction isolation level.</param>
        public void ExecuteInTransaction(
            SqlConnection connection,
            Action<SqlConnection, SqlTransaction> action,
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted) {
            ValidateConnection(connection);

            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            _ = ExecuteWithDeadlockRetry(() =>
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

        /// <summary>
        /// Internal method to execute a function within a transaction and handle commit/rollback.
        /// </summary>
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
                    TryRollback(transaction);
                    _logger.Error("Transaction execution failed.", ex);
                    throw;
                }
            }
        }

        /// <summary>
        /// Executes an action with deadlock retry logic.
        /// </summary>
        private T ExecuteWithDeadlockRetry<T>(Func<T> action, string sqlScript = null) {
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
                catch (SqlException ex) when (IsDeadlock(ex) && attempt < _maxRetries)
                {
                    int delayMilliseconds = GetRetryDelay(attempt);

                    _logger.Error(
                        $"Deadlock detected. Retrying SQL operation. Attempt {attempt} of {_maxRetries}. Waiting {delayMilliseconds} ms." +
                        (!string.IsNullOrWhiteSpace(sqlScript)
                            ? $"{Environment.NewLine}SQL Script causing deadlock:{Environment.NewLine}{sqlScript}"
                            : string.Empty),
                        ex);

                    Thread.Sleep(delayMilliseconds);
                }
                catch (SqlException ex) when (IsDeadlock(ex))
                {
                    _logger.Error(
                        $"Deadlock detected. Final attempt {attempt} of {_maxRetries} failed." +
                        (!string.IsNullOrWhiteSpace(sqlScript)
                            ? $"{Environment.NewLine}SQL Script causing deadlock:{Environment.NewLine}{sqlScript}"
                            : string.Empty),
                        ex);

                    throw;
                }
            }
        }

        /// <summary>
        /// Asynchronously executes an action with deadlock retry logic.
        /// </summary>
        private async Task<T> ExecuteWithDeadlockRetryAsync<T>(
            Func<Task<T>> action,
            CancellationToken cancellationToken) {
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
                    _logger.Warn($"Executing async SQL operation. Attempt {attempt} of {_maxRetries}.");
                    return await action().ConfigureAwait(false);
                }
                catch (SqlException ex) when (IsDeadlock(ex) && attempt < _maxRetries)
                {
                    int delayMilliseconds = GetRetryDelay(attempt);
                    _logger.Error(
                        $"Deadlock detected in async SQL operation. Retrying attempt {attempt} of {_maxRetries}. Waiting {delayMilliseconds} ms.",
                        ex);

                    await Task.Delay(delayMilliseconds, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// Creates a SQL command with parameters and command type.
        /// </summary>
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

        /// <summary>
        /// Attempts to rollback a transaction, logging any errors.
        /// </summary>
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

        /// <summary>
        /// Determines if a SQL exception is a deadlock.
        /// </summary>
        private static bool IsDeadlock(SqlException ex) {
            return ex?.Number == 1205;
        }

        /// <summary>
        /// Calculates retry delay based on attempt number.
        /// </summary>
        private static int GetRetryDelay(int attempt) {
            return Math.Min(1000 * attempt, MaxDelayMilliseconds);
        }

        /// <summary>
        /// Validates that a SQL connection is not null.
        /// </summary>
        private static void ValidateConnection(SqlConnection connection) {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }
        }

        /// <summary>
        /// Validates that a connection string is not null or empty.
        /// </summary>
        private static void ValidateConnectionString(string connectionString) {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }
        }

        /// <summary>
        /// Validates that a SQL string is not null or empty.
        /// </summary>
        private static void ValidateSql(string sql) {
            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new ArgumentException("SQL is required.", nameof(sql));
            }
        }

        /// <summary>
        /// Retrieves the maximum number of deadlock retries from configuration.
        /// </summary>
        private static int GetMaxRetriesFromConfig() {
            string rawValue = ConfigurationManager.AppSettings["SqlDeadlockMaxRetries"];

            return int.TryParse(rawValue, out int parsedValue) && parsedValue > 0 ? parsedValue : DefaultMaxRetries;
        }


    }
}