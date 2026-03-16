using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides lookup operations against the StackPlan database for work order related values.
    /// </summary>
    /// <remarks>
    /// This service uses <see cref="ISqlExecutionStrategy"/> to execute parameterized SQL
    /// templates defined in <see cref="WorkOrderLookupSqlScripts"/>. Methods return <c>null</c>
    /// when input validation fails or when no result is found.
    /// </remarks>
    public sealed class WorkOrderLookupService : IWorkOrderLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="WorkOrderLookupService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">Connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">Execution strategy used to run SQL and map parameters.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if <paramref name="stackPlanConnectionString"/> or <paramref name="sqlExecutionStrategy"/> is <c>null</c>.
        /// </exception>
        public WorkOrderLookupService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

        /// <summary>
        /// Retrieves the die number prefix associated with the specified job number.
        /// </summary>
        /// <param name="jobNumber">Work order job number. Must be non-empty and contain a hyphen ('-').</param>
        /// <param name="pressServer">
        /// Optional press server name used to compose the target SQL query. The value is sanitized
        /// to escape any ']' characters before it is injected into the SQL template.
        /// </param>
        /// <returns>
        /// The die number prefix (value from column <c>dienum</c>) if found; otherwise <c>null</c>.
        /// Returns <c>null</c> immediately when <paramref name="jobNumber"/> is null/whitespace or does not contain a hyphen.
        /// </returns>
        /// <remarks>
        /// The method composes SQL from <see cref="WorkOrderLookupSqlScripts.SelectDieNumberPrefixTemplate"/>,
        /// substitutes the sanitized server name, and executes the query with a 120 second timeout.
        /// The <paramref name="jobNumber"/> is passed as a parameter named <c>@input</c> (SqlDbType.VarChar, length 50).
        /// </remarks>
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
        /// Retrieves the pieces number (PCS_NUM) associated with the specified job number.
        /// </summary>
        /// <param name="jobNumber">Work order job number. Must be non-empty and contain a hyphen ('-').</param>
        /// <param name="pressServer">
        /// Optional press server name used to compose the target SQL query. The value is sanitized
        /// to escape any ']' characters before it is injected into the SQL template.
        /// </param>
        /// <returns>
        /// The pieces number (value from column <c>PCS_NUM</c>) if found; otherwise <c>null</c>.
        /// Returns <c>null</c> immediately when <paramref name="jobNumber"/> is null/whitespace or does not contain a hyphen.
        /// </returns>
        /// <remarks>
        /// The method composes SQL from <see cref="WorkOrderLookupSqlScripts.SelectPcsNumTemplate"/>,
        /// substitutes the sanitized server name, and executes the query with a 120 second timeout.
        /// The <paramref name="jobNumber"/> is passed as a parameter named <c>@input</c> (SqlDbType.VarChar, length 50).
        /// </remarks>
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
        /// Escapes any closing bracket (']') characters in a server name so it is safe to use
        /// in SQL bracket-delimited identifiers.
        /// </summary>
        /// <param name="serverName">Server name to sanitize; may be <c>null</c>.</param>
        /// <returns>A sanitized server name with each <c>']'</c> replaced by <c>']]'</c>. Null is treated as empty string.</returns>
        private static string SanitizeServerName(string serverName) {
            return (serverName ?? string.Empty).Replace("]", "]]");
        }
    }
}
