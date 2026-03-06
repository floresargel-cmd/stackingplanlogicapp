namespace StackPlan.Domain.Constants
{
    public static class SqlScripts
    {
        public const string AcquireExclusiveAppLock = @"
			DECLARE @Result INT;

			EXEC @Result = sp_getapplock
				@Resource = @Resource,
				@LockMode = 'Exclusive',
				@LockOwner = 'Transaction',
				@LockTimeout = @LockTimeout;

			SELECT @Result;";

        public const string GetLastRunDate = @"
			SELECT CAST(last_run AS DATE)
			FROM dbo.sync_config
			WHERE sync_key = @sync_key;";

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
