namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides constant SQL script strings used for application-level database operations.
    /// </summary>
    public static class SqlScripts
    {
        /// <summary>
        /// SQL script to acquire an exclusive application lock using <c>sp_getapplock</c>.
        /// This is typically used to ensure that only one process can perform a critical section
        /// of work at a time within a transaction scope.
        /// 
        /// Parameters:
        /// - @Resource: The name of the lock resource.
        /// - @LockTimeout: The timeout (in milliseconds) to wait for the lock.
        /// 
        /// Returns:
        /// - The result code from <c>sp_getapplock</c> indicating lock acquisition status.
        /// </summary>
        public const string AcquireExclusiveAppLock = @"
			DECLARE @Result INT;

			EXEC @Result = sp_getapplock
				@Resource = @Resource,
				@LockMode = 'Exclusive',
				@LockOwner = 'Transaction',
				@LockTimeout = @LockTimeout;

			SELECT @Result;";

        /// <summary>
        /// SQL script to retrieve the last run date for a given synchronization key from the <c>sync_config</c> table.
        /// 
        /// Parameters:
        /// - @sync_key: The synchronization key to look up.
        /// 
        /// Returns:
        /// - The <c>last_run</c> date as a <c>DATE</c> value.
        /// </summary>
        public const string GetLastRunDate = @"
			SELECT CAST(last_run AS DATE)
			FROM dbo.sync_config
			WHERE sync_key = @sync_key;";

        /// <summary>
        /// SQL script to insert or update the <c>last_run</c> value for a given synchronization key in the <c>sync_config</c> table.
        /// Uses a <c>MERGE</c> statement to perform an upsert operation.
        /// 
        /// Parameters:
        /// - @sync_key: The synchronization key to upsert.
        /// - @last_run: The new last run date to set.
        /// </summary>
        public const string UpsertLastRun = @"
			MERGE dbo.sync_config AS target
			USING (SELECT @sync_key AS sync_key, @last_run AS last_run) AS source
				ON target.sync_key = source.sync_key
			WHEN MATCHED THEN
				UPDATE SET last_run = source.last_run
			WHEN NOT MATCHED THEN
				INSERT (sync_key, last_run)
				VALUES (source.sync_key, source.last_run);";
    }
}
