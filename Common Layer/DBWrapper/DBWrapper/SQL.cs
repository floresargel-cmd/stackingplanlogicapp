using ConfigClassHelper;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;

namespace DBWrapper
{
    /// <summary>
    /// Helper utilities for executing SQL operations against SQL Server.
    /// </summary>
    /// <remarks>
    /// - Contains retry logic for deadlock victims, helpers for executing non-query SQL,
    ///   setting deadlock priority, and acquiring application-level locks via sp_getapplock.
    /// - Designed to be used with an existing <see cref="SqlConnection"/> and optional <see cref="SqlTransaction"/>.
    /// - Error handling: SQL-related errors (e.g., <see cref="SqlException"/>) are propagated to the caller
    ///   unless explicitly handled by the provided retry logic.
    /// </remarks>
    public static class SQL
    {
        /// <summary>
        /// Executes the provided <paramref name="action"/> and retries if the operation fails due to a SQL Server deadlock victim error.
        /// </summary>
        /// <param name="action">The action that performs SQL work. It is expected to throw <see cref="SqlException"/> on SQL errors.</param>
        /// <remarks>
        /// - Retries only when a deadlock victim error (error number 1205) is encountered.
        /// - Retries up to <see cref="StackPlan.DefaultMaxRetries"/> attempts.
        /// - Between retries an exponential backoff with jitter is applied (see <see cref="ComputeBackoff"/>).
        /// - If a non-deadlock <see cref="SqlException"/> occurs or the retry limit is reached, the exception will propagate to the caller.
        /// - The provided <paramref name="action"/> should manage its own connection/transaction lifetime as needed.
        /// </remarks>
        public static void ExecuteWithDeadlockRetry(Action action)
        {
            int attempt = 0;
            var rng = new Random();

            while (true)
            {
                try
                {
                    action();
                    return;
                }
                catch (SqlException ex) when (IsDeadlock(ex) && attempt < StackPlan.DefaultMaxRetries)
                {
                    // Exponential backoff with jitter
                    attempt++;

                    var delay = ComputeBackoff(attempt, rng);
                    Thread.Sleep(delay);

                    // then retry
                }
            }
        }

        /// <summary>
        /// Determines whether the supplied <see cref="SqlException"/> represents a deadlock victim error.
        /// </summary>
        /// <param name="ex">The <see cref="SqlException"/> to inspect.</param>
        /// <returns><c>true</c> if the exception contains a SQL Server deadlock error (error number 1205); otherwise <c>false</c>.</returns>
        private static bool IsDeadlock(SqlException ex)
        {
            // SQL Server deadlock victim error number
            // Ex.Number is 1205 for deadlock victim
            foreach (SqlError err in ex.Errors)
            {
                if (err.Number == 1205) return true;
            }
            return false;
        }

        /// <summary>
        /// Computes an exponential backoff delay for the given <paramref name="attempt"/> and applies a small random jitter.
        /// </summary>
        /// <param name="attempt">The 1-based retry attempt number.</param>
        /// <param name="rng">A <see cref="Random"/> instance used to add jitter (0-100ms).</param>
        /// <returns>A <see cref="TimeSpan"/> representing the delay before the next retry.</returns>
        /// <remarks>
        /// - Backoff = BaseDelay * 2^(attempt-1), capped at <see cref="StackPlan.MaxDelay"/>.
        /// - Adds a random jitter in the range [0, 100] milliseconds to reduce thundering herd.
        /// - Relies on <see cref="StackPlan.BaseDelay"/> and <see cref="StackPlan.MaxDelay"/> configuration values.
        /// </remarks>
        private static TimeSpan ComputeBackoff(int attempt, Random rng)
        {
            // base * 2^(attempt-1), capped + small jitter (0-100ms)
            double factor = Math.Pow(2, attempt - 1);
            var ms = Math.Min(StackPlan.BaseDelay.TotalMilliseconds * factor, StackPlan.MaxDelay.TotalMilliseconds);
            ms += rng.Next(0, 101);
            return TimeSpan.FromMilliseconds(ms);
        }

