namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script constants for querying saw job data from press databases.
    /// </summary>
    public static class SawJobSqlScripts
    {
        /// <summary>
        /// SQL query to select all saw job records from the SAE01PRESS01 database.
        /// </summary>
        /// <remarks>
        /// Queries the V_saw_JOB view in the APEX database on SAE01PRESS01 server.
        /// </remarks>
        public const string SelectSawJobFromPress01 = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_saw_JOB];";

        /// <summary>
        /// SQL query to select all saw job records from the SAE01PRESS02 database.
        /// </summary>
        /// <remarks>
        /// Queries the V_saw_JOB view in the APEX database on SAE01PRESS02 server.
        /// </remarks>
        public const string SelectSawJobFromPress02 = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_saw_JOB];";

        /// <summary>
        /// SQL query to select saw job records for stack planning from the SAE01PRESS01 database.
        /// </summary>
        /// <remarks>
        /// Queries the V_SAW_JOB_FOR_STACKPLAN view in the APEX database on SAE01PRESS01 server.
        /// This view provides saw job data specifically filtered and formatted for stack plan operations.
        /// </remarks>
        public const string SelectSawJobsForStackPlanFromPress01 = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

        /// <summary>
        /// SQL query to select saw job records for stack planning from the SAE01PRESS02 database.
        /// </summary>
        /// <remarks>
        /// Queries the V_SAW_JOB_FOR_STACKPLAN view in the APEX database on SAE01PRESS02 server.
        /// This view provides saw job data specifically filtered and formatted for stack plan operations.
        /// </remarks>
        public const string SelectSawJobsForStackPlanFromPress02 = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

    }
}
