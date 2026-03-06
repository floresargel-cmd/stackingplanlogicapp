using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;


namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a strategy for executing SQL commands with consistent error handling and transaction management.
    /// </summary>
    public interface ISqlExecutionStrategy
    {
        /// <summary>
        /// Executes a SQL command and returns a single value.
        /// </summary>
        /// <typeparam name="T">The type of the scalar value to return.</typeparam>
        /// <param name="connection">The SQL connection to use for the command.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not in a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The time in seconds to wait before terminating the command execution.</param>
        /// <param name="parameters">An optional action to configure the command parameters.</param>
        /// <param name="commandType">The type of command to execute (Text, StoredProcedure, or TableDirect).</param>
        /// <returns>The scalar value returned by the SQL command, cast to type T.</returns>
        T ExecuteScalar<T>(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes an action within a SQL transaction with the specified isolation level.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="action">The action to execute within the transaction context.</param>
        /// <param name="isolationLevel">The transaction isolation level (default is ReadCommitted).</param>
        void ExecuteInTransaction(
           string connectionString,
           Action<SqlConnection, SqlTransaction> action,
           IsolationLevel isolationLevel = IsolationLevel.ReadCommitted);

        /// <summary>
        /// Executes a SQL command that does not return a result set.
        /// </summary>
        /// <param name="connection">The SQL connection to use for the command.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not in a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The time in seconds to wait before terminating the command execution.</param>
        /// <param name="parameters">An optional action to configure the command parameters.</param>
        /// <param name="commandType">The type of command to execute (Text, StoredProcedure, or TableDirect).</param>
        /// <returns>The number of rows affected by the command.</returns>
        int ExecuteNonQuery(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a SQL query and fills a DataTable with the results.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL query text to execute.</param>
        /// <param name="commandTimeoutSeconds">The time in seconds to wait before terminating the command execution.</param>
        /// <param name="parameterize">An optional action to configure the command parameters.</param>
        /// <param name="commandType">The type of command to execute (Text, StoredProcedure, or TableDirect).</param>
        /// <returns>A DataTable containing the query results.</returns>
        DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text);

        /// <summary>
        /// Asynchronously executes a SQL query and fills a DataTable with the results.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL query text to execute.</param>
        /// <param name="commandTimeoutSeconds">The time in seconds to wait before terminating the command execution.</param>
        /// <param name="parameterize">An optional action to configure the command parameters.</param>
        /// <param name="commandType">The type of command to execute (Text, StoredProcedure, or TableDirect).</param>
        /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
        /// <returns>A task that represents the asynchronous operation, containing a DataTable with the query results.</returns>
        Task<DataTable> FillDataTableAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously executes a SQL command and returns a single value.
        /// </summary>
        /// <typeparam name="T">The type of the scalar value to return.</typeparam>
        /// <param name="connection">The SQL connection to use for the command.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not in a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The time in seconds to wait before terminating the command execution.</param>
        /// <param name="parameterize">An optional action to configure the command parameters.</param>
        /// <param name="commandType">The type of command to execute (Text, StoredProcedure, or TableDirect).</param>
        /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
        /// <returns>A task that represents the asynchronous operation, containing the scalar value cast to type T.</returns>
        Task<T> ExecuteScalarAsync<T>(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default);
    }


}
