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
    /// Provides a robust SQL execution strategy with built-in deadlock retry logic for executing commands and queries
    /// against SQL Server. Supports both synchronous and asynchronous operations, as well as transactional execution.
    /// </summary>
    /// <remarks>
    /// This class is designed for use in .NET Framework 4.7.2 applications and is compatible with dependency injection.
    /// It handles deadlocks (SQL error 1205) by retrying failed operations up to a configurable maximum number of attempts,
    /// with exponential backoff delays. Logging is performed for each attempt and on errors.
    /// </remarks>
    public sealed class SqlExecutionStrategy : ISqlExecutionStrategy
    {
        private const int DefaultMaxRetries = 3;
        private const int MaxDelayMilliseconds = 5000;

        private readonly ILogger _logger;
        private readonly int _maxRetries;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlExecutionStrategy"/> class.
        /// </summary>
        /// <param name="deadlockRetry">Unused, kept for DI compatibility.</param>
        /// <param name="logger">Logger for error and warning messages.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="deadlockRetry"/> or <paramref name="logger"/> is null.</exception>
        public SqlExecutionStrategy(IDeadlockRetry deadlockRetry, ILogger logger) {
            _ = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry)); // kept for DI compatibility
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _maxRetries = GetMaxRetriesFromConfig();
        }

        /// <summary>
        /// Executes a SQL query and returns the results as a <see cref="DataTable"/>.
        /// Retries on deadlock errors.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">Optional SQL transaction.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameterize">Optional parameterization delegate.</param>
        /// <param name="commandType">Type of SQL command (Text or StoredProcedure).</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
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
                    commandType));
        }

        /// <summary>
        /// Executes a SQL scalar query and returns the result as type <typeparamref name="T"/>.
        /// Retries on deadlock errors.
        /// </summary>
        /// <typeparam name="T">The expected return type.</typeparam>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">Optional SQL transaction.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameters">Optional parameterization delegate.</param>
        /// <param name="commandType">Type of SQL command (Text or StoredProcedure).</param>
        /// <returns>The scalar result converted to <typeparamref name="T"/>.</returns>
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
            });
        }

        /// <summary>
        /// Executes a SQL non-query command (such as INSERT, UPDATE, DELETE).
        /// Retries on deadlock errors if not inside a transaction.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">Optional SQL transaction.</param>
        /// <param name="sql">The SQL command to execute.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameters">Optional parameterization delegate.</param>
        /// <param name="commandType">Type of SQL command (Text or StoredProcedure).</param>
        /// <returns>The number of rows affected.</returns>
        public int ExecuteNonQuery(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameters = null,
            CommandType commandType = CommandType.Text) {
            ValidateConnection(connection);
            ValidateSql(sql);

            // If already inside a transaction, retrying only the command may be unsafe.
            // Retry should generally happen at the transaction boundary.
            return transaction != null
                ? ExecuteNonQueryInternal(connection, transaction, sql, commandTimeoutSeconds, parameters, commandType)
                : ExecuteWithDeadlockRetry(() =>
                ExecuteNonQueryInternal(connection, null, sql, commandTimeoutSeconds, parameters, commandType));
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
        /// Executes a SQL query using a connection string and returns the results as a <see cref="DataTable"/>.
        /// Retries on deadlock errors.
        /// </summary>
        /// <param name="connectionString">The connection string to use.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameterize">Optional parameterization delegate.</param>
        /// <param name="commandType">Type of SQL command (Text or StoredProcedure).</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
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
                    commandType));
        }

        /// <summary>
        /// Asynchronously executes a SQL query using a connection string and returns the results as a <see cref="DataTable"/>.
        /// Retries on deadlock errors.
        /// </summary>
        /// <param name="connectionString">The connection string to use.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameterize">Optional parameterization delegate.</param>
        /// <param name="commandType">Type of SQL command (Text or StoredProcedure).</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A task representing the asynchronous operation, with a <see cref="DataTable"/> result.</returns>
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
        /// Executes a function within a SQL transaction, with deadlock retry logic.
        /// </summary>
        /// <typeparam name="T">The return type of the function.</typeparam>
        /// <param name="connectionString">The connection string to use.</param>
        /// <param name="action">The function to execute within the transaction.</param>
        /// <param name="isolationLevel">The transaction isolation level.</param>
        /// <returns>The result of the function.</returns>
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
        /// Executes an action within a SQL transaction, with deadlock retry logic.
        /// </summary>
        /// <param name="connectionString">The connection string to use.</param>
        /// <param name="action">The action to execute within the transaction.</param>
        /// <param name="isolationLevel">The transaction isolation level.</param>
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
        /// Executes an action within a SQL transaction using an existing connection, with deadlock retry logic.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="action">The action to execute within the transaction.</param>
        /// <param name="isolationLevel">The transaction isolation level.</param>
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

        private T ExecuteWithDeadlockRetry<T>(Func<T> action) {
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
                    _logger.Warn($"Executing SQL operation. Attempt {attempt} of {_maxRetries}.");
                    return action();
                }
                catch (SqlException ex) when (IsDeadlock(ex) && attempt < _maxRetries)
                {
                    int delayMilliseconds = GetRetryDelay(attempt);
                    _logger.Error(
                        $"Deadlock detected. Retrying SQL operation. Attempt {attempt} of {_maxRetries}. Waiting {delayMilliseconds} ms.",
                        ex);

                    Thread.Sleep(delayMilliseconds);
                }
            }
        }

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

        private static bool IsDeadlock(SqlException ex) {
            return ex?.Number == 1205;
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
            string rawValue = ConfigurationManager.AppSettings["SqlDeadlockMaxRetries"];

            return int.TryParse(rawValue, out int parsedValue) && parsedValue > 0 ? parsedValue : DefaultMaxRetries;
        }


    }
}