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
    public sealed class GridDataLoaderService : IGridDataLoaderService
    {
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public GridDataLoaderService(
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public Task<DataTable> LoadAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds = 120,
            CancellationToken cancellationToken = default) {
            return LoadAsync(connectionString, sql, null, commandTimeoutSeconds, cancellationToken);
        }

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
