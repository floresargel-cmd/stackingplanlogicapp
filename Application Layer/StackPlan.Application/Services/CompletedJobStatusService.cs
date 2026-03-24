using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for synchronizing completed job statuses between source and target databases.
    /// Loads completed jobs for the current day from the source database, performs a bulk copy to a temporary table in the target database,
    /// and updates the target database accordingly.
    /// </summary>
    public sealed class CompletedJobStatusService : ICompletedJobStatusService
    {
        private readonly string _sourceConnectionString;
        private readonly string _targetConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="CompletedJobStatusService"/> class.
        /// </summary>
        /// <param name="sourceConnectionString">Connection string for the source database.</param>
        /// <param name="targetConnectionString">Connection string for the target database.</param>
        /// <param name="sqlExecutionStrategy">SQL execution strategy abstraction for database operations.</param>
        /// <param name="logger">Logger instance for logging information and errors.</param>
        /// <exception cref="ArgumentNullException">Thrown if any constructor argument is null.</exception>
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

        /// <summary>
        /// Loads completed jobs for today from the source database and updates the target database.
        /// Performs the following steps:
        /// 1. Loads today's completed jobs from the source.
        /// 2. If jobs are found, creates a temporary table in the target database.
        /// 3. Performs a bulk copy of the jobs to the temporary table.
        /// 4. Updates the target database using the temporary table.
        /// </summary>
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

        /// <summary>
        /// Performs a bulk copy of completed job data into the temporary table in the target database.
        /// </summary>
        /// <param name="connection">The SQL connection to the target database.</param>
        /// <param name="transaction">The SQL transaction for the bulk copy operation.</param>
        /// <param name="sourceData">The data table containing completed job records.</param>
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

                // Map columns from source data to destination table
                _ = bulkCopy.ColumnMappings.Add("NeSoNum", "NeSoNum");
                _ = bulkCopy.ColumnMappings.Add("DieNum", "DieNum");
                _ = bulkCopy.ColumnMappings.Add("Press", "Press");

                bulkCopy.WriteToServer(sourceData);
            }
        }
    }
}
