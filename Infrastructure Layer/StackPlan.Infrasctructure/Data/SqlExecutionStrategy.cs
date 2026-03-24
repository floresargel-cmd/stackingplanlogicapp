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
    /// Provides a robust SQL execution strategy with built-in retry logic for transient errors such as deadlocks and connection timeouts.
    /// Supports executing SQL commands, queries, and transactions with configurable retry attempts and logging.
    /// </summary>
    public sealed class SqlExecutionStrategy : ISqlExecutionStrategy
    {
        private const int DefaultMaxRetries = 3;
        private const int MaxDelayMilliseconds = 5000;

        private readonly ILogger _logger;
        private readonly int _maxRetries;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlExecutionStrategy"/> class.
        /// </summary>
        /// <param name="deadlockRetry">Dependency for DI compatibility (not used internally).</param>
        /// <param name="logger">Logger for diagnostic and error messages.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="deadlockRetry"/> or <paramref name="logger"/> is null.</exception>
        public SqlExecutionStrategy(IDeadlockRetry deadlockRetry, ILogger logger) {
            _ = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry)); // kept for DI compatibility
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _maxRetries = GetMaxRetriesFromConfig();
        }

        /// <summary>
        /// Executes a SQL query and returns the result as a <see cref="DataTable"/>, with retry logic for transient errors.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">The SQL transaction to use, or null.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameterize">Optional delegate to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text or StoredProcedure).</param>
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

        /// <summary>
        /// Executes a SQL scalar query and returns the result as type <typeparamref name="T"/>, with retry logic for transient errors.
        /// </summary>
        /// <typeparam name="T">The expected return type.</typeparam>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">The SQL transaction to use, or null.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameters">Optional delegate to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text or StoredProcedure).</param>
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

        /// <summary>
        /// Executes a SQL non-query command (such as INSERT, UPDATE, DELETE) and returns the number of affected rows, with retry logic for transient errors.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">The SQL transaction to use, or null.</param>
        /// <param name="sql">The SQL command to execute.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameters">Optional delegate to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text or StoredProcedure).</param>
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

            return transaction != null
                ? ExecuteNonQueryInternal(connection, transaction, sql, commandTimeoutSeconds, parameters, commandType)
                : ExecuteWithRetry(
                    () => ExecuteNonQueryInternal(connection, null, sql, commandTimeoutSeconds, parameters, commandType),
                    sql);
        }

        /// <summary>
        /// Executes a SQL query using a connection string and returns the result as a <see cref="DataTable"/>, with retry logic for transient errors.
        /// </summary>
        /// <param name="connectionString">The connection string to use.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameterize">Optional delegate to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text or StoredProcedure).</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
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

        /// <summary>
        /// Asynchronously executes a SQL query using a connection string and returns the result as a <see cref="DataTable"/>, with retry logic for transient errors.
        /// </summary>
        /// <param name="connectionString">The connection string to use.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameterize">Optional delegate to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text or StoredProcedure).</param>
        /// <param name="cancellationToken">A cancellation token.</param>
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

        /// <summary>
        /// Executes a delegate within a SQL transaction using a connection string, with retry logic for transient errors.
        /// Commits the transaction if successful, otherwise rolls back.
        /// </summary>
        /// <typeparam name="T">The return type of the delegate.</typeparam>
        /// <param name="connectionString">The connection string to use.</param>
        /// <param name="action">The delegate to execute within the transaction.</param>
        /// <param name="isolationLevel">The transaction isolation level.</param>
        /// <returns>The result of the delegate.</returns>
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

        /// <summary>
        /// Executes a delegate within a SQL transaction using a connection string, with retry logic for transient errors.
        /// Commits the transaction if successful, otherwise rolls back.
        /// </summary>
        /// <param name="connectionString">The connection string to use.</param>
        /// <param name="action">The delegate to execute within the transaction.</param>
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

        /// <summary>
        /// Executes a delegate within a SQL transaction using an existing connection, with retry logic for transient errors.
        /// Commits the transaction if successful, otherwise rolls back.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="action">The delegate to execute within the transaction.</param>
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

        private static int ExecuteNonQueryInternal(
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
                                : string.Empty), true);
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
                                : string.Empty), true);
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
            return IsDeadlock(ex) || IsConnectionTimeout(ex);
        }

        private static bool IsConnectionTimeout(Exception ex) {
            switch (ex)
            {
                case null:
                    return false;
                case SqlException sqlEx:
                    {
                        foreach (SqlError error in sqlEx.Errors)
                        {
                            switch (error.Number)
                            {
                                case -2:      // SQL command timeout
                                case 121:     // Semaphore timeout
                                case 258:     // Wait operation timed out

                                case 53:      // Network path not found
                                case 64:      // Network name no longer available
                                case 233:     // No process on the other end of pipe
                                case 10053:   // Connection aborted
                                case 10054:   // Connection reset
                                case 10060:   // Connection timeout

                                case 4060:    // Cannot open database
                                case 18456:   // Login failed

                                case 40197:
                                case 40501:
                                case 40613:
                                case 49918:
                                case 49919:
                                case 49920:

                                    return true;
                            }
                        }

                        string msg = sqlEx.Message?.ToLowerInvariant() ?? "";

                        if (msg.Contains("timeout") ||
                            msg.Contains("transport-level") ||
                            msg.Contains("connection"))
                        {
                            return true;
                        }

                        break;
                    }
                case InvalidOperationException invalidOpEx:
                    {
                        string msg = invalidOpEx.Message?.ToLowerInvariant() ?? "";

                        if (msg.Contains("timeout") ||
                            msg.Contains("connection") ||
                            msg.Contains("transport-level"))
                        {
                            return true;
                        }

                        break;
                    }
            }

            return ex.InnerException != null && IsConnectionTimeout(ex.InnerException);
        }

        private static string GetRetryReason(Exception ex) {
            return IsDeadlock(ex)
                ? "DEADLOCK"
                : GetConnectionTimeoutReason(ex);
        }

        private static bool IsDeadlock(Exception ex) {
            return ex is SqlException sqlEx && sqlEx.Number == 1205;
        }


        private static string GetConnectionTimeoutReason(Exception ex) {
            while (true)
            {
                switch (ex)
                {
                    case null:
                        return null;
                    case SqlException sqlEx:
                        {
                            foreach (SqlError error in sqlEx.Errors)
                            {
                                switch (error.Number)
                                {
                                    case -2:
                                        return $"CONNECTION TIMEOUT (SQL {error.Number} - Command timeout)";

                                    case 121:
                                        return $"CONNECTION TIMEOUT (SQL {error.Number} - Semaphore timeout)";

                                    case 258:
                                        return $"CONNECTION TIMEOUT (SQL {error.Number} - Wait operation timeout)";

                                    case 53:
                                        return $"CONNECTION ERROR (SQL {error.Number} - Network path not found)";

                                    case 64:
                                        return $"CONNECTION ERROR (SQL {error.Number} - Network name unavailable)";

                                    case 233:
                                        return $"CONNECTION ERROR (SQL {error.Number} - No process on pipe)";

                                    case 10053:
                                        return $"CONNECTION ERROR (SQL {error.Number} - Connection aborted)";

                                    case 10054:
                                        return $"CONNECTION ERROR (SQL {error.Number} - Connection reset)";

                                    case 10060:
                                        return $"CONNECTION TIMEOUT (SQL {error.Number} - Connection timeout)";

                                    case 4060:
                                        return $"CONNECTION ERROR (SQL {error.Number} - Cannot open database)";

                                    case 18456:
                                        return $"LOGIN FAILED (SQL {error.Number})";

                                    case 40197:
                                    case 40501:
                                    case 40613:
                                    case 49918:
                                    case 49919:
                                    case 49920:
                                        return $"TRANSIENT ERROR (SQL {error.Number})";
                                }
                            }

                            string msg = sqlEx.Message?.ToLowerInvariant() ?? "";

                            if (msg.Contains("timeout"))
                            {
                                return "CONNECTION TIMEOUT (message-based detection)";
                            }

                            if (msg.Contains("transport-level"))
                            {
                                return "CONNECTION ERROR (transport-level)";
                            }

                            if (msg.Contains("connection"))
                            {
                                return "CONNECTION ERROR (generic connection issue)";
                            }

                            break;
                        }
                    case InvalidOperationException invalidOpEx:
                        {
                            string msg = invalidOpEx.Message?.ToLowerInvariant() ?? "";

                            if (msg.Contains("timeout"))
                            {
                                return "CONNECTION TIMEOUT (InvalidOperationException)";
                            }

                            if (msg.Contains("connection"))
                            {
                                return "CONNECTION ERROR (InvalidOperationException)";
                            }

                            break;
                        }
                }

                if (ex.InnerException == null)
                {
                    return null;
                }

                ex = ex.InnerException;
            }
        }

        private static SqlCommand CreateCommand(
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
                _logger.Warn("Attempting transaction rollback.");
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