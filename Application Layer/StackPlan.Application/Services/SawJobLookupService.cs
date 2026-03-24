using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides methods to retrieve current and previous SAW job information for a specified press server.
    /// Utilizes SQL execution strategies and logging for data access and traceability.
    /// </summary>
    public sealed class SawJobLookupService : ISawJobLookupService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SawJobLookupService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string for the EDW database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for running queries.</param>
        /// <param name="logger">The logger for logging information and errors.</param>
        /// <exception cref="ArgumentNullException">Thrown if any constructor argument is null.</exception>
        public SawJobLookupService(
            string edwConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Retrieves the current SAW job information for the specified press server.
        /// </summary>
        /// <param name="pressServerName">The name of the press server.</param>
        /// <returns>A <see cref="SawJobInfo"/> object containing the current SAW job details.</returns>
        public SawJobInfo GetCurrentSawJob(string pressServerName) {
            string sql = string.Format(
                SawJobLookupSqlScripts.SelectCurrentSawJobTemplate,
                SanitizeServerName(pressServerName));

            SawJobInfo result = ExecuteSingleSawJobQuery(sql);
            _logger.Info($"Loaded current SAW job for {pressServerName}.");
            return result;
        }

        /// <summary>
        /// Retrieves the previous SAW job information for the specified press server.
        /// </summary>
        /// <param name="pressServerName">The name of the press server.</param>
        /// <returns>A <see cref="SawJobInfo"/> object containing the previous SAW job details.</returns>
        public SawJobInfo GetPreviousSawJob(string pressServerName) {
            string sql = string.Format(
                SawJobLookupSqlScripts.SelectPreviousSawJobTemplate,
                SanitizeServerName(pressServerName));

            SawJobInfo result = ExecuteSingleSawJobQuery(sql);
            _logger.Info($"Loaded previous SAW job for {pressServerName}.");
            return result;
        }

        /// <summary>
        /// Executes a SQL query to retrieve a single SAW job record and maps it to a <see cref="SawJobInfo"/> object.
        /// </summary>
        /// <param name="sql">The SQL query to execute.</param>
        /// <returns>A <see cref="SawJobInfo"/> object with the job details, or an empty object if no data is found.</returns>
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

        /// <summary>
        /// Sanitizes the press server name for safe SQL usage.
        /// Throws an exception if the server name is null or whitespace.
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
