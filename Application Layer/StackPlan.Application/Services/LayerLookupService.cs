using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Collections.Generic;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides layer lookup operations for retrieving piece count summaries from the EDW database.
    /// This service handles data retrieval and transformation for layer-based stacking plan queries.
    /// </summary>
    /// <remarks>
    /// This service is thread-safe as all dependencies are immutable after construction.
    /// The service executes SQL queries against the Enterprise Data Warehouse (EDW) database
    /// to retrieve aggregated piece count data grouped by layer for specific basket identifiers.
    /// <para>
    /// <strong>Usage Example:</strong>
    /// <code>
    /// var service = new LayerLookupService(connectionString, sqlStrategy, logger);
    /// var results = service.GetLayerPcsSums("PRESS_SERVER_01", "BASKET123", "5");
    /// </code>
    /// </para>
    /// </remarks>
    /// <seealso cref="ILayerLookupService"/>
    /// <seealso cref="LayerPcsSummary"/>
    public sealed class LayerLookupService : ILayerLookupService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="LayerLookupService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string for the EDW (Enterprise Data Warehouse) database.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and retrieving data.</param>
        /// <param name="logger">The logger for recording operational information and diagnostics.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="edwConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
        /// </exception>
        public LayerLookupService(
            string edwConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Retrieves layer piece count summaries for a specific basket and layer from the press server database.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query. Cannot be null or whitespace.</param>
        /// <param name="basketIdText">The basket identifier as text. Returns empty results if null or whitespace.</param>
        /// <param name="layerIdText">The layer identifier as text. Must be parseable as an integer; otherwise, returns empty results.</param>
        /// <returns>
        /// A read-only list of <see cref="LayerPcsSummary"/> objects containing layer and piece count data.
        /// Returns an empty list if input validation fails or no data is found.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="pressServerName"/> is null or whitespace during the sanitization process.
        /// </exception>
        /// <remarks>
        /// <para>
        /// The method performs the following operations in sequence:
        /// </para>
        /// <list type="number">
        /// <item><description>Validates that the basket ID is not null or whitespace</description></item>
        /// <item><description>Validates that the layer ID can be parsed as a valid integer</description></item>
        /// <item><description>Sanitizes the press server name to prevent SQL injection attacks</description></item>
        /// <item><description>Executes a parameterized SQL query with a 120-second timeout against the EDW database</description></item>
        /// <item><description>Maps database results to <see cref="LayerPcsSummary"/> domain models</description></item>
        /// <item><description>Logs the count of retrieved records for diagnostic purposes</description></item>
        /// </list>
        /// <para>
        /// <strong>Performance Considerations:</strong> This method uses a 120-second command timeout 
        /// to accommodate potentially large result sets from the EDW database.
        /// </para>
        /// <para>
        /// <strong>Data Mapping:</strong> Database NULL values for layer and SumPCS columns are converted to 0.
        /// </para>
        /// </remarks>
        /// <seealso cref="SanitizeServerName(string)"/>
        /// <seealso cref="LayerPcsSummary"/>
        public IReadOnlyList<LayerPcsSummary> GetLayerPcsSums(
            string pressServerName,
            string basketIdText,
            string layerIdText) {
            if (string.IsNullOrWhiteSpace(basketIdText))
            {
                return Array.Empty<LayerPcsSummary>();
            }

            if (!int.TryParse(layerIdText?.Trim(), out int layerId))
            {
                return Array.Empty<LayerPcsSummary>();
            }

            string sql = string.Format(
                LayerLookupSqlScripts.SelectLayerPcsSumsTemplate,
                SanitizeServerName(pressServerName));

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _edwConnectionString,
                sql,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@basketId", SqlDbType.VarChar, basketIdText.Trim(), 50);
                    SqlParameterMapper.Add(parameters, "@layerId", SqlDbType.Int, layerId);
                });

            List<LayerPcsSummary> results = new List<LayerPcsSummary>();

            foreach (DataRow row in table.Rows)
            {
                results.Add(new LayerPcsSummary
                {
                    Layer = row["layer"] != DBNull.Value ? Convert.ToInt32(row["layer"]) : 0,
                    SumPcs = row["SumPCS"] != DBNull.Value ? Convert.ToInt32(row["SumPCS"]) : 0
                });
            }

            _logger.Info($"Loaded {results.Count} layer PCS rows for {pressServerName}.");
            return results;
        }

        /// <summary>
        /// Sanitizes a server name to prevent SQL injection by escaping square bracket characters.
        /// </summary>
        /// <param name="serverName">The server name to sanitize. Cannot be null or whitespace.</param>
        /// <returns>
        /// The sanitized server name with properly escaped square brackets suitable for use in SQL Server 
        /// delimited identifiers.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="serverName"/> is null, empty, or contains only whitespace characters.
        /// </exception>
        /// <remarks>
        /// <para>
        /// This method implements SQL Server's bracket escaping rules by replacing all occurrences of "]" 
        /// with "]]" to properly escape brackets in delimited identifiers. This prevents potential SQL 
        /// injection attacks when the server name is incorporated into dynamic SQL queries.
        /// </para>
        /// <para>
        /// <strong>Example:</strong> The server name "SERVER[TEST]" is sanitized to "SERVER[TEST]]".
        /// </para>
        /// <para>
        /// <strong>Security:</strong> This method is a critical security control for preventing SQL 
        /// injection when dynamic server names are used in query construction.
        /// </para>
        /// </remarks>
        private static string SanitizeServerName(string serverName) {
            return string.IsNullOrWhiteSpace(serverName)
                ? throw new ArgumentException("Press server name is required.", nameof(serverName))
                : serverName.Replace("]", "]]");
        }
    }
}
