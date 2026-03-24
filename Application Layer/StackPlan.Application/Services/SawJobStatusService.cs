using StackPlan.Application.Abstraction;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality to retrieve the current saw job status from the StackPlan database.
    /// </summary>
    public sealed class SawJobStatusService : ISawJobStatusService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="SawJobStatusService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy used to interact with the database.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if <paramref name="stackPlanConnectionString"/> or <paramref name="sqlExecutionStrategy"/> is null.
        /// </exception>
        public SawJobStatusService(string stackPlanConnectionString, ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

        /// <summary>
        /// Retrieves the current job number by executing the specified SQL query.
        /// </summary>
        /// <param name="query">The SQL query to execute for retrieving the job status.</param>
        /// <returns>
        /// A string representing the current job number in the format "SONUM-SOITEMNUM-LOT",
        /// or "No Active Job." if no job is found.
        /// </returns>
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
