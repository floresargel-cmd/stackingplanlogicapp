using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for synchronizing completed jobs from the EDW database to the StackPlan database.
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
        /// <param name="edwConnectionString">The connection string for the EDW database.</param>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for database operations.</param>
        /// <param name="logger">The logger for recording synchronization activities.</param>
        /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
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
        /// Synchronizes completed jobs from the EDW database to the StackPlan database.
        /// Retrieves today's completed jobs from EDW and updates their status to completed (5) in the EpicsProduction2 table
        /// if they exist, using the DieNum, Press, and NeSoNum as key identifiers.
        /// All updates are performed within a single database transaction with ReadCommitted isolation level.
        /// </summary>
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
                }, IsolationLevel.ReadCommitted);

            _logger.Info("Completed jobs sync finished successfully.");
        }
    }
}
