using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides services for retrieving extrusion job information from the database.
    /// This service is responsible for querying and mapping extrusion job data.
    /// </summary>
    public sealed class ExtrusionLookupService : IExtrusionLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ExtrusionLookupService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for accessing stack plan data.</param>
        /// <param name="sqlExecutionStrategy">The strategy used for executing SQL commands against the database.</param>
        /// <param name="logger">The logger instance for recording operational information and diagnostics.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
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
        /// Retrieves the latest started extrusion job information for the specified server.
        /// </summary>
        /// <param name="serverName">The name of the server to query for extrusion job information.</param>
        /// <returns>
        /// An <see cref="ExtrusionJobInfo"/> object containing the job details if found; 
        /// otherwise, an empty <see cref="ExtrusionJobInfo"/> object.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="serverName"/> is null, empty, or consists only of white-space characters.
        /// </exception>
        /// <remarks>
        /// This method executes a SQL query with a 120-second timeout to retrieve the most recent 
        /// started extrusion job. The server name is sanitized before being used in the query to prevent 
        /// SQL injection. Results are logged for diagnostic purposes.
        /// </remarks>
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
        /// Sanitizes the server name by escaping closing square brackets to prevent SQL injection.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name with closing square brackets escaped.</returns>
        /// <remarks>
        /// This method escapes closing square brackets (]) by replacing them with ]] to safely 
        /// use the server name in SQL Server linked server queries or delimited identifiers.
        /// </remarks>
        private static string SanitizeServerName(string serverName) {
            return serverName.Replace("]", "]]");
        }
    }
}
