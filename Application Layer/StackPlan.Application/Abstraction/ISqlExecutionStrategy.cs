using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;


namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a strategy for executing SQL commands against a SQL Server database.
    /// Provides methods for executing queries, commands, and transactions with various return types.
    /// </summary>
    public interface ISqlExecutionStrategy
    {
        /// <summary>
        /// Executes a SQL query and returns the results as a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="connection">The SQL connection to use for execution.</param>
        /// <param name="transaction">The SQL transaction to execute within, or null for no transaction.</param>
        /// <param name="sql">The SQL query or stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        DataTable ExecuteDataTable(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameterize = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a SQL query and returns the first column of the first row as a scalar value.
        /// </summary>
        /// <typeparam name="T">The type to cast the scalar result to.</typeparam>
        /// <param name="connection">The SQL connection to use for execution.</param>
        /// <param name="transaction">The SQL transaction to execute within, or null for no transaction.</param>
        /// <param name="sql">The SQL query or stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>The scalar value cast to type <typeparamref name="T"/>.</returns>
        T ExecuteScalar<T>(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes an action within a SQL transaction, automatically managing connection and transaction lifecycle.
        /// </summary>
        /// <param name="connectionString">The connection string to create the SQL connection.</param>
        /// <param name="action">The action to execute within the transaction.</param>
        /// <param name="isolationLevel">The transaction isolation level. Defaults to <see cref="IsolationLevel.ReadCommitted"/>.</param>
        void ExecuteInTransaction(
           string connectionString,
           Action<SqlConnection, SqlTransaction> action,
           IsolationLevel isolationLevel = IsolationLevel.ReadCommitted);

        /// <summary>
        /// Executes a function within a SQL transaction and returns a result, automatically managing connection and transaction lifecycle.
        /// </summary>
        /// <typeparam name="T">The return type of the function.</typeparam>
        /// <param name="connectionString">The connection string to create the SQL connection.</param>
        /// <param name="action">The function to execute within the transaction.</param>
        /// <param name="isolationLevel">The transaction isolation level. Defaults to <see cref="IsolationLevel.ReadCommitted"/>.</param>
        /// <returns>The result of type <typeparamref name="T"/> returned by the function.</returns>
        T ExecuteInTransaction<T>(
           string connectionString,
           Func<SqlConnection, SqlTransaction, T> action,
           IsolationLevel isolationLevel = IsolationLevel.ReadCommitted);

        /// <summary>
        /// Executes a SQL command that does not return a result set (INSERT, UPDATE, DELETE, etc.).
        /// </summary>
        /// <param name="connection">The SQL connection to use for execution.</param>
        /// <param name="transaction">The SQL transaction to execute within, or null for no transaction.</param>
        /// <param name="sql">The SQL command or stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">Optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>The number of rows affected by the command.</returns>
        int ExecuteNonQuery(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text);

        /// <summary>
        /// Fills and returns a <see cref="DataTable"/> by executing a SQL query, managing the connection lifecycle.
        /// </summary>
        /// <param name="connectionString">The connection string to create the SQL connection.</param>
        /// <param name="sql">The SQL query or stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text);

        /// <summary>
        /// Asynchronously fills and returns a <see cref="DataTable"/> by executing a SQL query, managing the connection lifecycle.
        /// </summary>
        /// <param name="connectionString">The connection string to create the SQL connection.</param>
        /// <param name="sql">The SQL query or stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">Optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <param name="cancellationToken">A cancellation token to cancel the asynchronous operation.</param>
        /// <returns>A task representing the asynchronous operation, containing a <see cref="DataTable"/> with the query results.</returns>
        Task<DataTable> FillDataTableAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default);
    }


}
