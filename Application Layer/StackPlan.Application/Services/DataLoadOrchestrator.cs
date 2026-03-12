using StackPlan.Application.Abstraction;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Orchestrates data loading operations from external sources with built-in concurrency control
    /// and duplicate execution prevention. Ensures that data synchronization tasks run only once per day
    /// and handles transactional consistency across multiple operations.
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
        /// <param name="clock">Service for retrieving current date/time values.</param>
        /// <param name="logger">Logger for recording operational events and errors.</param>
        /// <param name="deadlockRetry">Service for handling deadlock scenarios with retry logic.</param>
        /// <param name="syncConfigRepository">Repository for managing synchronization configuration and tracking execution history.</param>
        /// <param name="storedProcedureExecutor">Service for executing stored procedures against external data sources.</param>
        /// <param name="tableMaintenanceService">Service for performing table maintenance operations such as truncation.</param>
        /// <param name="postLoadProcessor">Service for executing post-load processing tasks.</param>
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
        /// Executes a data synchronization operation if it has not already been executed today.
        /// Uses application-level locking to prevent concurrent execution and maintains execution history
        /// to ensure once-per-day execution semantics.
        /// </summary>
        /// <param name="syncKey">Unique identifier for the synchronization operation.</param>
        /// <param name="storedProcedureName">Name of the stored procedure to execute for data loading.</param>
        /// <param name="sourceConnectionString">Connection string for the source database where the stored procedure resides.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="syncKey"/>, <paramref name="storedProcedureName"/>, 
        /// or <paramref name="sourceConnectionString"/> is null, empty, or whitespace.
        /// </exception>
        /// <remarks>
        /// <para>
        /// This method performs the following operations in sequence:
        /// </para>
        /// <list type="number">
        /// <item><description>Acquires an exclusive application lock to prevent concurrent execution.</description></item>
        /// <item><description>Checks if the sync has already executed today; if so, exits early.</description></item>
        /// <item><description>Executes the specified stored procedure against the source database.</description></item>
        /// <item><description>Truncates the 'epicsProduction2' table.</description></item>
        /// <item><description>Updates the last run timestamp in the sync configuration.</description></item>
        /// <item><description>Triggers asynchronous post-load processing.</description></item>
        /// </list>
        /// <para>
        /// All operations are wrapped in deadlock retry logic and use transactional semantics
        /// to ensure data consistency. Failed transactions are automatically rolled back.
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
