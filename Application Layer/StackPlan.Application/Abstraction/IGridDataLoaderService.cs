using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for loading data from SQL Server databases into DataTable objects.
    /// Supports direct SQL execution and linked server queries with optional parameterization.
    /// </summary>
    public interface IGridDataLoaderService
    {
        /// <summary>
        /// Asynchronously loads data from a SQL Server database using the specified SQL query.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a DataTable with the query results.</returns>
        Task<DataTable> LoadAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously loads data from a SQL Server database using the specified SQL query with parameterization support.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database.</param>
        /// <param name="sql">The SQL query to execute, which may contain parameter placeholders.</param>
        /// <param name="parameterize">An action delegate to configure SQL parameters for the query.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a DataTable with the query results.</returns>
        Task<DataTable> LoadAsync(
            string connectionString,
            string sql,
            Action<SqlParameterCollection> parameterize,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously loads data from a linked SQL Server using the specified SQL query.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database that has the linked server configured.</param>
        /// <param name="linkedServerName">The name of the linked server to query.</param>
        /// <param name="sql">The SQL query to execute on the linked server.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a DataTable with the query results.</returns>
        Task<DataTable> LoadFromLinkedServerAsync(
            string connectionString,
            string linkedServerName,
            string sql,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously loads data from a linked SQL Server using the specified SQL query with parameterization support.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database that has the linked server configured.</param>
        /// <param name="linkedServerName">The name of the linked server to query.</param>
        /// <param name="sql">The SQL query to execute on the linked server, which may contain parameter placeholders.</param>
        /// <param name="parameterize">An action delegate to configure SQL parameters for the query.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a DataTable with the query results.</returns>
        Task<DataTable> LoadFromLinkedServerAsync(
            string connectionString,
            string linkedServerName,
            string sql,
            Action<SqlParameterCollection> parameterize,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);
    }

}
