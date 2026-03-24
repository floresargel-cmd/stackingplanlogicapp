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
    /// Provides lookup operations related to layer PCS (pieces) summaries.
    /// </summary>
    public sealed class LayerLookupService : ILayerLookupService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="LayerLookupService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string for the EDW database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy to use for database operations.</param>
        /// <param name="logger">The logger instance for logging information and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if any of the constructor parameters are null.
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
        /// Retrieves a summary of PCS (pieces) for a specific layer and basket from the database.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <param name="basketIdText">The basket identifier as a string.</param>
        /// <param name="layerIdText">The layer identifier as a string.</param>
        /// <returns>
        /// A read-only list of <see cref="LayerPcsSummary"/> objects containing the layer and sum of pieces.
        /// Returns an empty list if input is invalid or no data is found.
        /// </returns>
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
        /// Sanitizes the server name to prevent SQL injection or formatting issues.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name.</returns>
        /// <exception cref="ArgumentException">Thrown if the server name is null or whitespace.</exception>
        private static string SanitizeServerName(string serverName) {
            return string.IsNullOrWhiteSpace(serverName)
                ? throw new ArgumentException("Press server name is required.", nameof(serverName))
                : serverName.Replace("]", "]]");
        }
    }
}
