using StackPlan.Application.Abstraction;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class SawJobStatusService : ISawJobStatusService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        public SawJobStatusService(string stackPlanConnectionString, ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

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
