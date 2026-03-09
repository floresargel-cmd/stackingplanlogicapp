using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides lookup services for work order related data from StackPlan and EDW databases.
    /// </summary>
    public sealed class WorkOrderLookupService : IWorkOrderLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="WorkOrderLookupService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="edwConnectionString">The connection string for the EDW (Enterprise Data Warehouse) database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for database operations.</param>
        /// <exception cref="ArgumentNullException">Thrown when any of the parameters is null.</exception>
        public WorkOrderLookupService(
            string stackPlanConnectionString,
            string edwConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

        /// <summary>
        /// Retrieves the die number prefix associated with the specified job number from the press server.
        /// </summary>
        /// <param name="jobNumber">The job number to look up. Must contain a hyphen character.</param>
        /// <param name="pressServer">The name of the press server to query.</param>
        /// <returns>
        /// The die number prefix if found; otherwise, <c>null</c>.
        /// Returns <c>null</c> if the job number is null, empty, whitespace, or doesn't contain a hyphen.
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
        /// Retrieves the PCS number associated with the specified job number from the press server.
        /// </summary>
        /// <param name="jobNumber">The job number to look up. Must contain a hyphen character.</param>
        /// <param name="pressServer">The name of the press server to query.</param>
        /// <returns>
        /// The PCS number if found; otherwise, <c>null</c>.
        /// Returns <c>null</c> if the job number is null, empty, whitespace, or doesn't contain a hyphen.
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
        /// Retrieves the temper name associated with the specified job number from the EDW database.
        /// </summary>
        /// <param name="jobNumber">
        /// The job number to look up. Must be in the format "part1-part2-part3" where part3 is an integer lot number.
        /// </param>
        /// <param name="pressServer">The name of the press server to query.</param>
        /// <returns>
        /// The temper name if found; otherwise, <c>null</c>.
        /// Returns <c>null</c> if the job number is invalid, doesn't have at least 3 parts separated by hyphens,
        /// or if the third part cannot be parsed as an integer.
        /// </returns>
        public string GetTemperName(string jobNumber, string pressServer) {
            if (string.IsNullOrWhiteSpace(jobNumber))
            {
                return null;
            }

            string[] parts = jobNumber.Trim().Split('-');
            if (parts.Length < 3)
            {
                return null;
            }

            string woItem = $"{parts[0]}-{parts[1]}";
            if (!int.TryParse(parts[2], out int woLot))
            {
                return null;
            }

            string sql = string.Format(
                WorkOrderLookupSqlScripts.SelectTemperNameTemplate,
                SanitizeServerName(pressServer));

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _edwConnectionString,
                sql,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@woItem", SqlDbType.VarChar, woItem, 50);
                    SqlParameterMapper.Add(parameters, "@woLot", SqlDbType.Int, woLot);
                });

            return table.Rows.Count > 0 ? Convert.ToString(table.Rows[0]["TemperName"]) : null;
        }

        /// <summary>
        /// Sanitizes a server name by escaping closing square brackets to prevent SQL injection.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>
        /// The sanitized server name with all ']' characters replaced with ']]'.
        /// Returns an empty string if the server name is null.
        /// </returns>
        private static string SanitizeServerName(string serverName) {
            return (serverName ?? string.Empty).Replace("]", "]]");
        }
    }
}
