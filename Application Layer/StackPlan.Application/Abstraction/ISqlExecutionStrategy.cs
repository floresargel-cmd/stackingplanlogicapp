using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;


namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a strategy for executing SQL commands against a SQL Server database.
    /// Provides methods for executing queries, transactions, and retrieving data with configurable timeout and parameter support.
    /// </summary>
    public interface ISqlExecutionStrategy
    {
        /// <summary>
        /// Executes a SQL command and returns the results as a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to execute the command within, or null for no transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        DataTable ExecuteDataTable(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameterize = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a SQL command and returns a single scalar value of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">The type of the scalar value to return.</typeparam>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to execute the command within, or null for no transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>The scalar value of type <typeparamref name="T"/> returned by the query.</returns>
        T ExecuteScalar<T>(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes an action within a SQL transaction. The transaction is automatically committed on success or rolled back on failure.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="action">The action to execute within the transaction context.</param>
        /// <param name="isolationLevel">The isolation level for the transaction. Defaults to ReadCommitted.</param>
        void ExecuteInTransaction(
           string connectionString,
           Action<SqlConnection, SqlTransaction> action,
           IsolationLevel isolationLevel = IsolationLevel.ReadCommitted);

        /// <summary>
        /// Executes a function within a SQL transaction and returns a result. The transaction is automatically committed on success or rolled back on failure.
        /// </summary>
        /// <typeparam name="T">The type of the result returned by the function.</typeparam>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="action">The function to execute within the transaction context.</param>
        /// <param name="isolationLevel">The isolation level for the transaction. Defaults to ReadCommitted.</param>
        /// <returns>The result of type <typeparamref name="T"/> returned by the function.</returns>
        T ExecuteInTransaction<T>(
           string connectionString,
           Func<SqlConnection, SqlTransaction, T> action,
           IsolationLevel isolationLevel = IsolationLevel.ReadCommitted);

        /// <summary>
        /// Executes a SQL command that does not return results (INSERT, UPDATE, DELETE, etc.).
        /// </summary>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to execute the command within, or null for no transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to add parameters to the command.</param>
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
        /// Executes a SQL query and fills a <see cref="DataTable"/> with the results using a connection string.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text);

        /// <summary>
        /// Asynchronously executes a SQL query and fills a <see cref="DataTable"/> with the results using a connection string.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <param name="cancellationToken">Token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation, containing a <see cref="DataTable"/> with the query results.</returns>
        Task<DataTable> FillDataTableAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default);


    }


}
