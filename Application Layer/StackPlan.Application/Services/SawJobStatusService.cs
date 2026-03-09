using StackPlan.Application.Abstraction;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides services for retrieving and managing saw job status information.
    /// </summary>
    public sealed class SawJobStatusService : ISawJobStatusService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="SawJobStatusService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string to the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for database operations.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/> or <paramref name="sqlExecutionStrategy"/> is null.
        /// </exception>
        public SawJobStatusService(string stackPlanConnectionString, ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

        /// <summary>
        /// Retrieves the current job number by executing the specified query against the database.
        /// </summary>
        /// <param name="query">The SQL query to execute for retrieving job information.</param>
        /// <returns>
        /// A formatted string containing the job number in the format "SONUM-SOITEMNUM-LOT", 
        /// or "No Active Job." if no active job is found.
        /// </returns>
        /// <remarks>
        /// The query should return columns named SONUM, SOITEMNUM, and LOT. 
        /// Only the first row of the result set is processed if multiple rows are returned.
        /// The query timeout is set to 120 seconds.
        /// </remarks>
        public string GetCurrentJobNumber(string query) {
            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                query,
                120);

            if (table.Rows.Count == 0)
            {
                return "No Active Job.";
            }

            DataRow row = table.Rows[0];
            string soNum = Convert.ToString(row["SONUM"]);
            string soItemNum = Convert.ToString(row["SOITEMNUM"]);
            string lot = Convert.ToString(row["LOT"]);

            return $"{soNum}-{soItemNum}-{lot}";
        }
    }
}
