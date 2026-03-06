using StackPlan.Application.Abstraction;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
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

        public DataLoadOrchestrator(
            string stackPlanConnectionString,
            IClock clock,
            ILogger logger,
            IDeadlockRetry deadlockRetry,
            ISyncConfigRepository syncConfigRepository,
            IStoredProcedureExecutor storedProcedureExecutor,
            ITableMaintenanceService tableMaintenanceService,
            IPostLoadProcessor postLoadProcessor)
        {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _deadlockRetry = deadlockRetry ?? throw new ArgumentNullException(nameof(deadlockRetry));
            _syncConfigRepository = syncConfigRepository ?? throw new ArgumentNullException(nameof(syncConfigRepository));
            _storedProcedureExecutor = storedProcedureExecutor ?? throw new ArgumentNullException(nameof(storedProcedureExecutor));
            _tableMaintenanceService = tableMaintenanceService ?? throw new ArgumentNullException(nameof(tableMaintenanceService));
            _postLoadProcessor = postLoadProcessor ?? throw new ArgumentNullException(nameof(postLoadProcessor));
        }

        public void RunIfNotExecutedToday(string syncKey, string storedProcedureName, string sourceConnectionString)
        {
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
                _postLoadProcessor.Run();

                _logger.Info($"Sync '{syncKey}' completed successfully.");
            });
        }
    }
}
