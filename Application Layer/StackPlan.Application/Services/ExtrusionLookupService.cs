using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides lookup operations related to extrusion jobs.
    /// </summary>
    public sealed class ExtrusionLookupService : IExtrusionLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ExtrusionLookupService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy to use for database operations.</param>
        /// <param name="logger">The logger instance for logging information and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if any of the constructor parameters are null.
        /// </exception>
        public ExtrusionLookupService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Retrieves the latest started extrusion job for the specified server.
        /// </summary>
        /// <param name="serverName">The name of the server to query for the latest started extrusion job.</param>
        /// <returns>
        /// An <see cref="ExtrusionJobInfo"/> object containing details of the latest started extrusion job,
        /// or an empty <see cref="ExtrusionJobInfo"/> if no job is found.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Thrown if <paramref name="serverName"/> is null, empty, or consists only of white-space characters.
        /// </exception>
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

        /// <summary>
        /// Sanitizes the server name to prevent SQL injection or formatting issues.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name.</returns>
        private static string SanitizeServerName(string serverName) {
            return serverName.Replace("]", "]]");
        }
    }
}