        /// <summary>
        /// Executes a SQL text command that does not return rows (e.g., DDL/DML) using the provided connection and transaction.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> instance. Must not be <c>null</c>.</param>
        /// <param name="tx">An optional <see cref="SqlTransaction"/>. Pass <c>null</c> to execute outside a transaction.</param>
        /// <param name="sql">The SQL text to execute. Must not be <c>null</c> or whitespace.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="conn"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is missing or whitespace.</exception>
        /// <remarks>
        /// - Uses <see cref="CommandType.Text"/> and disposes the underlying <see cref="SqlCommand"/> after execution.
        /// - Any <see cref="SqlException"/> thrown by <see cref="SqlCommand.ExecuteNonQuery"/> is propagated.
        /// </remarks>
        public static void ExecuteNonQuery( SqlConnection conn, SqlTransaction tx, string sql)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));
            if (string.IsNullOrWhiteSpace(sql)) throw new ArgumentException("SQL is required.", nameof(sql));

            using (SqlCommand cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.CommandType = CommandType.Text;
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Sets the current session/transaction deadlock priority to LOW.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> instance. Must not be <c>null</c>.</param>
        /// <param name="tx">An optional <see cref="SqlTransaction"/>. If provided, the SET command runs in the context of the transaction.</param>
        /// <remarks>
        /// - LOW makes this session more likely to be chosen as the deadlock victim.
        /// - Useful when this worker should yield to other transactions under deadlock conditions.
        /// - If opposite behavior is desired (avoid being victim), remove or change this call.
        /// </remarks>
        public static void SetDeadlockPriorityLow(SqlConnection conn, SqlTransaction tx)
        {
            // LOW: more likely to be chosen as victim
            // You can remove this if you want the opposite behavior.
            ExecuteNonQuery(conn, tx, "SET DEADLOCK_PRIORITY LOW;");
         
        }



        /// <summary>
        /// Executes a SQL text script (non-query) with optional parameters and configurable command timeout.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> instance. Must not be <c>null</c>.</param>
        /// <param name="tx">An optional <see cref="SqlTransaction"/>. If provided, the command executes under that transaction.</param>
        /// <param name="sqlScript">The SQL text to execute. Must not be <c>null</c> or whitespace.</param>
        /// <param name="commandTimeoutSeconds">Command timeout in seconds.</param>
        /// <param name="parameters">Optional <see cref="SqlParameter"/> array to be added to the command.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="conn"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sqlScript"/> is missing or whitespace.</exception>
        /// <remarks>
        /// - Uses <see cref="CommandType.Text"/> and sets <see cref="SqlCommand.CommandTimeout"/> to <paramref name="commandTimeoutSeconds"/>.
        /// - If <paramref name="parameters"/> is not null or empty, they are added with <see cref="SqlParameterCollection.AddRange(object[])"/>.
        /// - Disposes the <see cref="SqlCommand"/> after execution.
        /// </remarks>
        public static void ExecuteSqlDBHelper(SqlConnection conn,SqlTransaction tx,string sqlScript, int commandTimeoutSeconds,params SqlParameter[] parameters)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));
            if (string.IsNullOrWhiteSpace(sqlScript)) throw new ArgumentException("SQL script is required.", nameof(sqlScript));

            using (SqlCommand cmd = new SqlCommand(sqlScript, conn, tx))
            {
                cmd.CommandType = CommandType.Text;
                cmd.CommandTimeout = commandTimeoutSeconds;

                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Acquires an application-level lock using <c>sp_getapplock</c> scoped to the current transaction.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> instance. Must not be <c>null</c>.</param>
        /// <param name="tx">A <see cref="SqlTransaction"/> that will own the lock. The lock owner is set to 'Transaction'.</param>
        /// <param name="syncKey">A string used to form the lock resource name. The resource will be prefixed with <c>DailySync:</c>.</param>
        /// <remarks>
        /// - The SQL executed requests an exclusive lock with a 15 second timeout (<c>@LockTimeout = 15000</c>).
        /// - If <c>sp_getapplock</c> returns a negative result the server-side script throws a 51000 error to indicate failure.
        /// - This prevents parallel runners from competing on sync_config row locks and/or work DB objects while the transaction is active.
        /// - Callers must provide a transaction (<paramref name="tx"/>) if they want the lock to be released automatically when the transaction completes;
        ///   otherwise adapt usage to their locking requirements.
        /// </remarks>
        public static void AcquireAppLock(SqlConnection conn, SqlTransaction tx, string syncKey)
        {
            // This lock is held for the transaction duration (LockOwner='Transaction').
            // It prevents parallel runners from competing on sync_config row locks and/or work DB objects.
            const string sql = @"
                DECLARE @result int;
                EXEC @result = sp_getapplock
                    @Resource = @res,
                    @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction',
                    @LockTimeout = 15000;

                IF @result < 0
                    THROW 51000, 'Failed to acquire application lock for sync job.', 1;
                ";

            ExecuteSqlDBHelper(conn, tx, sql, 60, new SqlParameter("@res", SqlDbType.NVarChar, 255) { Value = "DailySync:" + syncKey });
        }

    }
}
