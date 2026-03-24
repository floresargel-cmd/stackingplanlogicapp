using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class WorkOrderLookupService : IWorkOrderLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        public WorkOrderLookupService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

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

        private static string SanitizeServerName(string serverName) {
            return (serverName ?? string.Empty).Replace("]", "]]");
        }
    }
}
