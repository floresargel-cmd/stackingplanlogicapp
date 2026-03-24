using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides lookup operations for work orders, such as retrieving die number prefixes and PCS numbers,
    /// using SQL queries executed against the StackPlan database.
    /// </summary>
    public sealed class WorkOrderLookupService : IWorkOrderLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="WorkOrderLookupService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy to use for database operations.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if <paramref name="stackPlanConnectionString"/> or <paramref name="sqlExecutionStrategy"/> is null.
        /// </exception>
        public WorkOrderLookupService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

        /// <summary>
        /// Retrieves the die number prefix for a given job number and press server.
        /// </summary>
        /// <param name="jobNumber">The job number to look up (must contain a hyphen).</param>
        /// <param name="pressServer">The name of the press server.</param>
        /// <returns>
        /// The die number prefix if found; otherwise, <c>null</c> if the job number is invalid or not found.
        /// </returns>
        public string GetDieNumberPrefix(string jobNumber, string pressServer) {
            if (string.IsNullOrWhiteSpace(jobNumber) || !jobNumber.Contains("-"))
            {
                return null;
            }

            string sql = string.Format(
                WorkOrderLookupSqlScripts.SelectDieNumberPrefixTemplate,
                SanitizeServerName(pressServer));

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                sql,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@input", SqlDbType.VarChar, jobNumber, 50);
                });

            return table.Rows.Count > 0 ? Convert.ToString(table.Rows[0]["dienum"]) : null;
        }

        /// <summary>
        /// Retrieves the PCS number for a given job number and press server.
        /// </summary>
        /// <param name="jobNumber">The job number to look up (must contain a hyphen).</param>
        /// <param name="pressServer">The name of the press server.</param>
        /// <returns>
        /// The PCS number if found; otherwise, <c>null</c> if the job number is invalid or not found.
        /// </returns>
        public string GetPcsNum(string jobNumber, string pressServer) {
            if (string.IsNullOrWhiteSpace(jobNumber) || !jobNumber.Contains("-"))
            {
                return null;
            }

            string sql = string.Format(
                WorkOrderLookupSqlScripts.SelectPcsNumTemplate,
                SanitizeServerName(pressServer));

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                sql,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@input", SqlDbType.VarChar, jobNumber, 50);
                });

            return table.Rows.Count > 0 ? Convert.ToString(table.Rows[0]["PCS_NUM"]) : null;
        }

        /// <summary>
        /// Sanitizes the server name by escaping closing brackets to prevent SQL injection or formatting issues.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name.</returns>
        private static string SanitizeServerName(string serverName) {
            return (serverName ?? string.Empty).Replace("]", "]]");
        }
    }
}
