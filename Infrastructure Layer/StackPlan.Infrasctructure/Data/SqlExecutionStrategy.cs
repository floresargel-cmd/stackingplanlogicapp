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
    /// Provides SQL execution strategies with built-in deadlock retry logic and transaction management.
    /// This class implements the <see cref="ISqlExecutionStrategy"/> interface and handles SQL operations
    /// with automatic deadlock detection and retry mechanisms.
    /// </summary>
    public sealed class SqlExecutionStrategy : ISqlExecutionStrategy
    {

        private readonly IDeadlockRetry _deadlockRetry;
        private readonly ILogger _logger;

        /// <summary>
        /// Executes a SQL command and returns the results as a <see cref="DataTable"/>.
        /// This method includes deadlock retry logic.
        /// </summary>
        /// <param name="connection">The SQL connection to use for the command execution.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not in a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command to execute (Text, StoredProcedure, etc.). Defaults to Text.</param>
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
        /// Executes a SQL query and returns a single scalar value.
        /// </summary>
        /// <typeparam name="T">The type of the scalar value to return.</typeparam>
        /// <param name="connection">The SQL connection to use for the command execution.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not in a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command to execute (Text, StoredProcedure, etc.). Defaults to Text.</param>
        /// <returns>The scalar value returned by the query, or the default value of <typeparamref name="T"/> if the result is null or DBNull.</returns>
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
        /// Executes a SQL command that does not return a result set (INSERT, UPDATE, DELETE, etc.).
        /// </summary>
        /// <param name="connection">The SQL connection to use for the command execution.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not in a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command to execute (Text, StoredProcedure, etc.). Defaults to Text.</param>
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
        /// Initializes a new instance of the <see cref="SqlExecutionStrategy"/> class.
        /// </summary>
        /// <param name="deadlockRetry">The deadlock retry handler for implementing retry logic.</param>
        /// <param name="logger">The logger instance for logging SQL execution events and errors.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="deadlockRetry"/> or <paramref name="logger"/> is null.</exception>
        public SqlExecutionStrategy(IDeadlockRetry deadlockRetry, ILogger logger) {
            _deadlockRetry = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Fills a <see cref="DataTable"/> by executing a SQL query using the specified connection string.
        /// This method includes deadlock retry logic.
        /// </summary>
        /// <param name="connectionString">The database connection string.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command to execute (Text, StoredProcedure, etc.). Defaults to Text.</param>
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
        /// Asynchronously fills a <see cref="DataTable"/> by executing a SQL query using the specified connection string.
        /// This method includes automatic deadlock detection and retry logic with exponential backoff.
        /// </summary>
        /// <param name="connectionString">The database connection string.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command to execute (Text, StoredProcedure, etc.). Defaults to Text.</param>
        /// <param name="cancellationToken">The cancellation token to monitor for cancellation requests.</param>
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
        /// Executes an asynchronous action with automatic deadlock detection and retry logic.
        /// Uses exponential backoff with a maximum delay of 5 seconds between retries.
        /// </summary>
        /// <typeparam name="T">The return type of the action.</typeparam>
        /// <param name="action">The asynchronous action to execute.</param>
        /// <param name="cancellationToken">The cancellation token to monitor for cancellation requests.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 3.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the result of the action.</returns>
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
        /// Executes a function within a SQL transaction context and returns a result.
        /// The transaction is automatically committed if the function succeeds, or rolled back if an exception occurs.
        /// This method includes deadlock retry logic.
        /// </summary>
        /// <typeparam name="T">The return type of the function.</typeparam>
        /// <param name="connectionString">The database connection string.</param>
        /// <param name="action">The function to execute within the transaction, receiving the connection and transaction as parameters.</param>
        /// <param name="isolationLevel">The transaction isolation level. Defaults to ReadCommitted.</param>
        /// <returns>The result of the executed function.</returns>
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
        /// Attempts to rollback a SQL transaction with error handling and logging.
        /// If the rollback fails, the exception is logged but not thrown.
        /// </summary>
        /// <param name="transaction">The SQL transaction to rollback, or null to skip the operation.</param>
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

        public void ExecuteInTransaction(string connectionString, Action<SqlConnection, SqlTransaction> action, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted) {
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
    }
}
