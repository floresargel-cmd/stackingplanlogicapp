using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using System;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Orchestrates data loading operations with synchronization control to ensure data loads 
    /// execute only once per day. Manages transactions, deadlock retries, and post-load processing.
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
        /// <param name="clock">The clock service for date/time operations.</param>
        /// <param name="logger">The logger for recording operational messages and errors.</param>
        /// <param name="deadlockRetry">The service for handling deadlock retry logic.</param>
        /// <param name="syncConfigRepository">The repository for managing synchronization configuration and state.</param>
        /// <param name="storedProcedureExecutor">The executor for running stored procedures.</param>
        /// <param name="tableMaintenanceService">The service for performing table maintenance operations.</param>
        /// <param name="postLoadProcessor">The processor for executing post-load operations.</param>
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
        /// Executes a data load operation if it has not already been executed today.
        /// Acquires an exclusive application lock, checks the last run date, executes the stored procedure,
        /// performs table maintenance, updates the sync configuration, and triggers post-load processing.
        /// </summary>
        /// <param name="syncKey">The unique identifier for this synchronization operation.</param>
        /// <param name="storedProcedureName">The name of the stored procedure to execute for the data load.</param>
        /// <param name="sourceConnectionString">The connection string to the source database.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="syncKey"/>, <paramref name="storedProcedureName"/>, 
        /// or <paramref name="sourceConnectionString"/> is null, empty, or whitespace.
        /// </exception>
        /// <exception cref="Exception">
        /// Thrown when an error occurs during sync status checking, stored procedure execution, 
        /// or local transaction processing. The operation is wrapped in deadlock retry logic.
        /// </exception>
        /// <remarks>
        /// This method uses a two-phase transaction approach:
        /// 1. First transaction: Acquires an exclusive lock and checks if the sync should run.
        /// 2. Executes the stored procedure on the source database.
        /// 3. Second transaction: Truncates the target table and updates the sync configuration.
        /// Post-load processing is triggered asynchronously after successful completion.
        /// </remarks>
        public void RunIfNotExecutedToday(string syncKey, string storedProcedureName, string sourceConnectionString) {
            // Validate input parameters to ensure all required values are provided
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

            // Wrap the entire operation in deadlock retry logic to handle database contention
            _deadlockRetry.Execute(() =>
            {
                // === PHASE 1: Check if sync should run (with exclusive lock) ===
                using (SqlConnection conn = new SqlConnection(_stackPlanConnectionString))
                {
                    conn.Open();

                    bool shouldRun;
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            // Create a unique resource key for the application lock to prevent concurrent executions
                            string resourceKey = $"sync:{syncKey}";

                            // Acquire an exclusive application lock with 10-second timeout
                            // This prevents multiple instances from running the same sync simultaneously
                            _syncConfigRepository.AcquireExclusiveAppLock(conn, tx, resourceKey, 10000);

                            // Retrieve the last run date from the sync configuration
                            DateTime? lastRunDate = _syncConfigRepository.GetLastRunDate(conn, tx, syncKey);

                            // Determine if sync should run: execute if never run before OR last run was on a different day
                            shouldRun = !lastRunDate.HasValue || lastRunDate.Value.Date != _clock.Today;

                            // If already executed today, skip and release the lock
                            if (!shouldRun)
                            {
                                _logger.Info($"Sync '{syncKey}' already executed today. Skipping.");
                                tx.Commit();
                                return;
                            }

                            // Commit to release the lock - we've confirmed the sync should run
                            tx.Commit();
                        }
                        catch (Exception ex)
                        {
                            // Attempt to rollback the transaction on error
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

                // === PHASE 2: Execute the stored procedure on the source database ===
                // This runs outside of StackPlan transaction to avoid distributed transactions
                _logger.Info($"Executing stored procedure '{storedProcedureName}' for sync '{syncKey}'.");
                _storedProcedureExecutor.Execute(sourceConnectionString, storedProcedureName);

                // === PHASE 3: Update local StackPlan database (table maintenance and sync tracking) ===
                using (SqlConnection conn = new SqlConnection(_stackPlanConnectionString))
                {
                    conn.Open();

                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            // Truncate the target table to prepare for the new data
                            _tableMaintenanceService.TruncateTable(conn, tx, "epicsProduction2");

                            // Update the sync configuration with the current timestamp
                            // This marks the sync as completed and prevents re-execution today
                            _syncConfigRepository.UpsertLastRun(conn, tx, syncKey, _clock.Now);

                            tx.Commit();
                            _logger.Info($"Sync '{syncKey}' local transaction committed successfully.");
                        }
                        catch (Exception ex)
                        {
                            // Attempt to rollback the transaction on error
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

                // === PHASE 4: Trigger post-load processing ===
                // Fire-and-forget async call to run post-load operations (e.g., data validation, notifications)
                // The discard operator (_) is used to suppress the async warning since we don't await the result
                _ = _postLoadProcessor.RunAsync();

                _logger.Info($"Sync '{syncKey}' completed successfully.");
            });
        }
    }
}
