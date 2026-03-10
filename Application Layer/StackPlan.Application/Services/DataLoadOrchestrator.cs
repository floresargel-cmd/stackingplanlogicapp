using StackPlan.Application.Abstraction;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Orchestrates the data loading process with concurrency control, ensuring that 
    /// synchronization tasks are executed only once per day with proper transaction management.
    /// </summary>
    /// <remarks>
    /// This orchestrator implements a four-step process:
    /// <list type="number">
    /// <item>Acquires an exclusive application lock and checks if the sync has already run today</item>
    /// <item>Executes an external stored procedure against the source database</item>
    /// <item>Performs local database maintenance and updates sync configuration</item>
    /// <item>Triggers post-load processing asynchronously</item>
    /// </list>
    /// All database operations are wrapped in a deadlock retry mechanism for resilience.
    /// </remarks>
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
        /// <param name="clock">The clock service for getting current date and time.</param>
        /// <param name="logger">The logger for recording operation details and errors.</param>
        /// <param name="deadlockRetry">The retry mechanism for handling database deadlocks.</param>
        /// <param name="syncConfigRepository">The repository for managing synchronization configuration and status.</param>
        /// <param name="storedProcedureExecutor">The executor for running stored procedures against external databases.</param>
        /// <param name="tableMaintenanceService">The service for performing database table maintenance operations.</param>
        /// <param name="postLoadProcessor">The processor for executing post-load business logic.</param>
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
        /// Executes the data synchronization process if it has not been executed today.
        /// Uses an exclusive application lock to prevent concurrent executions of the same sync key.
        /// </summary>
        /// <param name="syncKey">The unique identifier for this synchronization operation.</param>
        /// <param name="storedProcedureName">The name of the stored procedure to execute on the source database.</param>
        /// <param name="sourceConnectionString">The connection string for the source database where the stored procedure resides.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="syncKey"/>, <paramref name="storedProcedureName"/>, 
        /// or <paramref name="sourceConnectionString"/> is null, empty, or whitespace.
        /// </exception>
        /// <exception cref="SqlException">Thrown when database operations fail.</exception>
        /// <remarks>
        /// <para>
        /// This method ensures idempotency by checking if the sync has already been executed today.
        /// If the sync has already run, the method exits early without performing any operations.
        /// </para>
        /// <para>
        /// The process is divided into separate transactions:
        /// <list type="bullet">
        /// <item>First transaction: Acquires lock and checks execution status (short-lived)</item>
        /// <item>External operation: Executes stored procedure outside of transaction scope</item>
        /// <item>Second transaction: Performs local maintenance and records sync completion</item>
        /// <item>Post-processing: Runs asynchronously after all database operations complete</item>
        /// </list>
        /// </para>
        /// <para>
        /// All operations are wrapped in a deadlock retry mechanism for automatic recovery from transient failures.
        /// </para>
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
                bool shouldRun;

                // Step 1: Short transaction only for lock + read check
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

                // Step 2: External stored procedure execution
                _logger.Info($"Executing stored procedure '{storedProcedureName}' for sync '{syncKey}'.");
                _storedProcedureExecutor.Execute(sourceConnectionString, storedProcedureName);

                // Step 3: Local StackPlan transaction for local DB work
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

                // Step 4: Post-load application logic after DB transaction is committed
                _ = _postLoadProcessor.RunAsync();

                _logger.Info($"Sync '{syncKey}' completed successfully.");
            });
        }
    }
}
