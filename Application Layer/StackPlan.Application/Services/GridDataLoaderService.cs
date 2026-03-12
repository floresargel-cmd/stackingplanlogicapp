using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Common.Infrasctructure.Utilities;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality to load grid data from SQL Server databases, including support for linked servers.
    /// </summary>
    public sealed class GridDataLoaderService : IGridDataLoaderService
    {
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="GridDataLoaderService"/> class.
        /// </summary>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy used to execute database commands.</param>
        /// <param name="logger">The logger used to log information and errors.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="sqlExecutionStrategy"/> or <paramref name="logger"/> is null.</exception>
        public GridDataLoaderService(
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Asynchronously loads grid data from a SQL Server database.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> or <paramref name="sql"/> is null or whitespace.</exception>
        public Task<DataTable> LoadAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default) {
            return LoadAsync(connectionString, sql, null, commandTimeoutSeconds, cancellationToken);
        }

        /// <summary>
        /// Asynchronously loads grid data from a SQL Server database with optional parameterization.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="parameterize">An optional action to add SQL parameters to the command.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> or <paramref name="sql"/> is null or whitespace.</exception>
        public async Task<DataTable> LoadAsync(
            string connectionString,
            string sql,
            Action<SqlParameterCollection> parameterize,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default) {
            ValidateArguments(connectionString, sql);

            DataTable table = await _sqlExecutionStrategy.FillDataTableAsync(
                connectionString,
                sql,
                commandTimeoutSeconds,
                parameterize,
                CommandType.Text,
                cancellationToken).ConfigureAwait(false);

            _logger.Info("Grid data loaded successfully.");

            return table;
        }

        /// <summary>
        /// Asynchronously loads grid data from a linked SQL Server.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database.</param>
        /// <param name="linkedServerName">The name of the linked server.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/>, <paramref name="sql"/>, or <paramref name="linkedServerName"/> is null or whitespace.</exception>
        public Task<DataTable> LoadFromLinkedServerAsync(
            string connectionString,
            string linkedServerName,
            string sql,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default) {
            return LoadFromLinkedServerAsync(
                connectionString,
                linkedServerName,
                sql,
                null,
                commandTimeoutSeconds,
                cancellationToken);
        }

        /// <summary>
        /// Asynchronously loads grid data from a linked SQL Server with optional parameterization.
        /// This method validates that the linked server exists and is accessible before executing the query.
        /// </summary>
        /// <param name="connectionString">The connection string to the SQL Server database.</param>
        /// <param name="linkedServerName">The name of the linked server.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <param name="parameterize">An optional action to add SQL parameters to the command.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds. Default is 120 seconds.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/>, <paramref name="sql"/>, or <paramref name="linkedServerName"/> is null or whitespace.</exception>
        public async Task<DataTable> LoadFromLinkedServerAsync(
            string connectionString,
            string linkedServerName,
            string sql,
            Action<SqlParameterCollection> parameterize,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default) {
            ValidateArguments(connectionString, sql);

            if (string.IsNullOrWhiteSpace(linkedServerName))
            {
                throw new ArgumentException("Linked server name is required.", nameof(linkedServerName));
            }

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                LinkedServerValidator.EnsureLinkedServerExists(
                    connection,
                    null,
                    linkedServerName);

                await EnsureLinkedServerCommunicationAsync(
                    connection,
                    linkedServerName,
                    cancellationToken).ConfigureAwait(false);
            }

            DataTable table = await _sqlExecutionStrategy.FillDataTableAsync(
                connectionString,
                sql,
                commandTimeoutSeconds,
                parameterize,
                CommandType.Text,
                cancellationToken).ConfigureAwait(false);

            _logger.Info($"Grid data loaded successfully from linked server '{linkedServerName}'.");

            return table;
        }

        /// <summary>
        /// Validates that the connection string and SQL query are not null or whitespace.
        /// </summary>
        /// <param name="connectionString">The connection string to validate.</param>
        /// <param name="sql">The SQL query to validate.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> or <paramref name="sql"/> is null or whitespace.</exception>
        private static void ValidateArguments(string connectionString, string sql) {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new ArgumentException("SQL is required.", nameof(sql));
            }
        }

        /// <summary>
        /// Asynchronously ensures that communication with the linked server is possible by executing a test query.
        /// </summary>
        /// <param name="connection">The open SQL connection to use.</param>
        /// <param name="linkedServerName">The name of the linked server to test.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private static async Task EnsureLinkedServerCommunicationAsync(
            SqlConnection connection,
            string linkedServerName,
            CancellationToken cancellationToken) {
            string sanitizedName = linkedServerName.Replace("]", "]]");
            string sql = $"SELECT TOP (1) 1 FROM [{sanitizedName}].[master].[sys].[databases];";

            _ = await SqlCommandHelper.ExecuteScalarAsync<int>(
                connection,
                null,
                sql,
                60,
                null,
                CommandType.Text,
                cancellationToken).ConfigureAwait(false);
        }
    }
}
