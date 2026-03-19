using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides data access operations for managing synchronization configuration,
    /// including application-level locking and tracking the last run date per sync key.
    /// Operates against the <c>dbo.sync_config</c> table using raw SQL commands within
    /// an existing <see cref="SqlConnection"/> and <see cref="SqlTransaction"/>.
    /// </summary>
    public sealed class SyncConfigRepository : ISyncConfigRepository
    {
        /// <summary>
        /// Acquires an exclusive SQL Server application lock (<c>sp_getapplock</c>) scoped to the
        /// provided transaction. This prevents concurrent execution of critical sync operations
        /// that share the same <paramref name="resourceKey"/>.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> to the target database.</param>
        /// <param name="tx">The active <see cref="SqlTransaction"/> that will own the lock.</param>
        /// <param name="resourceKey">
        /// A unique identifier (up to 255 characters) for the application lock resource.
        /// </param>
        /// <param name="lockTimeoutMs">
        /// The maximum time, in milliseconds, to wait for the lock before failing.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="conn"/> or <paramref name="tx"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="resourceKey"/> is <c>null</c>, empty, or whitespace.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the lock cannot be acquired (i.e., <c>sp_getapplock</c> returns a negative result).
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
        /// Retrieves the last successful run date for a given synchronization key from the
        /// <c>dbo.sync_config</c> table.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> to the target database.</param>
        /// <param name="tx">The active <see cref="SqlTransaction"/> to execute under.</param>
        /// <param name="syncKey">
        /// The unique synchronization key (up to 100 characters) identifying the sync process.
        /// </param>
        /// <returns>
        /// The last run date as a <see cref="DateTime"/>, or <c>null</c> if no record exists
        /// for the specified <paramref name="syncKey"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="conn"/> or <paramref name="tx"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="syncKey"/> is <c>null</c>, empty, or whitespace.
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
        /// Inserts or updates the last run date for a given synchronization key in the
        /// <c>dbo.sync_config</c> table using a SQL <c>MERGE</c> statement.
        /// </summary>
        /// <param name="conn">An open <see cref="SqlConnection"/> to the target database.</param>
        /// <param name="tx">The active <see cref="SqlTransaction"/> to execute under.</param>
        /// <param name="syncKey">
        /// The unique synchronization key (up to 100 characters) identifying the sync process.
        /// </param>
        /// <param name="lastRun">The <see cref="DateTime"/> value to record as the last run.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="conn"/> or <paramref name="tx"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="syncKey"/> is <c>null</c>, empty, or whitespace.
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
