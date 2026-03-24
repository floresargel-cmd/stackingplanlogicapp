using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class SawJobLookupService : ISawJobLookupService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public SawJobLookupService(
            string edwConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public SawJobInfo GetCurrentSawJob(string pressServerName) {
            string sql = string.Format(
                SawJobLookupSqlScripts.SelectCurrentSawJobTemplate,
                SanitizeServerName(pressServerName));

            SawJobInfo result = ExecuteSingleSawJobQuery(sql);
            _logger.Info($"Loaded current SAW job for {pressServerName}.");
            return result;
        }

        public SawJobInfo GetPreviousSawJob(string pressServerName) {
            string sql = string.Format(
                SawJobLookupSqlScripts.SelectPreviousSawJobTemplate,
                SanitizeServerName(pressServerName));

            SawJobInfo result = ExecuteSingleSawJobQuery(sql);
            _logger.Info($"Loaded previous SAW job for {pressServerName}.");
            return result;
        }

        private SawJobInfo ExecuteSingleSawJobQuery(string sql) {
            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _edwConnectionString,
                sql,
                120);

            if (table.Rows.Count == 0)
            {
                return new SawJobInfo();
            }

            DataRow row = table.Rows[0];

            return new SawJobInfo
            {
                Die = row["DIE"] == DBNull.Value ? string.Empty : Convert.ToString(row["DIE"]),
                SoNum = row["SONUM"] == DBNull.Value ? string.Empty : Convert.ToString(row["SONUM"]),
                PcsNum = row["PCS_NUM"] == DBNull.Value ? string.Empty : Convert.ToString(row["PCS_NUM"]),
                Temper = row["Temper"] == DBNull.Value ? string.Empty : Convert.ToString(row["Temper"])
            };
        }

        private static string SanitizeServerName(string serverName) {
            return string.IsNullOrWhiteSpace(serverName)
                ? throw new ArgumentException("Press server name is required.", nameof(serverName))
                : serverName.Replace("]", "]]");
        }
    }
}
