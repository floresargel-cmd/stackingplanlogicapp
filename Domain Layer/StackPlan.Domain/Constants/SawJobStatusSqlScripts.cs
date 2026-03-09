namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for querying saw job status information from APEX database.
    /// Provides queries for retrieving current (in-progress) and previous (completed) saw jobs
    /// from both PRESS01 and PRESS02 systems.
    /// </summary>
    public static class SawJobStatusSqlScripts
    {
        /// <summary>
        /// SQL query to retrieve the current (in-progress) saw job from PRESS01.
        /// Returns the most recent job where START_DT is set but STOP_DT is NULL,
        /// indicating the job is currently running.
        /// Returns SONUM, SOITEMNUM, and LOT information.
        /// </summary>
        public const string SelectCurrentSawJobPress01 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS01].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NULL;";

        /// <summary>
        /// SQL query to retrieve the most recent completed saw job from PRESS01.
        /// Returns the last job where both START_DT and STOP_DT are set,
        /// ordered by STOP_DT in descending order.
        /// Returns SONUM, SOITEMNUM, and LOT information.
        /// </summary>
        public const string SelectPreviousSawJobPress01 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS01].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NOT NULL
            ORDER BY STOP_DT DESC;";

        /// <summary>
        /// SQL query to retrieve the current (in-progress) saw job from PRESS02.
        /// Returns the most recent job where START_DT is set but STOP_DT is NULL,
        /// indicating the job is currently running.
        /// Returns SONUM, SOITEMNUM, and LOT information.
        /// </summary>
        public const string SelectCurrentSawJobPress02 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS02].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NULL;";

        /// <summary>
        /// SQL query to retrieve the most recent completed saw job from PRESS02.
        /// Returns the last job where both START_DT and STOP_DT are set,
        /// ordered by STOP_DT in descending order.
        /// Returns SONUM, SOITEMNUM, and LOT information.
        /// </summary>
        public const string SelectPreviousSawJobPress02 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS02].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NOT NULL
            ORDER BY STOP_DT DESC;";
    }
}
