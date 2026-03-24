using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides methods for managing synchronization configuration data in the database.
    /// Handles acquiring application locks, retrieving, and updating last run dates for sync operations.
    /// </summary>
    public sealed class SyncConfigRepository : ISyncConfigRepository
    {
        /// <summary>
        /// Acquires an exclusive application lock on a specified resource using SQL Server's sp_getapplock.
        /// Throws an exception if the lock cannot be acquired.
        /// </summary>
        /// <param name="conn">The open SQL connection to use.</param>
        /// <param name="tx">The SQL transaction to enlist the command in.</param>
        /// <param name="resourceKey">The unique resource key for the lock.</param>
        /// <param name="lockTimeoutMs">The lock timeout in milliseconds.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="conn"/> or <paramref name="tx"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown if <paramref name="resourceKey"/> is null or whitespace.</exception>
        /// <exception cref="InvalidOperationException">Thrown if the lock cannot be acquired.</exception>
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
        /// Retrieves the last run date for a given synchronization key from the database.
        /// </summary>
        /// <param name="conn">The open SQL connection to use.</param>
        /// <param name="tx">The SQL transaction to enlist the command in.</param>
        /// <param name="syncKey">The unique synchronization key.</param>
        /// <returns>The last run <see cref="DateTime"/> if found; otherwise, <c>null</c>.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="conn"/> or <paramref name="tx"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown if <paramref name="syncKey"/> is null or whitespace.</exception>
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
        /// Inserts or updates the last run date for a given synchronization key in the database.
        /// </summary>
        /// <param name="conn">The open SQL connection to use.</param>
        /// <param name="tx">The SQL transaction to enlist the command in.</param>
        /// <param name="syncKey">The unique synchronization key.</param>
        /// <param name="lastRun">The last run <see cref="DateTime"/> to set.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="conn"/> or <paramref name="tx"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown if <paramref name="syncKey"/> is null or whitespace.</exception>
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
