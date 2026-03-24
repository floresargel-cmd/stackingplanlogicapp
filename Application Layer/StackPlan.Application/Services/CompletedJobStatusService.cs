using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    public sealed class CompletedJobStatusService : ICompletedJobStatusService
    {
        private readonly string _sourceConnectionString;
        private readonly string _targetConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public CompletedJobStatusService(
            string sourceConnectionString,
            string targetConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _sourceConnectionString = sourceConnectionString ?? throw new ArgumentNullException(nameof(sourceConnectionString));
            _targetConnectionString = targetConnectionString ?? throw new ArgumentNullException(nameof(targetConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void MarkCompletedJobsForToday() {
            _logger.Info("Loading completed jobs for today from source database.");

            DataTable sourceData = _sqlExecutionStrategy.FillDataTable(
                _sourceConnectionString,
                CompletedJobSqlScripts.SelectCompletedJobsForToday,
                180);

            if (sourceData.Rows.Count == 0)
            {
                _logger.Info("No completed jobs found for today.");
                return;
            }

            _logger.Info($"Loaded {sourceData.Rows.Count} completed jobs from source. Starting bulk copy to target temp table.");

            _sqlExecutionStrategy.ExecuteInTransaction(
                _targetConnectionString,
                (connection, transaction) =>
                {
                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        CompletedJobSqlScripts.CreateTempCompletedJobsTable,
                        120);

                    BulkCopyCompletedJobs(connection, transaction, sourceData);

                    int updatedRows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        CompletedJobSqlScripts.UpdateTargetRowsFromTempTable,
                        180);

                    _logger.Info($"Completed job synchronization finished. Rows updated: {updatedRows}.");
                });
        }

        private void BulkCopyCompletedJobs(
            SqlConnection connection,
            SqlTransaction transaction,
            DataTable sourceData) {


            using (SqlBulkCopy bulkCopy = new SqlBulkCopy(
                       connection,
                       SqlBulkCopyOptions.Default,
                       transaction))
            {
                bulkCopy.DestinationTableName = "#CompletedJobs";
                bulkCopy.BulkCopyTimeout = 180;

                _ = bulkCopy.ColumnMappings.Add("NeSoNum", "NeSoNum");
                _ = bulkCopy.ColumnMappings.Add("DieNum", "DieNum");
                _ = bulkCopy.ColumnMappings.Add("Press", "Press");

                bulkCopy.WriteToServer(sourceData);
            }
        }
    }
}
