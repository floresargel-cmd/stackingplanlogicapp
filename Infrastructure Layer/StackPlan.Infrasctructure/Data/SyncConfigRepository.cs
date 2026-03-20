using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides data access operations for managing synchronization configuration,
    /// including application-level locking and tracking of last-run dates.
    /// Implements <see cref="ISyncConfigRepository"/> against SQL Server using the <c>dbo.sync_config</c> table.
    /// </summary>
    public sealed class SyncConfigRepository : ISyncConfigRepository
    {
        /// <summary>
        /// Acquires an exclusive SQL Server application lock (<c>sp_getapplock</c>) within the specified transaction.
        /// The lock is scoped to the transaction and is released when the transaction completes.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> to the target database.</param>
        /// <param name="tx">The active <see cref="SqlTransaction"/> that will own the lock.</param>
        /// <param name="resourceKey">
        /// A unique name (up to 255 characters) that identifies the resource to lock.
        /// </param>
        /// <param name="lockTimeoutMs">
        /// The number of milliseconds to wait for the lock before failing. 
        /// A value of <c>0</c> returns immediately, and <c>-1</c> waits indefinitely.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="conn"/> or <paramref name="tx"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="resourceKey"/> is <see langword="null"/>, empty, or whitespace.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the lock could not be acquired (the result of <c>sp_getapplock</c> is negative).
        /// </exception>
        public void AcquireExclusiveAppLock(SqlConnection conn, SqlTransaction tx, string resourceKey, int lockTimeoutMs) {
            if (conn == null)
            {
                throw new ArgumentNullException(nameof(conn));
            }

            if (tx == null)
            {
                throw new ArgumentNullException(nameof(tx));
            }

            if (string.IsNullOrWhiteSpace(resourceKey))
            {
                throw new ArgumentException("Resource key is required.", nameof(resourceKey));
            }

            using (SqlCommand cmd = new SqlCommand(SqlScripts.AcquireExclusiveAppLock, conn, tx))
            {
                cmd.CommandType = CommandType.Text;
                _ = cmd.Parameters.Add("@Resource", SqlDbType.NVarChar, 255).Value = resourceKey;
                _ = cmd.Parameters.Add("@LockTimeout", SqlDbType.Int).Value = lockTimeoutMs;

                object result = cmd.ExecuteScalar();

                if (result == null || Convert.ToInt32(result) < 0)
                {
                    throw new InvalidOperationException($"Unable to acquire application lock for resource '{resourceKey}'.");
                }
            }
        }

        /// <summary>
        /// Retrieves the last synchronization run date for the specified sync key
        /// from the <c>dbo.sync_config</c> table.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> to the target database.</param>
        /// <param name="tx">The active <see cref="SqlTransaction"/> to use for the query.</param>
        /// <param name="syncKey">
        /// A unique key (up to 100 characters) identifying the synchronization process.
        /// </param>
        /// <returns>
        /// The last run <see cref="DateTime"/> (date portion only) for the given sync key,
        /// or <see langword="null"/> if no record exists.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="conn"/> or <paramref name="tx"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="syncKey"/> is <see langword="null"/>, empty, or whitespace.
        /// </exception>
        public DateTime? GetLastRunDate(SqlConnection conn, SqlTransaction tx, string syncKey) {
            if (conn == null)
            {
                throw new ArgumentNullException(nameof(conn));
            }

            if (tx == null)
            {
                throw new ArgumentNullException(nameof(tx));
            }

            if (string.IsNullOrWhiteSpace(syncKey))
            {
                throw new ArgumentException("Sync key is required.", nameof(syncKey));
            }

            using (SqlCommand cmd = new SqlCommand(SqlScripts.GetLastRunDate, conn, tx))
            {
                cmd.CommandType = CommandType.Text;
                _ = cmd.Parameters.Add("@sync_key", SqlDbType.NVarChar, 100).Value = syncKey;

                object result = cmd.ExecuteScalar();

                return result == null || result == DBNull.Value ? null : (DateTime?)Convert.ToDateTime(result);
            }
        }

        /// <summary>
        /// Inserts or updates the last synchronization run date for the specified sync key
        /// in the <c>dbo.sync_config</c> table using a <c>MERGE</c> statement.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> to the target database.</param>
        /// <param name="tx">The active <see cref="SqlTransaction"/> to use for the command.</param>
        /// <param name="syncKey">
        /// A unique key (up to 100 characters) identifying the synchronization process.
        /// </param>
        /// <param name="lastRun">The <see cref="DateTime"/> to record as the most recent run.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="conn"/> or <paramref name="tx"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="syncKey"/> is <see langword="null"/>, empty, or whitespace.
        /// </exception>
        public void UpsertLastRun(SqlConnection conn, SqlTransaction tx, string syncKey, DateTime lastRun) {
            if (conn == null)
            {
                throw new ArgumentNullException(nameof(conn));
            }

            if (tx == null)
            {
                throw new ArgumentNullException(nameof(tx));
            }

            if (string.IsNullOrWhiteSpace(syncKey))
            {
                throw new ArgumentException("Sync key is required.", nameof(syncKey));
            }

            using (SqlCommand cmd = new SqlCommand(SqlScripts.UpsertLastRun, conn, tx))
            {
                cmd.CommandType = CommandType.Text;
                _ = cmd.Parameters.Add("@sync_key", SqlDbType.NVarChar, 100).Value = syncKey;
                _ = cmd.Parameters.Add("@last_run", SqlDbType.DateTime).Value = lastRun;

                _ = cmd.ExecuteNonQuery();
            }
        }
    }
}
