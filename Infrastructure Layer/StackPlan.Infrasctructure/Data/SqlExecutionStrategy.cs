using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Infrastructure.Data
{
    /// <summary>
    /// Provides SQL execution strategies with built-in deadlock retry logic and transaction management.
    /// This class implements the ISqlExecutionStrategy interface and wraps SQL operations with error handling and retry mechanisms.
    /// </summary>
    public sealed class SqlExecutionStrategy : ISqlExecutionStrategy
    {
        private readonly IDeadlockRetry _deadlockRetry;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlExecutionStrategy"/> class.
        /// </summary>
        /// <param name="deadlockRetry">The deadlock retry service for handling database deadlock scenarios.</param>
        /// <param name="logger">The logger instance for logging execution information and errors.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="deadlockRetry"/> or <paramref name="logger"/> is null.</exception>
        public SqlExecutionStrategy(IDeadlockRetry deadlockRetry, ILogger logger) {
            _deadlockRetry = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Executes a SQL command and returns the results as a DataTable using an existing connection and transaction.
        /// Includes automatic deadlock retry logic.
        /// </summary>
        /// <param name="connection">The SQL connection to use for execution.</param>
        /// <param name="transaction">The SQL transaction to execute within (can be null).</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>A DataTable containing the query results.</returns>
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
        /// Executes a SQL command and returns a single scalar value converted to the specified type.
        /// Includes automatic deadlock retry logic.
        /// </summary>
        /// <typeparam name="T">The type to convert the scalar result to.</typeparam>
        /// <param name="connection">The SQL connection to use for execution.</param>
        /// <param name="transaction">The SQL transaction to execute within (can be null).</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>The scalar result converted to type T, or the default value of T if the result is null or DBNull.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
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
        /// Executes a SQL command that does not return a result set (e.g., INSERT, UPDATE, DELETE).
        /// Includes automatic deadlock retry logic.
        /// </summary>
        /// <param name="connection">The SQL connection to use for execution.</param>
        /// <param name="transaction">The SQL transaction to execute within (can be null).</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>The number of rows affected by the command.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
        public int ExecuteNonQuery(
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
                using (SqlCommand cmd = new SqlCommand(sql, connection, transaction))
                {
                    cmd.CommandType = commandType;
                    cmd.CommandTimeout = commandTimeoutSeconds;
                    parameters?.Invoke(cmd.Parameters);

                    return cmd.ExecuteNonQuery();
                }
            });
        }

        /// <summary>
        /// Executes a SQL command and fills a DataTable with the results using a connection string.
        /// Creates and manages the connection internally. Includes automatic deadlock retry logic.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>A DataTable containing the query results.</returns>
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
        /// Asynchronously executes a SQL command and fills a DataTable with the results using a connection string.
        /// Creates and manages the connection internally. Includes automatic deadlock retry logic.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <param name="cancellationToken">Cancellation token to cancel the operation.</param>
        /// <returns>A Task representing the asynchronous operation, containing a DataTable with the query results.</returns>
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
        /// Executes an action within a SQL transaction and returns a result.
        /// Automatically commits on success or rolls back on error. Includes automatic deadlock retry logic.
        /// </summary>
        /// <typeparam name="T">The type of result returned by the action.</typeparam>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="action">The function to execute within the transaction context, receiving the connection and transaction objects.</param>
        /// <param name="isolationLevel">The transaction isolation level. Defaults to ReadCommitted.</param>
        /// <returns>The result returned by the action.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is null or whitespace.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null.</exception>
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
        /// Executes an action within a SQL transaction without returning a result.
        /// Automatically commits on success or rolls back on error. Includes automatic deadlock retry logic.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="action">The action to execute within the transaction context, receiving the connection and transaction objects.</param>
        /// <param name="isolationLevel">The transaction isolation level. Defaults to ReadCommitted.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is null or whitespace.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null.</exception>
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
        /// Executes an action with automatic retry logic for SQL deadlocks (error 1205).
        /// Uses exponential backoff with a maximum delay of 5 seconds between retries.
        /// </summary>
        /// <typeparam name="T">The type of result returned by the action.</typeparam>
        /// <param name="action">The function to execute with retry logic.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 3.</param>
        /// <returns>The result returned by the action.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxRetries"/> is less than 1.</exception>
        /// <remarks>
        /// Retry delay increases linearly: attempt 1 = 1000ms, attempt 2 = 2000ms, attempt 3 = 3000ms, capped at 5000ms.
        /// </remarks>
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
        /// Asynchronously executes an action with automatic retry logic for SQL deadlocks (error 1205).
        /// Uses exponential backoff with a maximum delay of 5 seconds between retries.
        /// </summary>
        /// <typeparam name="T">The type of result returned by the action.</typeparam>
        /// <param name="action">The asynchronous function to execute with retry logic.</param>
        /// <param name="cancellationToken">Cancellation token to cancel the operation.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 3.</param>
        /// <returns>A Task representing the asynchronous operation, containing the result returned by the action.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxRetries"/> is less than 1.</exception>
        /// <exception cref="OperationCanceledException">Thrown when the operation is cancelled via the cancellation token.</exception>
        /// <remarks>
        /// Retry delay increases linearly: attempt 1 = 1000ms, attempt 2 = 2000ms, attempt 3 = 3000ms, capped at 5000ms.
        /// The cancellation token is checked before each attempt and during the delay period.
        /// </remarks>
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
        /// Attempts to rollback a transaction, logging the result.
        /// Handles and logs any exceptions that occur during rollback without rethrowing.
        /// </summary>
        /// <param name="transaction">The SQL transaction to rollback. If null, no action is taken.</param>
        private void TryRollback(SqlTransaction transaction) {
            if (transaction == null)
            {
                return;
            }

            try
            {
                _logger.Info("Attempting to rollback transaction due to error.");
                transaction.Rollback();
                _logger.Info("Transaction rollback successful.");
            }
            catch (Exception rollbackEx)
            {
                _logger.Error("Transaction rollback failed.", rollbackEx);
            }
        }
    }
}