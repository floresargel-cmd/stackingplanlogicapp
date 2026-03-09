using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using System.Transactions;


namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a strategy for executing SQL commands with various execution patterns including transactions, async operations, and data retrieval.
    /// </summary>
    public interface ISqlExecutionStrategy
    {
        /// <summary>
        /// Executes a SQL command and returns the results as a DataTable.
        /// </summary>
        /// <param name="connection">The SQL connection to use for the command execution.</param>
        /// <param name="transaction">The SQL transaction to participate in, or null if not participating in a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>A DataTable containing the query results.</returns>
        DataTable ExecuteDataTable(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameterize = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a SQL command and returns a single scalar value.
        /// </summary>
        /// <typeparam name="T">The type of the scalar value to return.</typeparam>
        /// <param name="connection">The SQL connection to use for the command execution.</param>
        /// <param name="transaction">The SQL transaction to participate in, or null if not participating in a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameters">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>The scalar value of type T returned by the query.</returns>
        T ExecuteScalar<T>(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes an action within a SQL transaction, handling connection and transaction lifecycle.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="action">The action to execute within the transaction, receiving the connection and transaction as parameters.</param>
        /// <param name="isolationLevel">The isolation level for the transaction. Defaults to ReadCommitted.</param>
        void ExecuteInTransaction(
           string connectionString,
           Action<SqlConnection, SqlTransaction> action,
           System.Data.IsolationLevel isolationLevel = System.Data.IsolationLevel.ReadCommitted);

        /// <summary>
        /// Executes a function within a SQL transaction and returns a result, handling connection and transaction lifecycle.
        /// </summary>
        /// <typeparam name="T">The type of the result to return.</typeparam>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="action">The function to execute within the transaction, receiving the connection and transaction as parameters.</param>
        /// <param name="isolationLevel">The isolation level for the transaction. Defaults to ReadCommitted.</param>
        /// <returns>The result of type T returned by the action function.</returns>
        T ExecuteInTransaction<T>(
           string connectionString,
           Func<SqlConnection, SqlTransaction, T> action,
           System.Data.IsolationLevel isolationLevel = System.Data.IsolationLevel.ReadCommitted);

        /// <summary>
        /// Executes an action within a TransactionScope with specified options.
        /// </summary>
        /// <param name="scopeOption">The transaction scope option (Required, RequiresNew, or Suppress).</param>
        /// <param name="isolationLevel">The isolation level for the transaction scope.</param>
        /// <param name="timeout">The timeout for the transaction scope.</param>
        /// <param name="action">The action to execute within the transaction scope.</param>
        void ExecuteInTransactionScope(
           TransactionScopeOption scopeOption,
           System.Transactions.IsolationLevel isolationLevel,
           TimeSpan timeout,
           Action action);

        /// <summary>
        /// Executes a SQL command that does not return a result set (INSERT, UPDATE, DELETE, etc.).
        /// </summary>
        /// <param name="connection">The SQL connection to use for the command execution.</param>
        /// <param name="transaction">The SQL transaction to participate in, or null if not participating in a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameters">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>The number of rows affected by the command.</returns>
        int ExecuteNonQuery(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Creates a new connection and executes a SQL command, returning the results as a DataTable.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>A DataTable containing the query results.</returns>
        DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text);

        /// <summary>
        /// Asynchronously creates a new connection and executes a SQL command, returning the results as a DataTable.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <param name="cancellationToken">A cancellation token to cancel the asynchronous operation.</param>
        /// <returns>A task that represents the asynchronous operation, containing a DataTable with the query results.</returns>
        Task<DataTable> FillDataTableAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously executes a SQL command and returns a single scalar value.
        /// </summary>
        /// <typeparam name="T">The type of the scalar value to return.</typeparam>
        /// <param name="connection">The SQL connection to use for the command execution.</param>
        /// <param name="transaction">The SQL transaction to participate in, or null if not participating in a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <param name="cancellationToken">A cancellation token to cancel the asynchronous operation.</param>
        /// <returns>A task that represents the asynchronous operation, containing the scalar value of type T returned by the query.</returns>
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
