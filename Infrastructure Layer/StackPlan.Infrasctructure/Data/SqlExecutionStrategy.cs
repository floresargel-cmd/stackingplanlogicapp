using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides a resilient SQL command execution strategy with built-in deadlock retry logic and transaction management.
    /// Implements <see cref="ISqlExecutionStrategy"/> to execute queries, scalar commands, non-query statements,
    /// and transactional operations against a SQL Server database. All operations are protected against
    /// SQL Server deadlocks (error 1205) via configurable retry policies with exponential back-off.
    /// </summary>
    public sealed class SqlExecutionStrategy : ISqlExecutionStrategy
    {
        private readonly IDeadlockRetry _deadlockRetry;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlExecutionStrategy"/> class.
        /// </summary>
        /// <param name="deadlockRetry">The deadlock retry handler used to wrap operations with retry logic.</param>
        /// <param name="logger">The logger used to record errors, warnings, and retry information.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="deadlockRetry"/> or <paramref name="logger"/> is <c>null</c>.
        /// </exception>
        public SqlExecutionStrategy(IDeadlockRetry deadlockRetry, ILogger logger) {
            _deadlockRetry = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Executes a SQL command and returns the results as a <see cref="DataTable"/>.
        /// The operation is wrapped in deadlock retry logic via <see cref="IDeadlockRetry"/>.
        /// </summary>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to execute the command within, or <c>null</c> for no transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        public DataTable ExecuteDataTable(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text) {
            return _deadlockRetry.Execute(() =>
                SqlCommandHelper.ExecuteDataTable(
                    connection,
                    transaction,
                    sql,
                    commandTimeoutSeconds,
                    parameterize,
                    commandType));
        }

        /// <summary>
        /// Executes a SQL command and returns a single scalar value of type <typeparamref name="T"/>.
        /// Returns <c>default</c> if the result is <c>null</c> or <see cref="DBNull.Value"/>.
        /// The operation is protected by internal deadlock retry logic with up to 3 attempts.
        /// </summary>
        /// <typeparam name="T">The type of the scalar value to return.</typeparam>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to execute the command within, or <c>null</c> for no transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>The scalar value of type <typeparamref name="T"/> returned by the query, or <c>default</c> if the result is <c>null</c> or <see cref="DBNull"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is <c>null</c>, empty, or whitespace.</exception>
        public T ExecuteScalar<T>(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameters = null,
            CommandType commandType = CommandType.Text) {
            return connection == null
                ? throw new ArgumentNullException(nameof(connection))
                : string.IsNullOrWhiteSpace(sql)
                ? throw new ArgumentException("SQL is required.", nameof(sql))
                : ExecuteWithDeadlockRetry(() =>
            {
                using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                {
                    command.CommandTimeout = commandTimeoutSeconds;
                    command.CommandType = commandType;

                    parameters?.Invoke(command.Parameters);

                    object result = command.ExecuteScalar();

                    return result == null || result == DBNull.Value
                        ? default
                        : (T)Convert.ChangeType(result, typeof(T));
                }
            });
        }

        /// <summary>
        /// Executes a SQL command that does not return results (INSERT, UPDATE, DELETE, etc.).
        /// When a <paramref name="transaction"/> is provided, the command executes directly without deadlock retry;
        /// otherwise, the operation is wrapped in deadlock retry logic.
        /// </summary>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to execute the command within, or <c>null</c> for no transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>The number of rows affected by the command.</returns>
        public int ExecuteNonQuery(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameters = null,
            CommandType commandType = CommandType.Text) {
            return transaction != null
                ? ExecuteNonQueryInternal(connection, transaction, sql, commandTimeoutSeconds, parameters, commandType)
                : ExecuteWithDeadlockRetry(() =>
                ExecuteNonQueryInternal(connection, null, sql, commandTimeoutSeconds, parameters, commandType));
        }

        /// <summary>
        /// Internal implementation that creates and executes a <see cref="SqlCommand"/> for non-query operations.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">The SQL transaction, or <c>null</c>.</param>
        /// <param name="sql">The SQL command text.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command.</param>
        /// <returns>The number of rows affected.</returns>
        private int ExecuteNonQueryInternal(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameters,
            CommandType commandType) {
            using (SqlCommand cmd = new SqlCommand(sql, connection, transaction))
            {
                cmd.CommandType = commandType;
                cmd.CommandTimeout = commandTimeoutSeconds;
                parameters?.Invoke(cmd.Parameters);
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Executes a SQL query and fills a <see cref="DataTable"/> with the results using a connection string.
        /// The operation is wrapped in deadlock retry logic via <see cref="IDeadlockRetry"/>.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        public DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text) {
            return _deadlockRetry.Execute(() =>
                SqlCommandHelper.FillDataTable(
                    connectionString,
                    sql,
                    commandTimeoutSeconds,
                    parameterize,
                    commandType));
        }

        /// <summary>
        /// Asynchronously executes a SQL query and fills a <see cref="DataTable"/> with the results using a connection string.
        /// The operation is protected by async deadlock retry logic with up to 3 attempts.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to <see cref="CommandType.Text"/>.</param>
        /// <param name="cancellationToken">Token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation, containing a <see cref="DataTable"/> with the query results.</returns>
        public async Task<DataTable> FillDataTableAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default) {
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
        /// Executes a function within a SQL transaction and returns a result.
        /// The transaction is automatically committed on success or rolled back on failure.
        /// The entire operation is wrapped in deadlock retry logic via <see cref="IDeadlockRetry"/>.
        /// </summary>
        /// <typeparam name="T">The type of the result returned by the function.</typeparam>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="action">The function to execute within the transaction context.</param>
        /// <param name="isolationLevel">The isolation level for the transaction. Defaults to <see cref="IsolationLevel.ReadCommitted"/>.</param>
        /// <returns>The result of type <typeparamref name="T"/> returned by the function.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is <c>null</c>, empty, or whitespace.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is <c>null</c>.</exception>
        public T ExecuteInTransaction<T>(
            string connectionString,
            Func<SqlConnection, SqlTransaction, T> action,
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted) {
            return string.IsNullOrWhiteSpace(connectionString)
                ? throw new ArgumentException("Connection string is required.", nameof(connectionString))
                : action == null
                ? throw new ArgumentNullException(nameof(action))
                : _deadlockRetry.Execute(() =>
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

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
            });
        }

        /// <summary>
        /// Executes an action within a SQL transaction. The transaction is automatically committed on success or rolled back on failure.
        /// The entire operation is wrapped in internal deadlock retry logic with up to 3 attempts.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="action">The action to execute within the transaction context.</param>
        /// <param name="isolationLevel">The isolation level for the transaction. Defaults to <see cref="IsolationLevel.ReadCommitted"/>.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is <c>null</c>, empty, or whitespace.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is <c>null</c>.</exception>
        public void ExecuteInTransaction(
            string connectionString,
            Action<SqlConnection, SqlTransaction> action,
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted) {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            _ = ExecuteWithDeadlockRetry(() =>
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    using (SqlTransaction tx = conn.BeginTransaction(isolationLevel))
                    {
                        try
                        {
                            action(conn, tx);
                            tx.Commit();
                            return true;
                        }
                        catch (Exception ex)
                        {
                            TryRollback(tx);
                            _logger.Error("Transaction execution failed.", ex);
                            throw;
                        }
                    }
                }
            });
        }

        /// <summary>
        /// Executes the specified action with automatic retry on SQL Server deadlock errors (error number 1205).
        /// Uses a linear back-off delay between retries, capped at 5000 ms.
        /// </summary>
        /// <typeparam name="T">The return type of the action.</typeparam>
        /// <param name="action">The action to execute.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 3.</param>
        /// <returns>The result of the action.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxRetries"/> is less than 1.</exception>
        /// <exception cref="SqlException">Re-thrown when the maximum retry count is exceeded.</exception>
        private T ExecuteWithDeadlockRetry<T>(Func<T> action, int maxRetries = 3) {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (maxRetries < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRetries));
            }

            int attempt = 0;

            while (true)
            {
                try
                {
                    attempt++;
                    return action();
                }
                catch (SqlException ex) when (ex.Number == 1205 && attempt < maxRetries)
                {
                    int delayMilliseconds = Math.Min(1000 * attempt, 5000);
                    _logger.Error(
                        $"Deadlock detected in SQL execution. Retry attempt {attempt} after {delayMilliseconds} ms.",
                        ex);

                    Thread.Sleep(delayMilliseconds);
                }
            }
        }

        /// <summary>
        /// Asynchronously executes the specified action with automatic retry on SQL Server deadlock errors (error number 1205).
        /// Uses a linear back-off delay between retries, capped at 5000 ms. Supports cancellation via <paramref name="cancellationToken"/>.
        /// </summary>
        /// <typeparam name="T">The return type of the asynchronous action.</typeparam>
        /// <param name="action">The asynchronous action to execute.</param>
        /// <param name="cancellationToken">Token to monitor for cancellation requests. Checked before each attempt.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 3.</param>
        /// <returns>A task representing the asynchronous operation, containing the result of the action.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxRetries"/> is less than 1.</exception>
        /// <exception cref="OperationCanceledException">Thrown when cancellation is requested.</exception>
        /// <exception cref="SqlException">Re-thrown when the maximum retry count is exceeded.</exception>
        private async Task<T> ExecuteWithDeadlockRetryAsync<T>(
            Func<Task<T>> action,
            CancellationToken cancellationToken,
            int maxRetries = 3) {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (maxRetries < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRetries));
            }

            int attempt = 0;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    attempt++;
                    return await action().ConfigureAwait(false);
                }
                catch (SqlException ex) when (ex.Number == 1205 && attempt < maxRetries)
                {
                    int delayMilliseconds = Math.Min(1000 * attempt, 5000);
                    _logger.Error(
                        $"Deadlock detected in async SQL execution. Retry attempt {attempt} after {delayMilliseconds} ms.",
                        ex);

                    await Task.Delay(delayMilliseconds, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// Attempts to roll back a SQL transaction safely. Logs a warning if the transaction has already completed,
        /// and logs an error if the rollback itself fails for any other reason.
        /// </summary>
        /// <param name="transaction">The SQL transaction to roll back, or <c>null</c> (in which case the method returns immediately).</param>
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
    }
}