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
    public sealed class LayerLookupService : ILayerLookupService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public LayerLookupService(
            string edwConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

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

        private static string SanitizeServerName(string serverName) {
            return string.IsNullOrWhiteSpace(serverName)
                ? throw new ArgumentException("Press server name is required.", nameof(serverName))
                : serverName.Replace("]", "]]");
        }
    }
}
