using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Collections.Generic;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides layer lookup operations for retrieving piece count summaries from the EDW database.
    /// This service handles data retrieval and transformation for layer-based stacking plan queries.
    /// </summary>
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
        /// Returns an empty list if input validation fails.
        /// </returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="pressServerName"/> is null or whitespace.</exception>
        /// <remarks>
        /// The method performs the following operations:
        /// <list type="number">
        /// <item>Validates basket ID and layer ID inputs</item>
        /// <item>Sanitizes the press server name to prevent SQL injection</item>
        /// <item>Executes a parameterized SQL query with a 120-second timeout</item>
        /// <item>Maps database results to domain models</item>
        /// <item>Logs the count of retrieved records</item>
        /// </list>
        /// </remarks>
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
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name with escaped square brackets.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="serverName"/> is null or whitespace.</exception>
        /// <remarks>
        /// This method replaces all occurrences of "]" with "]]" to properly escape brackets in SQL Server 
        /// delimited identifiers, preventing potential SQL injection attacks when the server name is used 
        /// in dynamic SQL queries.
        /// </remarks>
        private static string SanitizeServerName(string serverName) {
            return string.IsNullOrWhiteSpace(serverName)
                ? throw new ArgumentException("Press server name is required.", nameof(serverName))
                : serverName.Replace("]", "]]");
        }
    }
}
