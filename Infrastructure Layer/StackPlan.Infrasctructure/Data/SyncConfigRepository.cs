using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Repository for managing synchronization configuration operations including application locks and last run timestamps.
    /// </summary>
    public sealed class SyncConfigRepository : ISyncConfigRepository
    {
        /// <summary>
        /// Acquires an exclusive application-level lock for the specified resource to prevent concurrent access.
        /// </summary>
        /// <param name="conn">The SQL connection to use for the lock operation.</param>
        /// <param name="tx">The SQL transaction within which the lock will be held.</param>
        /// <param name="resourceKey">The unique identifier for the resource to lock. Maximum length is 255 characters.</param>
        /// <param name="lockTimeoutMs">The maximum time in milliseconds to wait for the lock before timing out.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="conn"/> or <paramref name="tx"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="resourceKey"/> is null, empty, or whitespace.</exception>
        /// <exception cref="InvalidOperationException">Thrown when unable to acquire the application lock for the specified resource.</exception>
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
        /// Retrieves the last run date for a synchronization process identified by the specified key.
        /// </summary>
        /// <param name="conn">The SQL connection to use for the query.</param>
        /// <param name="tx">The SQL transaction within which the query will execute.</param>
        /// <param name="syncKey">The unique identifier for the synchronization process. Maximum length is 100 characters.</param>
        /// <returns>
        /// The last run date if found; otherwise, null if no record exists or the value is null in the database.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="conn"/> or <paramref name="tx"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="syncKey"/> is null, empty, or whitespace.</exception>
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
        /// Updates or inserts the last run date for a synchronization process identified by the specified key.
        /// </summary>
        /// <param name="conn">The SQL connection to use for the operation.</param>
        /// <param name="tx">The SQL transaction within which the operation will execute.</param>
        /// <param name="syncKey">The unique identifier for the synchronization process. Maximum length is 100 characters.</param>
        /// <param name="lastRun">The timestamp to record as the last run date.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="conn"/> or <paramref name="tx"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="syncKey"/> is null, empty, or whitespace.</exception>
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
