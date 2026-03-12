using ApplicationLogger;
using ConfigClassHelper;
using DBWrapper;
using EDW.Entity.Data;
using HelperFunction;
using System;
using System.CodeDom;
using System.Data;
using System.Data.SqlClient;

namespace DailySynRunnerHelper
{
    /// <summary>
    /// Runs a daily synchronization job that pulls data from the EDW database into the StackPlan
    /// database. This runner enforces that the sync identified by a <paramref name="syncKey"/>
    /// runs at most once per day and uses SQL application locks and a transactional pattern to
    /// avoid races and reduce deadlock impact.
    /// </summary>
    /// <remarks>
    /// Usage:
    /// - Call <see cref="SetConnectionStrings"/> once to provide the EDW and StackPlan connection info.
    /// - Call <see cref="RunIfNotExecutedToday"/> with a stable <paramref name="syncKey"/> to run the job.
    /// 
    /// The runner:
    /// 1. Acquires an application lock for the given <paramref name="syncKey"/> to ensure only one
    ///    runner proceeds concurrently for that key.
    /// 2. Reads the last-run timestamp (under the same transaction) and skips execution if already
    ///    executed today.
    /// 3. Executes the EDW stored procedure <c>Usp_GetStackLoadPlanFromWorkOrder4B</c> inside the
    ///    same SQL transaction.
    /// 4. Invokes optional non-SQL actions (e.g., table truncation or in-memory processing). Note
    ///    that these non-SQL side-effects cannot be rolled back by the SQL transaction.
    /// 5. Updates the last-run timestamp in the StackPlan config table as part of the transaction.
    /// 
    /// The implementation uses <see cref="SQL.ExecuteWithDeadlockRetry"/> and sets a low deadlock
    /// priority to help the job be chosen as the deadlock victim in contentious environments.
    /// </remarks>
    public sealed class DailySyncRunner1
    {
        /// <summary>
        /// Connection string for the SQL Server instance. This value is expected to not rely on
        /// the Initial Catalog because code calls <see cref="SqlConnection.ChangeDatabase"/> to switch
        /// between databases within the same connection/transaction.
        /// </summary>
        private string _serverConnectionString; // connection string WITHOUT relying on Initial Catalog

        /// <summary>
        /// Name of the EDW database (where the work DB / source stored procedures live).
        /// </summary>
        private string _EDWDbName;           // db where EDW lives

        /// <summary>
        /// Name of the StackPlan database (where config and last-run metadata live).
        /// </summary>
        private string _StackPlanDbName;             // db where StackPlan lives
        private Logger _logger;


        /// <summary>
        /// Initializes the runner with database connection information.
        /// </summary>
        /// <param name="edwDB">A <see cref="SqlConnectionStringBuilder"/> for the EDW database. The
        /// <see cref="SqlConnectionStringBuilder.InitialCatalog"/> value will be stored as the EDW database name,
        /// and the connection string (without relying on Initial Catalog) will be used to create connections.</param>
        /// <param name="stackPlanDB">A <see cref="SqlConnectionStringBuilder"/> for the StackPlan database.
        /// Only the <see cref="SqlConnectionStringBuilder.InitialCatalog"/> is used to identify the StackPlan DB
        /// name for <see cref="SqlConnection.ChangeDatabase"/> calls.</param>
        /// <remarks>
        /// This method does not validate that the provided databases exist or are reachable. It simply extracts
        /// the necessary values from the builders and stores them for later use by <see cref="RunIfNotExecutedToday"/>.
        /// </remarks>
        public void SetConnectionStrings(SqlConnectionStringBuilder edwDB, SqlConnectionStringBuilder stackPlanDB)
        {
            _EDWDbName = edwDB.InitialCatalog;
            _StackPlanDbName = stackPlanDB.InitialCatalog;
            _serverConnectionString = edwDB.ConnectionString;
            _logger = new Logger(StackPlan.GetLogDirectory(), StackPlan.AppName);
        }



