using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service for retrieving SAW job information from the enterprise data warehouse.
    /// Provides functionality to query current and previous SAW jobs for specific press servers.
    /// </summary>
    public sealed class SawJobLookupService : ISawJobLookupService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SawJobLookupService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string to the enterprise data warehouse.</param>
        /// <param name="sqlExecutionStrategy">The strategy used to execute SQL queries.</param>
        /// <param name="logger">The logger instance for logging operations.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="edwConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
        /// </exception>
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
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>
        /// A <see cref="SawJobInfo"/> object containing the current SAW job details, 
        /// or an empty <see cref="SawJobInfo"/> if no job is found.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="pressServerName"/> is null, empty, or whitespace.
        /// </exception>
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
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>
        /// A <see cref="SawJobInfo"/> object containing the previous SAW job details, 
        /// or an empty <see cref="SawJobInfo"/> if no job is found.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="pressServerName"/> is null, empty, or whitespace.
        /// </exception>
        public SawJobInfo GetPreviousSawJob(string pressServerName) {
            string sql = string.Format(
                SawJobLookupSqlScripts.SelectPreviousSawJobTemplate,
                SanitizeServerName(pressServerName));

            SawJobInfo result = ExecuteSingleSawJobQuery(sql);
            _logger.Info($"Loaded previous SAW job for {pressServerName}.");
            return result;
        }

        /// <summary>
        /// Executes a SQL query and maps the first result to a <see cref="SawJobInfo"/> object.
        /// </summary>
        /// <param name="sql">The SQL query to execute.</param>
        /// <returns>
        /// A <see cref="SawJobInfo"/> object populated from the first row of the query results, 
        /// or an empty <see cref="SawJobInfo"/> if no results are returned.
        /// </returns>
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
        /// Sanitizes the server name for safe use in SQL queries by escaping special characters.
        /// Specifically escapes closing brackets to prevent SQL injection.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name with closing brackets escaped.</returns>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="serverName"/> is null, empty, or whitespace.
        /// </exception>
        private static string SanitizeServerName(string serverName) {
            return string.IsNullOrWhiteSpace(serverName)
                ? throw new ArgumentException("Press server name is required.", nameof(serverName))
                : serverName.Replace("]", "]]");
        }
    }
}
