using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides lookup services for work order related data from StackPlan and EDW databases.
    /// </summary>
    /// <remarks>
    /// This service acts as a data access layer for retrieving work order related information
    /// from multiple database sources. It uses parameterized SQL queries to prevent SQL injection
    /// and implements connection string management for both StackPlan and EDW databases.
    /// <para>
    /// All database operations are executed through the injected <see cref="ISqlExecutionStrategy"/>
    /// which provides consistent error handling and connection management.
    /// </para>
    /// </remarks>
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
        /// <remarks>
        /// This constructor validates all dependencies and will fail fast if any required parameter is null.
        /// Connection strings should be properly configured in the application configuration before injection.
        /// </remarks>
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
        /// <remarks>
        /// This method queries the StackPlan database using a 120-second timeout.
        /// The job number is validated to ensure it contains a hyphen before executing the query.
        /// The press server name is sanitized to prevent SQL injection attacks.
        /// </remarks>
        /// <example>
        /// <code>
        /// var service = new WorkOrderLookupService(stackPlanConn, edwConn, sqlStrategy);
        /// string diePrefix = service.GetDieNumberPrefix("ABC-123-456", "PressServer1");
        /// // Returns the die number prefix or null if not found
        /// </code>
        /// </example>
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
        /// <remarks>
        /// This method queries the StackPlan database using a 120-second timeout.
        /// The job number must contain at least one hyphen to be considered valid.
        /// The press server name is sanitized to prevent SQL injection through dynamic SQL construction.
        /// </remarks>
        /// <example>
        /// <code>
        /// var service = new WorkOrderLookupService(stackPlanConn, edwConn, sqlStrategy);
        /// string pcsNumber = service.GetPcsNum("ABC-123-456", "PressServer1");
        /// if (pcsNumber != null)
        /// {
        ///     // Process PCS number
        /// }
        /// </code>
        /// </example>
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
        /// <remarks>
        /// This method queries the EDW (Enterprise Data Warehouse) database using a 120-second timeout.
        /// The job number is parsed to extract the work order item (first two parts) and lot number (third part).
        /// <para>
        /// The job number format is strictly validated:
        /// - Must have at least 3 parts separated by hyphens
        /// - The third part must be a valid integer
        /// </para>
        /// </remarks>
        /// <example>
        /// <code>
        /// var service = new WorkOrderLookupService(stackPlanConn, edwConn, sqlStrategy);
        /// string temperName = service.GetTemperName("WO-001-123", "PressServer1");
        /// // Returns the temper name for work order item "WO-001" and lot 123
        /// </code>
        /// </example>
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
        /// <remarks>
        /// This method is essential for security when the server name is used in dynamic SQL construction.
        /// In SQL Server, square brackets are used to delimit identifiers. A closing bracket must be
        /// escaped by doubling it (']' becomes ']]') to prevent breaking out of the identifier context.
        /// </remarks>
        private static string SanitizeServerName(string serverName) {
            return (serverName ?? string.Empty).Replace("]", "]]");
        }
    }
}
