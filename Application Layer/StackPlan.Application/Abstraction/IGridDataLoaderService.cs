using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Provides asynchronous data loading capabilities for grid data from SQL databases.
    /// Supports direct database queries and linked server queries with optional parameterization.
    /// </summary>
    public interface IGridDataLoaderService
    {
        /// <summary>
        /// Asynchronously loads data from a SQL query into a DataTable.
        /// </summary>
        /// <param name="connectionString">The database connection string.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the loaded DataTable.</returns>
        Task<DataTable> LoadAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously loads data from a parameterized SQL query into a DataTable.
        /// </summary>
        /// <param name="connectionString">The database connection string.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="parameterize">An action to configure SQL parameters for the query.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the loaded DataTable.</returns>
        Task<DataTable> LoadAsync(
            string connectionString,
            string sql,
            Action<SqlParameterCollection> parameterize,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously loads data from a SQL query executed on a linked server into a DataTable.
        /// </summary>
        /// <param name="connectionString">The database connection string.</param>
        /// <param name="linkedServerName">The name of the linked server to query.</param>
        /// <param name="sql">The SQL query to execute on the linked server.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the loaded DataTable.</returns>
        Task<DataTable> LoadFromLinkedServerAsync(
            string connectionString,
            string linkedServerName,
            string sql,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously loads data from a parameterized SQL query executed on a linked server into a DataTable.
        /// </summary>
        /// <param name="connectionString">The database connection string.</param>
        /// <param name="linkedServerName">The name of the linked server to query.</param>
        /// <param name="sql">The SQL query to execute on the linked server.</param>
        /// <param name="parameterize">An action to configure SQL parameters for the query.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the loaded DataTable.</returns>
        Task<DataTable> LoadFromLinkedServerAsync(
            string connectionString,
            string linkedServerName,
            string sql,
            Action<SqlParameterCollection> parameterize,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);
    }

}
