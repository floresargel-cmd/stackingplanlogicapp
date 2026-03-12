using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using DataIsolationLevel = System.Data.IsolationLevel;


namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides SQL execution strategies with automatic deadlock retry logic and transaction management.
    /// This sealed class implements the <see cref="ISqlExecutionStrategy"/> interface and wraps SQL operations
    /// with robust error handling, logging, and deadlock retry capabilities.
    /// </summary>
    public sealed class SqlExecutionStrategy : ISqlExecutionStrategy
    {

        private readonly IDeadlockRetry _deadlockRetry;
        private readonly ILogger _logger;

        /// <summary>
        /// Executes a SQL command and returns the result as a <see cref="DataTable"/>.
        /// This method automatically retries on deadlock detection.
        /// </summary>
        /// <param name="connection">The SQL connection to use for execution.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null for no transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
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
        /// </summary>
        /// <typeparam name="T">The type of the scalar value to return.</typeparam>
        /// <param name="connection">The SQL connection to use for execution.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null for no transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>The scalar value of type <typeparamref name="T"/>, or the default value if the result is null or DBNull.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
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
        /// Executes a SQL command that does not return a result set (e.g., INSERT, UPDATE, DELETE).
        /// </summary>
        /// <param name="connection">The SQL connection to use for execution.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null for no transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>The number of rows affected by the command.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is null.</exception>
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
        /// Executes an action within a SQL transaction, automatically committing on success or rolling back on failure.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="action">The action to execute within the transaction context.</param>
        /// <param name="isolationLevel">The transaction isolation level. Defaults to <see cref="DataIsolationLevel.ReadCommitted"/>.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is null or whitespace.</exception>
        public void ExecuteInTransaction(
            string connectionString,
            Action<SqlConnection, SqlTransaction> action,
            DataIsolationLevel isolationLevel = DataIsolationLevel.ReadCommitted) {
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
        /// <param name="deadlockRetry">The deadlock retry service used to handle SQL deadlocks.</param>
        /// <param name="logger">The logger for recording execution details and errors.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="deadlockRetry"/> or <paramref name="logger"/> is null.</exception>
        public SqlExecutionStrategy(IDeadlockRetry deadlockRetry, ILogger logger) {
            _deadlockRetry = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Fills a <see cref="DataTable"/> by executing a SQL command using the provided connection string.
        /// This method automatically retries on deadlock detection.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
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
        /// Asynchronously fills a <see cref="DataTable"/> by executing a SQL command using the provided connection string.
        /// This method automatically retries on deadlock detection with exponential backoff.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="DataTable"/> with the query results.</returns>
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
        /// Executes an asynchronous action with automatic retry logic for SQL deadlocks (error 1205).
        /// Uses exponential backoff with a maximum delay of 5 seconds between retries.
        /// </summary>
        /// <typeparam name="T">The type of result returned by the action.</typeparam>
        /// <param name="action">The asynchronous action to execute.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 3.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the value returned by the action.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxRetries"/> is less than 1.</exception>
        /// <exception cref="OperationCanceledException">Thrown when the operation is cancelled via the <paramref name="cancellationToken"/>.</exception>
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

        /// <summary>
        /// Executes a function within a SQL transaction and returns a result of type <typeparamref name="T"/>.
        /// The transaction is automatically committed on success or rolled back on failure.
        /// This method automatically retries on deadlock detection.
        /// </summary>
        /// <typeparam name="T">The type of result returned by the function.</typeparam>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="action">The function to execute within the transaction context.</param>
        /// <param name="isolationLevel">The transaction isolation level. Defaults to <see cref="IsolationLevel.ReadCommitted"/>.</param>
        /// <returns>The result of type <typeparamref name="T"/> returned by the function.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is null or whitespace.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null.</exception>
        public T ExecuteInTransaction<T>(string connectionString,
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
        /// Attempts to safely roll back a SQL transaction, logging the rollback operation and any errors that occur.
        /// </summary>
        /// <param name="transaction">The transaction to roll back, or null to skip rollback.</param>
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
