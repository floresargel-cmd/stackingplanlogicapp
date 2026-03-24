using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class ExtrusionLookupService : IExtrusionLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public ExtrusionLookupService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public ExtrusionJobInfo GetLatestStartedExtrusionJob(string serverName) {
            if (string.IsNullOrWhiteSpace(serverName))
            {
                throw new ArgumentException("Server name is required.", nameof(serverName));
            }

            string sql = string.Format(
                ExtrusionLookupSqlScripts.SelectLatestStartedExtrusionJobTemplate,
                SanitizeServerName(serverName));

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                sql,
                120);

            if (table.Rows.Count == 0)
            {
                _logger.Info($"No started extrusion job found for {serverName}.");
                return new ExtrusionJobInfo();
            }

            DataRow row = table.Rows[0];

            ExtrusionJobInfo result = new ExtrusionJobInfo
            {
                SoNum = row["soNum"] == DBNull.Value ? string.Empty : Convert.ToString(row["soNum"]),
                DieName = row["die_name"] == DBNull.Value ? string.Empty : Convert.ToString(row["die_name"]),
                Quantity = row["pcs_num"] == DBNull.Value ? string.Empty : Convert.ToString(row["pcs_num"]),
                TemperName = row["temper_name"] == DBNull.Value ? string.Empty : Convert.ToString(row["temper_name"])
            };

            _logger.Info($"Loaded latest started extrusion job for {serverName}. SONum={result.SoNum}");
            return result;
        }

        private static string SanitizeServerName(string serverName) {
            return serverName.Replace("]", "]]");
        }
    }
}
