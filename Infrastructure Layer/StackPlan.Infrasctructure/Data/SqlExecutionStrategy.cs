using StackPlan.Application.Abstraction;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides a SQL execution strategy implementation with built-in deadlock retry logic and transaction management.
    /// </summary>
    public sealed class SqlExecutionStrategy : ISqlExecutionStrategy
    {
        private readonly IDeadlockRetry _deadlockRetry;
        private readonly ILogger _logger;

        /// <summary>
        /// Executes a SQL command and returns a single scalar value.
        /// </summary>
        /// <typeparam name="T">The type to convert the result to.</typeparam>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to execute within. Can be null.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command. Defaults to Text.</param>
        /// <returns>The scalar result converted to type T, or default(T) if the result is null or DBNull.</returns>
        /// <exception cref="ArgumentNullException">Thrown when connection is null.</exception>
        /// <exception cref="ArgumentException">Thrown when sql is null or whitespace.</exception>
        public T ExecuteScalar<T>(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameters = null,
            CommandType commandType = CommandType.Text) {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new ArgumentException("SQL is required.", nameof(sql));
            }

            using (SqlCommand command = new SqlCommand(sql, connection, transaction))
            {
                command.CommandTimeout = commandTimeoutSeconds;
                command.CommandType = commandType;

                parameters?.Invoke(command.Parameters);

                object result = command.ExecuteScalar();

                return result == null || result == DBNull.Value ? default : (T)Convert.ChangeType(result, typeof(T));
            }
        }

        /// <summary>
        /// Executes a SQL command that does not return a result set.
        /// </summary>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to execute within. Can be null.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command. Defaults to Text.</param>
        /// <returns>The number of rows affected.</returns>
        /// <exception cref="ArgumentNullException">Thrown when connection is null.</exception>
        public int ExecuteNonQuery(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text) {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            using (SqlCommand cmd = new SqlCommand(sql, connection, transaction))
            {
                cmd.CommandType = commandType;
                cmd.CommandTimeout = commandTimeoutSeconds;

                parameters?.Invoke(cmd.Parameters);

                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Executes an action within a SQL transaction with automatic commit/rollback handling.
        /// </summary>
        /// <param name="connectionString">The connection string for the database.</param>
        /// <param name="action">The action to execute within the transaction context.</param>
        /// <param name="isolationLevel">The transaction isolation level. Defaults to ReadCommitted.</param>
        /// <exception cref="ArgumentException">Thrown when connectionString is null or whitespace.</exception>
        /// <remarks>
        /// The transaction is automatically committed if the action completes successfully.
        /// If an exception occurs, the transaction is rolled back and the exception is re-thrown.
        /// </remarks>
        public void ExecuteInTransaction(
            string connectionString,
            Action<SqlConnection, SqlTransaction> action,
             IsolationLevel isolationLevel = IsolationLevel.ReadCommitted) {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException(nameof(connectionString));
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                using (SqlTransaction tx = conn.BeginTransaction(isolationLevel))
                {
                    try
                    {
                        action(conn, tx);

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlExecutionStrategy"/> class.
        /// </summary>
        /// <param name="deadlockRetry">The deadlock retry strategy implementation.</param>
        /// <param name="logger">The logger for recording execution information and errors.</param>
        /// <exception cref="ArgumentNullException">Thrown when deadlockRetry or logger is null.</exception>
        public SqlExecutionStrategy(IDeadlockRetry deadlockRetry, ILogger logger) {
            _deadlockRetry = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Fills a DataTable with the results of a SQL query, with automatic deadlock retry logic.
        /// </summary>
        /// <param name="connectionString">The connection string for the database.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command. Defaults to Text.</param>
        /// <returns>A DataTable containing the query results.</returns>
        public DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text) {
            return _deadlockRetry.Execute(() =>
                SqlCommandHelper.FillDataTable(connectionString, sql, commandTimeoutSeconds, parameterize, commandType));
        }

        /// <summary>
        /// Asynchronously fills a DataTable with the results of a SQL query, with automatic deadlock retry logic.
        /// </summary>
        /// <param name="connectionString">The connection string for the database.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command. Defaults to Text.</param>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a DataTable with the query results.</returns>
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
        /// Asynchronously executes a SQL command and returns a single scalar value, with automatic deadlock retry logic.
        /// </summary>
        /// <typeparam name="T">The type to convert the result to.</typeparam>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to execute within. Can be null.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command. Defaults to Text.</param>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the scalar result converted to type T.</returns>
        public async Task<T> ExecuteScalarAsync<T>(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default) {
            return await ExecuteWithDeadlockRetryAsync(
                () => SqlCommandHelper.ExecuteScalarAsync<T>(
                    connection,
                    transaction,
                    sql,
                    commandTimeoutSeconds,
                    parameterize,
                    commandType,
                    cancellationToken),
                cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Executes an asynchronous action with automatic deadlock retry logic.
        /// </summary>
        /// <typeparam name="T">The return type of the action.</typeparam>
        /// <param name="action">The asynchronous action to execute.</param>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 3.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the result of the action.</returns>
        /// <exception cref="ArgumentNullException">Thrown when action is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when maxRetries is less than 1.</exception>
        /// <exception cref="OperationCanceledException">Thrown when the operation is canceled via the cancellation token.</exception>
        /// <remarks>
        /// This method automatically retries on SQL deadlock errors (error number 1205).
        /// The delay between retries increases linearly with each attempt, up to a maximum of 5 seconds.
        /// All deadlock errors and retry attempts are logged.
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
                    _logger.Error($"Deadlock detected in async SQL execution. Retry attempt {attempt} after {delayMilliseconds} ms.", ex);
                    await Task.Delay(delayMilliseconds, cancellationToken).ConfigureAwait(false);
                }
            }
        }
    }
}
