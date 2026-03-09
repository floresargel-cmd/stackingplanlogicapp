using StackPlan.Application.Abstraction;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using System.Transactions;
using DataIsolationLevel = System.Data.IsolationLevel;
using TxIsolationLevel = System.Transactions.IsolationLevel;


namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides SQL execution strategies with built-in deadlock retry logic and transaction management.
    /// This sealed class implements various methods for executing SQL commands, managing transactions,
    /// and handling database operations with automatic deadlock detection and retry capabilities.
    /// </summary>
    public sealed class SqlExecutionStrategy : ISqlExecutionStrategy
    {

        private readonly IDeadlockRetry _deadlockRetry;
        private readonly ILogger _logger;

        /// <summary>
        /// Executes a SQL command and returns the results as a <see cref="DataTable"/>.
        /// This operation includes automatic deadlock retry logic.
        /// </summary>
        /// <param name="connection">The SQL connection to use for the command execution.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not using a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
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
        /// Executes a SQL command and returns a single scalar value converted to the specified type.
        /// </summary>
        /// <typeparam name="T">The type to convert the scalar result to.</typeparam>
        /// <param name="connection">The SQL connection to use for the command execution.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not using a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>The scalar result converted to type <typeparamref name="T"/>, or the default value if the result is null or DBNull.</returns>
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
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not using a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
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
        /// Executes an action within a SQL transaction. The transaction is committed if the action succeeds,
        /// or rolled back if an exception occurs.
        /// </summary>
        /// <param name="connectionString">The connection string for the database.</param>
        /// <param name="action">The action to execute within the transaction. Receives the connection and transaction as parameters.</param>
        /// <param name="isolationLevel">The transaction isolation level. Defaults to ReadCommitted.</param>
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
        /// <param name="deadlockRetry">The deadlock retry strategy to use for handling SQL deadlocks.</param>
        /// <param name="logger">The logger for recording errors and diagnostic information.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="deadlockRetry"/> or <paramref name="logger"/> is null.</exception>
        public SqlExecutionStrategy(IDeadlockRetry deadlockRetry, ILogger logger) {
            _deadlockRetry = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Fills a <see cref="DataTable"/> by executing a SQL command using the provided connection string.
        /// This operation includes automatic deadlock retry logic.
        /// </summary>
        /// <param name="connectionString">The connection string for the database.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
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
        /// This operation includes automatic deadlock retry logic with exponential backoff.
        /// </summary>
        /// <param name="connectionString">The connection string for the database.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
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
        /// Asynchronously executes a SQL command and returns a single scalar value converted to the specified type.
        /// This operation includes automatic deadlock retry logic with exponential backoff.
        /// </summary>
        /// <typeparam name="T">The type to convert the scalar result to.</typeparam>
        /// <param name="connection">The SQL connection to use for the command execution.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not using a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to configure SQL parameters.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the scalar value converted to type <typeparamref name="T"/>.</returns>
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
        /// Executes an asynchronous operation with automatic deadlock detection and retry logic.
        /// Implements exponential backoff with a maximum delay of 5 seconds between retries.
        /// </summary>
        /// <typeparam name="T">The type of result returned by the operation.</typeparam>
        /// <param name="action">The asynchronous action to execute.</param>
        /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 3.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the value returned by the action.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxRetries"/> is less than 1.</exception>
        /// <exception cref="OperationCanceledException">Thrown when the operation is cancelled via the <paramref name="cancellationToken"/>.</exception>
        /// <remarks>
        /// This method catches SQL deadlock exceptions (error number 1205) and retries the operation with exponential backoff.
        /// The delay between retries is calculated as min(1000ms * attempt, 5000ms).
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

        /// <summary>
        /// Executes a function within a SQL transaction and returns a result. The transaction is committed if the function succeeds,
        /// or rolled back if an exception occurs. This operation includes automatic deadlock retry logic.
        /// </summary>
        /// <typeparam name="T">The type of result returned by the function.</typeparam>
        /// <param name="connectionString">The connection string for the database.</param>
        /// <param name="action">The function to execute within the transaction. Receives the connection and transaction as parameters and returns a result.</param>
        /// <param name="isolationLevel">The transaction isolation level. Defaults to ReadCommitted.</param>
        /// <returns>The result returned by the action function.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is null or whitespace.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null.</exception>
        /// <remarks>
        /// If the transaction fails, this method attempts to roll back the transaction and logs any errors that occur during execution or rollback.
        /// </remarks>
        public T ExecuteInTransaction<T>(
                   string connectionString,
                   Func<SqlConnection, SqlTransaction, T> action,
                   DataIsolationLevel isolationLevel = DataIsolationLevel.ReadCommitted) {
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
        /// Executes an action within a <see cref="TransactionScope"/> with the specified options.
        /// This operation includes automatic deadlock retry logic and supports async flow.
        /// </summary>
        /// <param name="scopeOption">The transaction scope option (e.g., Required, RequiresNew).</param>
        /// <param name="isolationLevel">The transaction isolation level.</param>
        /// <param name="timeout">The timeout for the transaction scope.</param>
        /// <param name="action">The action to execute within the transaction scope.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null.</exception>
        /// <remarks>
        /// The transaction scope is configured with <see cref="TransactionScopeAsyncFlowOption.Enabled"/> to support async operations.
        /// The scope is completed only if the action executes successfully without throwing exceptions.
        /// </remarks>
        public void ExecuteInTransactionScope(
           TransactionScopeOption scopeOption,
           TxIsolationLevel isolationLevel,
           TimeSpan timeout,
           Action action) {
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

        /// <summary>
        /// Attempts to roll back the specified SQL transaction. If the rollback fails, the exception is logged.
        /// </summary>
        /// <param name="transaction">The transaction to roll back, or null if no transaction is available.</param>
        /// <remarks>
        /// This method is designed to be safe and will not throw exceptions. Any errors during rollback are logged
        /// but not propagated to prevent masking the original exception that caused the rollback.
        /// </remarks>
        private void TryRollback(SqlTransaction transaction) {
            if (transaction == null)
            {
                return;
            }

            try
            {
                transaction.Rollback();
            }
            catch (Exception rollbackEx)
            {
                _logger.Error("Transaction rollback failed.", rollbackEx);
            }
        }
    }
}