        /// <summary>
        /// Executes the daily sync job for the specified <paramref name="syncKey"/> if it has not already
        /// executed today. Ensures the operation is performed under a single SQL transaction and protects
        /// against concurrent runners and deadlocks.
        /// </summary>
        /// <param name="syncKey">
        /// A unique key identifying this sync job. This value is used to acquire a SQL application lock
        /// and to record the last-run timestamp. Must be non-empty.
        /// </param>
        /// <param name="truncateAction">
        /// Optional action invoked after the EDW stored procedure executes and before the last-run timestamp
        /// is updated. If this action throws an exception, the SQL transaction will be rolled back but any
        /// non-SQL side effects performed by the action are not revertible by SQL.
        /// </param>
        /// <param name="afterRunActions">
        /// Optional additional action(s) to run after the stored procedure completes. Same rollback caveat as
        /// <paramref name="truncateAction"/>.
        /// </param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="syncKey"/> is null, empty, or whitespace.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if the configured max retry count is negative.</exception>
        /// <remarks>
        /// Implementation details:
        /// - Uses <see cref="SQL.ExecuteWithDeadlockRetry"/> to retry the whole operation on transient deadlocks.
        /// - Opens a single <see cref="SqlConnection"/> to the server and starts a transaction with
        ///   <see cref="IsolationLevel.ReadCommitted"/>.
        /// - Calls <see cref="SQL.SetDeadlockPriorityLow"/> to lower the deadlock priority for this job.
        /// - Switches between databases via <see cref="SqlConnection.ChangeDatabase"/> to run the EDW proc and
        ///   update the config table in StackPlan.
        /// - Reads last-run via <see cref="CommonFunction.GetLastRunDate"/> and updates it with
        ///   <see cref="CommonFunction.UpsertLastRun"/> when the job completes successfully.
        /// </remarks>
        public void RunIfNotExecutedToday(
        string syncKey,
        Action afterRunActions = null)
        {
            _logger.LogInfo($"[{syncKey}] Starting sync job...");
            int maxRetries = StackPlan.DefaultMaxRetries;
            if (string.IsNullOrWhiteSpace(syncKey)) throw new ArgumentException("syncKey is required.", nameof(syncKey));
            if (maxRetries < 0) throw new ArgumentOutOfRangeException(nameof(maxRetries));
            _logger.LogInfo($"[{syncKey}] Using maxRetries={maxRetries} for deadlock retries.");
            SQL.ExecuteWithDeadlockRetry(() =>
            {
                //using var conn = new SqlConnection(_serverConnectionString);
                using (var conn = new SqlConnection(_serverConnectionString))
                {
                    conn.Open();

                    using (var tx = conn.BeginTransaction(IsolationLevel.ReadCommitted))
                    {

                        try
                        {
                            // Optional: make this job more likely to be chosen as the deadlock victim vs OLTP activity
                            SQL.SetDeadlockPriorityLow(conn, tx);

                            // 0) Deadlock/race avoidance: only one runner per syncKey proceeds at a time
                            conn.ChangeDatabase(_StackPlanDbName);
                            SQL.AcquireAppLock(conn, tx, syncKey);

                            // 1) Read last_run WITH lock to prevent two callers running at same time
                            DateTime today = DateTime.Today;
                            _logger.LogInfo($"[{syncKey}] Acquired lock, checking last run date...");
                            DateTime? lastRunDate = CommonFunction.GetLastRunDate(conn, tx, syncKey);

                            bool shouldRun = !lastRunDate.HasValue || lastRunDate.Value.Date != today;
                            if (!shouldRun)
                            {
                                tx.Commit();
                                return;
                            }

                            // 2) Execute stored proc in work DB (same transaction)
                            conn.ChangeDatabase(_EDWDbName);
                            _logger.LogInfo($"[{syncKey}] Last run date is {lastRunDate}, executing stored procedure...");
                            DataAccess.Usp_GetStackLoadPlanFromWorkOrder4B(conn, tx);


                            // 3) Extra actions (if these throw => rollback the SQL tx; non-SQL side effects can't be rolled back)
                            afterRunActions?.Invoke();

                            // 4) Update last_run in config DB (same transaction)
                            conn.ChangeDatabase(_StackPlanDbName);
                            _logger.LogInfo($"[{syncKey}] Stored procedure executed successfully, updating last run date...");
                            CommonFunction.UpsertLastRun(conn, tx, syncKey, DateTime.Now);

                            TruncateTable(syncKey, tx, conn);


                            tx.Commit();
                            _logger.LogInfo($"[{syncKey}] Sync job finished.");
                        }
                        catch (Exception ex)
                        {
                            try { tx.Rollback(); } catch { /* swallow rollback failures */ }
                            throw ex;
                        }
                        finally 
                        { 
                            _logger.Dispose();
                        }
                    }
                }
            });
        }


        private void TruncateTable(string tableName, SqlTransaction tx, SqlConnection conn)
        {
            string truncateSql = $"TRUNCATE TABLE [{tableName}]";
            SQL.ExecuteNonQuery(conn, tx, truncateSql);

        }
    }
}
