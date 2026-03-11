using StackPlan.Application.Abstraction;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Orchestrates data loading operations with synchronization checks to ensure processes run only once per day.
    /// Provides deadlock-resistant execution with transactional safety and application-level locking.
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
        /// <param name="stackPlanConnectionString">The connection string to the StackPlan database.</param>
        /// <param name="clock">The clock abstraction for retrieving current date and time.</param>
        /// <param name="logger">The logger for recording execution information and errors.</param>
        /// <param name="deadlockRetry">The deadlock retry handler for managing database contention.</param>
        /// <param name="syncConfigRepository">The repository for managing synchronization configuration and state.</param>
        /// <param name="storedProcedureExecutor">The executor for running stored procedures on source databases.</param>
        /// <param name="tableMaintenanceService">The service for performing table maintenance operations.</param>
        /// <param name="postLoadProcessor">The processor for executing post-load operations asynchronously.</param>
        /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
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
        /// Executes a data synchronization process if it has not already been executed today.
        /// Acquires an exclusive application lock to prevent concurrent execution, checks the last run date,
        /// executes the specified stored procedure, performs table maintenance, and updates the sync status.
        /// </summary>
        /// <param name="syncKey">The unique identifier for this synchronization operation.</param>
        /// <param name="storedProcedureName">The name of the stored procedure to execute on the source database.</param>
        /// <param name="sourceConnectionString">The connection string to the source database containing the stored procedure.</param>
        /// <exception cref="ArgumentException">Thrown when syncKey, storedProcedureName, or sourceConnectionString is null, empty, or whitespace.</exception>
        /// <exception cref="SqlException">Thrown when database operations fail during execution.</exception>
        /// <remarks>
        /// This method performs the following operations within a deadlock-retry wrapper:
        /// <list type="number">
        /// <item><description>Acquires an exclusive application lock using the sync key to prevent concurrent execution.</description></item>
        /// <item><description>Checks if the sync has already been executed today and skips if so.</description></item>
        /// <item><description>Executes the specified stored procedure on the source database.</description></item>
        /// <item><description>Truncates the epicsProduction2 table as part of maintenance.</description></item>
        /// <item><description>Updates the last run timestamp for the sync operation.</description></item>
        /// <item><description>Triggers post-load processing asynchronously.</description></item>
        /// </list>
        /// All database operations are transactional with automatic rollback on failure.
        /// </remarks>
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
                            bool shouldRun;
                            string resourceKey = $"sync:{syncKey}";

                            _syncConfigRepository.AcquireExclusiveAppLock(conn, tx, resourceKey, 10000);

                            DateTime? lastRunDate = _syncConfigRepository.GetLastRunDate(conn, tx, syncKey);

                            shouldRun = !lastRunDate.HasValue || lastRunDate.Value.Date != _clock.Today;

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
