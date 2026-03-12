using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Provides asynchronous data loading operations for retrieving data from SQL Server databases
    /// and linked servers into DataTable objects.
    /// </summary>
    public interface IGridDataLoaderService
    {
        /// <summary>
        /// Asynchronously loads data from a SQL Server database into a DataTable.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database.</param>
        /// <param name="sql">The SQL query or stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a DataTable with the query results.</returns>
        Task<DataTable> LoadAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously loads data from a SQL Server linked server into a DataTable.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database that has the linked server configured.</param>
        /// <param name="linkedServerName">The name of the linked server to query.</param>
        /// <param name="sql">The SQL query to execute on the linked server.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a DataTable with the query results.</returns>
        Task<DataTable> LoadFromLinkedServerAsync(
            string connectionString,
            string linkedServerName,
            string sql,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously loads data from a SQL Server linked server into a DataTable with parameterized query support.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database that has the linked server configured.</param>
        /// <param name="linkedServerName">The name of the linked server to query.</param>
        /// <param name="sql">The SQL query to execute on the linked server.</param>
        /// <param name="parameterize">An action delegate to configure SQL parameters for the query.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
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
