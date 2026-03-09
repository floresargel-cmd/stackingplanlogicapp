using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Logging;
using StackPlan.Infrasctructure.Utilities;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    public sealed class SawJobQueryService : ISawJobQueryService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public SawJobQueryService(
            string edwConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public DataTable GetSawJobsFromPress01() {
            ValidateLinkedServer("SAE01PRESS01");

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _edwConnectionString,
                SawJobSqlScripts.SelectSawJobFromPress01,
                120);

            _logger.Info("Loaded saw jobs from SAE01PRESS01.");

            return table;
        }

        public DataTable GetSawJobsFromPress02() {
            ValidateLinkedServer("SAE01PRESS02");

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _edwConnectionString,
                SawJobSqlScripts.SelectSawJobFromPress02,
                120);

            _logger.Info("Loaded saw jobs from SAE01PRESS02.");

            return table;
        }

        private void ValidateLinkedServer(string serverName) {
            using (SqlConnection conn = new SqlConnection(_edwConnectionString))
            {
                conn.Open();

                LinkedServerValidator.EnsureLinkedServerExists(
                    conn,
                    null,
                    serverName);
            }
        }
    }
}
