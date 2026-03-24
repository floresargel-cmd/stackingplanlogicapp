namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script constants for retrieving saw job data from different database sources.
    /// </summary>
    public static class SawJobSqlScripts
    {
        /// <summary>
        /// SQL script to select all saw job records from the Press 01 database view.
        /// </summary>
        public const string SelectSawJobFromPress01 = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_saw_JOB];";

        /// <summary>
        /// SQL script to select all saw job records from the Press 02 database view.
        /// </summary>
        public const string SelectSawJobFromPress02 = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_saw_JOB];";

        /// <summary>
        /// SQL script to select saw jobs relevant for stack planning from the Press 01 database view.
        /// </summary>
        public const string SelectSawJobsForStackPlanFromPress01 = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

        /// <summary>
        /// SQL script to select saw jobs relevant for stack planning from the Press 02 database view.
        /// </summary>
        public const string SelectSawJobsForStackPlanFromPress02 = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

    }
}
