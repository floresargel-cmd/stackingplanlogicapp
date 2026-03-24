namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL scripts for retrieving the current and previous saw job statuses
    /// for Press 01 and Press 02 from the respective databases.
    /// </summary>
    public static class SawJobStatusSqlScripts
    {
        /// <summary>
        /// SQL script to select the current (active) saw job for Press 01.
        /// Retrieves the top record where the job has started but not yet stopped.
        /// </summary>
        public const string SelectCurrentSawJobPress01 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS01].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NULL;";

        /// <summary>
        /// SQL script to select the most recent completed saw job for Press 01.
        /// Retrieves the top record where the job has both a start and stop date,
        /// ordered by the most recent stop date.
        /// </summary>
        public const string SelectPreviousSawJobPress01 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS01].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NOT NULL
            ORDER BY STOP_DT DESC;";

        /// <summary>
        /// SQL script to select the current (active) saw job for Press 02.
        /// Retrieves the top record where the job has started but not yet stopped.
        /// </summary>
        public const string SelectCurrentSawJobPress02 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS02].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NULL;";

        /// <summary>
        /// SQL script to select the most recent completed saw job for Press 02.
        /// Retrieves the top record where the job has both a start and stop date,
        /// ordered by the most recent stop date.
        /// </summary>
        public const string SelectPreviousSawJobPress02 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS02].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NOT NULL
            ORDER BY STOP_DT DESC;";
    }
}
