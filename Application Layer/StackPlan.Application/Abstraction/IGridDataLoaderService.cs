using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines methods for asynchronously loading data into a <see cref="DataTable"/> from SQL Server databases,
    /// including support for linked servers and parameterized queries.
    /// </summary>
    public interface IGridDataLoaderService
    {
        /// <summary>
        /// Asynchronously loads data from a SQL Server database using the specified SQL query.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Defaults to 120 seconds.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the loaded <see cref="DataTable"/>.</returns>
        Task<DataTable> LoadAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously loads data from a linked server using the specified SQL query.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database.</param>
        /// <param name="linkedServerName">The name of the linked server to query.</param>
        /// <param name="sql">The SQL query to execute on the linked server.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Defaults to 120 seconds.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the loaded <see cref="DataTable"/>.</returns>
        Task<DataTable> LoadFromLinkedServerAsync(
            string connectionString,
            string linkedServerName,
            string sql,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously loads data from a linked server using a parameterized SQL query.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database.</param>
        /// <param name="linkedServerName">The name of the linked server to query.</param>
        /// <param name="sql">The parameterized SQL query to execute on the linked server.</param>
        /// <param name="parameterize">An action to configure the <see cref="SqlParameterCollection"/> for the query.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Defaults to 120 seconds.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the loaded <see cref="DataTable"/>.</returns>
        Task<DataTable> LoadFromLinkedServerAsync(
            string connectionString,
            string linkedServerName,
            string sql,
            Action<SqlParameterCollection> parameterize,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default);
    }
}
