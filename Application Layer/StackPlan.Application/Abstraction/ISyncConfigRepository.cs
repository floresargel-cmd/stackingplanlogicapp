using System;
using System.Data.SqlClient;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines methods for managing synchronization configuration state in the database.
    /// Provides mechanisms for acquiring exclusive locks, retrieving, and updating the last run date for sync operations.
    /// </summary>
    public interface ISyncConfigRepository
    {
        /// <summary>
        /// Acquires an exclusive application lock on a specified resource within the database.
        /// Used to prevent concurrent sync operations on the same resource.
        /// </summary>
        /// <param name="conn">The open SQL connection to use for the lock operation.</param>
        /// <param name="tx">The SQL transaction within which the lock should be acquired.</param>
        /// <param name="resourceKey">A unique key identifying the resource to lock.</param>
        /// <param name="lockTimeoutMs">The timeout in milliseconds to wait for the lock.</param>
        void AcquireExclusiveAppLock(SqlConnection conn, SqlTransaction tx, string resourceKey, int lockTimeoutMs);

        /// <summary>
        /// Retrieves the last run date for a given synchronization key.
        /// </summary>
        /// <param name="conn">The open SQL connection to use for the query.</param>
        /// <param name="tx">The SQL transaction within which the query should be executed.</param>
        /// <param name="syncKey">The key identifying the sync operation.</param>
        /// <returns>The last run date if found; otherwise, null.</returns>
        DateTime? GetLastRunDate(SqlConnection conn, SqlTransaction tx, string syncKey);

        /// <summary>
        /// Inserts or updates the last run date for a given synchronization key.
        /// </summary>
        /// <param name="conn">The open SQL connection to use for the operation.</param>
        /// <param name="tx">The SQL transaction within which the operation should be performed.</param>
        /// <param name="syncKey">The key identifying the sync operation.</param>
        /// <param name="lastRun">The date and time of the last run to record.</param>
        void UpsertLastRun(SqlConnection conn, SqlTransaction tx, string syncKey, DateTime lastRun);
    }
}
