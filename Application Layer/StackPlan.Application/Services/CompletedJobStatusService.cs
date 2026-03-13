using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for synchronizing completed job status from a source database to a target database.
    /// Retrieves today's completed jobs and updates the target database using bulk operations within a transaction.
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
        /// <param name="sourceConnectionString">The connection string for the source database containing completed job data.</param>
        /// <param name="targetConnectionString">The connection string for the target database to be updated.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and managing transactions.</param>
        /// <param name="logger">The logger for recording operational information and diagnostics.</param>
        /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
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
        /// Marks completed jobs for today by synchronizing data from the source database to the target database.
        /// The operation executes within a transaction and includes creating a temporary table, bulk copying data, 
        /// and updating target rows based on the temporary table data.
        /// </summary>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Retrieves completed jobs for today from the source database.
        /// 2. If no jobs are found, logs the information and exits early.
        /// 3. Creates a temporary table in the target database within a transaction.
        /// 4. Bulk copies the source data to the temporary table.
        /// 5. Updates the target table from the temporary table.
        /// 6. Logs the number of rows updated upon completion.
        /// </remarks>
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
        /// Performs a bulk copy operation to transfer completed job data to a temporary table in the target database.
        /// </summary>
        /// <param name="connection">The SQL connection to use for the bulk copy operation.</param>
        /// <param name="transaction">The SQL transaction within which the bulk copy operation executes.</param>
        /// <param name="sourceData">The DataTable containing the completed job data to be copied.</param>
        /// <remarks>
        /// This method maps three columns (NeSoNum, DieNum, Press) from the source data to the #CompletedJobs temporary table.
        /// The bulk copy operation has a timeout of 180 seconds.
        /// </remarks>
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
