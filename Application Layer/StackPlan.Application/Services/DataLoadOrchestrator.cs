using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using System;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Orchestrates the data load process for StackPlan, ensuring that a specific sync operation
    /// (identified by <paramref>
    ///     <name>syncKey</name>
    /// </paramref>
    /// ) is executed only once per day. Handles transactional
    /// integrity, deadlock retries, logging, and post-load processing.
    /// </summary>
    public sealed class DataLoadOrchestrator : IDataLoadOrchestrator
    {
        private readonly string _stackPlanConnectionString;
        private readonly IClock _clock;
        private readonly ILogger _logger;
        private readonly IDeadlockRetry _deadlockRetry;
        private readonly ISyncConfigRepository _syncConfigRepository;
        private readonly IStoredProcedureExecutor _storedProcedureExecutor;
        private readonly ITableMaintenanceService _tableMaintenanceService;
        private readonly IPostLoadProcessor _postLoadProcessor;

        /// <summary>
        /// Initializes a new instance of the <see cref="DataLoadOrchestrator"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="clock">Provides the current date and time.</param>
        /// <param name="logger">Logger for informational and error messages.</param>
        /// <param name="deadlockRetry">Handles retry logic for deadlocks.</param>
        /// <param name="syncConfigRepository">Repository for sync configuration and status.</param>
        /// <param name="storedProcedureExecutor">Executes stored procedures on the source database.</param>
        /// <param name="tableMaintenanceService">Service for table maintenance operations.</param>
        /// <param name="postLoadProcessor">Handles post-load processing tasks.</param>
        /// <exception cref="ArgumentNullException">Thrown if any dependency is null.</exception>
        public DataLoadOrchestrator(
            string stackPlanConnectionString,
            IClock clock,
            ILogger logger,
            IDeadlockRetry deadlockRetry,
            ISyncConfigRepository syncConfigRepository,
            IStoredProcedureExecutor storedProcedureExecutor,
            ITableMaintenanceService tableMaintenanceService,
            IPostLoadProcessor postLoadProcessor) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _deadlockRetry = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry));
            _syncConfigRepository = syncConfigRepository ?? throw new ArgumentNullException(nameof(syncConfigRepository));
            _storedProcedureExecutor = storedProcedureExecutor ?? throw new ArgumentNullException(nameof(storedProcedureExecutor));
            _tableMaintenanceService = tableMaintenanceService ?? throw new ArgumentNullException(nameof(tableMaintenanceService));
            _postLoadProcessor = postLoadProcessor ?? throw new ArgumentNullException(nameof(postLoadProcessor));
        }

        /// <summary>
        /// Executes the data load process for the specified sync key and stored procedure if it has not already
        /// been executed today. Ensures transactional consistency, handles deadlocks, and logs progress.
        /// </summary>
        /// <param name="syncKey">A unique key identifying the sync operation.</param>
        /// <param name="storedProcedureName">The name of the stored procedure to execute on the source database.</param>
        /// <param name="sourceConnectionString">The connection string for the source database.</param>
        /// <exception cref="ArgumentException">Thrown if any required parameter is null or whitespace.</exception>
        /// <exception cref="Exception">Propagates exceptions encountered during execution or transaction handling.</exception>
        public void RunIfNotExecutedToday(string syncKey, string storedProcedureName, string sourceConnectionString) {
            if (string.IsNullOrWhiteSpace(syncKey))
            {
                throw new ArgumentException("Sync key is required.", nameof(syncKey));
            }

            if (string.IsNullOrWhiteSpace(storedProcedureName))
            {
                throw new ArgumentException("Stored procedure name is required.", nameof(storedProcedureName));
            }

            if (string.IsNullOrWhiteSpace(sourceConnectionString))
            {
                throw new ArgumentException("Source connection string is required.", nameof(sourceConnectionString));
            }

            _deadlockRetry.Execute(() =>
            {
                using (SqlConnection conn = new SqlConnection(_stackPlanConnectionString))
                {
                    conn.Open();

                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            string resourceKey = $"sync:{syncKey}";

                            _syncConfigRepository.AcquireExclusiveAppLock(conn, tx, resourceKey, 10000);

                            DateTime? lastRunDate = _syncConfigRepository.GetLastRunDate(conn, tx, syncKey);

                            bool shouldRun = !lastRunDate.HasValue || lastRunDate.Value.Date != _clock.Today;

                            if (!shouldRun)
                            {
                                _logger.Info($"Sync '{syncKey}' already executed today. Skipping.");
                                tx.Commit();
                                return;
                            }

                            tx.Commit();
                        }
                        catch (Exception ex)
                        {
                            try
                            {
                                tx.Rollback();
                            }
                            catch (Exception rollbackEx)
                            {
                                _logger.Error("Rollback failed while checking sync status.", rollbackEx);
                            }

                            _logger.Error($"Error while checking sync status for '{syncKey}'.", ex);
                            throw;
                        }
                    }
                }

                _logger.Info($"Executing stored procedure '{storedProcedureName}' for sync '{syncKey}'.");
                _storedProcedureExecutor.Execute(sourceConnectionString, storedProcedureName);

                using (SqlConnection conn = new SqlConnection(_stackPlanConnectionString))
                {
                    conn.Open();

                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            _tableMaintenanceService.TruncateTable(conn, tx, "epicsProduction2");

                            _syncConfigRepository.UpsertLastRun(conn, tx, syncKey, _clock.Now);

                            tx.Commit();
                            _logger.Info($"Sync '{syncKey}' local transaction committed successfully.");
                        }
                        catch (Exception ex)
                        {
                            try
                            {
                                tx.Rollback();
                            }
                            catch (Exception rollbackEx)
                            {
                                _logger.Error("Rollback failed during local StackPlan transaction.", rollbackEx);
                            }

                            _logger.Error($"Local transaction failed for sync '{syncKey}'.", ex);
                            throw;
                        }
                    }
                }

                _ = _postLoadProcessor.RunAsync();

                _logger.Info($"Sync '{syncKey}' completed successfully.");
            });
        }
    }
}
