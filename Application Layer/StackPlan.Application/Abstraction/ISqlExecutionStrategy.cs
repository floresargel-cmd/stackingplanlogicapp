using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;


namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for executing SQL commands and queries with various strategies,
    /// including transactional execution, scalar queries, data retrieval, and asynchronous operations.
    /// Provides methods for executing commands with or without transactions, parameterization, and custom command types.
    /// </summary>
    public interface ISqlExecutionStrategy
    {
        /// <summary>
        /// Executes a SQL query and returns the result as a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">The SQL transaction to participate in, or null.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text, StoredProcedure, etc.).</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        DataTable ExecuteDataTable(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameterize = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a SQL scalar query and returns the result as the specified type.
        /// </summary>
        /// <typeparam name="T">The expected type of the scalar result.</typeparam>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">The SQL transaction to participate in, or null.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text, StoredProcedure, etc.).</param>
        /// <returns>The scalar result cast to type <typeparamref name="T"/>.</returns>
        T ExecuteScalar<T>(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes the specified action within a SQL transaction using the provided connection string.
        /// </summary>
        /// <param name="connectionString">The connection string to use for the transaction.</param>
        /// <param name="action">The action to execute within the transaction.</param>
        /// <param name="isolationLevel">The transaction isolation level (default is ReadCommitted).</param>
        void ExecuteInTransaction(
           string connectionString,
           Action<SqlConnection, SqlTransaction> action,
           IsolationLevel isolationLevel = IsolationLevel.ReadCommitted);

        /// <summary>
        /// Executes the specified function within a SQL transaction and returns a result.
        /// </summary>
        /// <typeparam name="T">The type of the result returned by the function.</typeparam>
        /// <param name="connectionString">The connection string to use for the transaction.</param>
        /// <param name="action">The function to execute within the transaction.</param>
        /// <param name="isolationLevel">The transaction isolation level (default is ReadCommitted).</param>
        /// <returns>The result of the function execution.</returns>
        T ExecuteInTransaction<T>(
           string connectionString,
           Func<SqlConnection, SqlTransaction, T> action,
           IsolationLevel isolationLevel = IsolationLevel.ReadCommitted);

        /// <summary>
        /// Executes a non-query SQL command (such as INSERT, UPDATE, DELETE) and returns the number of affected rows.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="transaction">The SQL transaction to participate in, or null.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text, StoredProcedure, etc.).</param>
        /// <returns>The number of rows affected by the command.</returns>
        int ExecuteNonQuery(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a SQL query using the provided connection string and returns the result as a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="connectionString">The connection string to use.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text, StoredProcedure, etc.).</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text);

        /// <summary>
        /// Asynchronously executes a SQL query using the provided connection string and returns the result as a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="connectionString">The connection string to use.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text, StoredProcedure, etc.).</param>
        /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous operation, with a <see cref="DataTable"/> result.</returns>
        Task<DataTable> FillDataTableAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Executes the specified action within a SQL transaction using an existing connection.
        /// </summary>
        /// <param name="connection">The SQL connection to use.</param>
        /// <param name="action">The action to execute within the transaction.</param>
        /// <param name="isolationLevel">The transaction isolation level (default is ReadCommitted).</param>
        void ExecuteInTransaction(
            SqlConnection connection,
            Action<SqlConnection, SqlTransaction> action,
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted);
    }
}
