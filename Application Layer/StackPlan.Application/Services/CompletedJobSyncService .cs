using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for synchronizing completed jobs from the Enterprise Data Warehouse (EDW) 
    /// to the StackPlan database by updating production status records.
    /// </summary>
    public sealed class CompletedJobSyncService : ICompletedJobSyncService
    {
        private readonly string _edwConnectionString;
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="CompletedJobSyncService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string for the Enterprise Data Warehouse database.</param>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The strategy used to execute SQL commands and manage database operations.</param>
        /// <param name="logger">The logger used to record synchronization events and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the parameters is null.
        /// </exception>
        public CompletedJobSyncService(
            string edwConnectionString,
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Synchronizes completed jobs from EDW to the StackPlan database.
        /// Retrieves today's completed jobs from EDW and updates the corresponding 
        /// production records in StackPlan to a completed status (Status = 5) 
        /// based on matching DieNum, Press, and NeSoNum keys.
        /// </summary>
        /// <remarks>
        /// This method performs the following steps:
        /// <list type="number">
        /// <item>Retrieves completed jobs from EDW for the current day.</item>
        /// <item>For each completed job, checks if a matching record exists in EpicsProduction2 table.</item>
        /// <item>If a match is found, updates the status to 5 (completed) within a database transaction.</item>
        /// </list>
        /// The entire update operation is executed within a single transaction to ensure data consistency.
        /// </remarks>
        public void SyncCompletedJobs() {
            DataTable edwData = _sqlExecutionStrategy.FillDataTable(
                _edwConnectionString,
                CompletedJobSqlScripts.SelectCompletedJobsToday,
                300);

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    foreach (DataRow row in edwData.Rows)
                    {
                        int count = _sqlExecutionStrategy.ExecuteScalar<int>(
                            connection,
                            transaction,
                            CompletedJobSqlScripts.CheckEpicsProduction2ExistsByCompletedKey,
                            120,
                            parameters =>
                            {
                                SqlParameterMapper.Add(parameters, "@DieNum", SqlDbType.VarChar, SqlParameterMapper.DbValue(row, "DieNum"), 50);
                                SqlParameterMapper.Add(parameters, "@Press", SqlDbType.Int, SqlParameterMapper.DbValue(row, "Press"));
                                SqlParameterMapper.Add(parameters, "@NeSoNum", SqlDbType.VarChar, SqlParameterMapper.DbValue(row, "neSoNum"), 100);
                            });

                        if (count > 0)
                        {
                            _ = _sqlExecutionStrategy.ExecuteNonQuery(
                                connection,
                                transaction,
                                CompletedJobSqlScripts.UpdateEpicsProduction2CompletedStatus,
                                120,
                                parameters =>
                                {
                                    SqlParameterMapper.Add(parameters, "@Status", SqlDbType.Int, 5);
                                    SqlParameterMapper.Add(parameters, "@DieNum", SqlDbType.VarChar, SqlParameterMapper.DbValue(row, "DieNum"), 50);
                                    SqlParameterMapper.Add(parameters, "@Press", SqlDbType.Int, SqlParameterMapper.DbValue(row, "Press"));
                                    SqlParameterMapper.Add(parameters, "@NeSoNum", SqlDbType.VarChar, SqlParameterMapper.DbValue(row, "neSoNum"), 100);
                                });
                        }
                    }
                });

            _logger.Info("Completed jobs sync finished successfully.");
        }
    }
}
