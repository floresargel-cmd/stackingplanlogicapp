namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL query scripts for retrieving saw job data from different press databases.
    /// </summary>
    public static class SawJobSqlScripts
    {
        /// <summary>
        /// SQL query to retrieve all saw jobs from the SAE01PRESS01 database for stack planning.
        /// Queries the V_SAW_JOB_FOR_STACKPLAN view in the APEX database.
        /// </summary>
        public const string SelectSawJobsFromPress01 = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

        /// <summary>
        /// SQL query to retrieve all saw jobs from the SAE01PRESS02 database for stack planning.
        /// Queries the V_SAW_JOB_FOR_STACKPLAN view in the APEX database.
        /// </summary>
        public const string SelectSawJobsFromPress02 = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

        /// <summary>
        /// SQL query to retrieve saw job details from the SAE01PRESS01 database.
        /// Queries the V_saw_JOB view in the APEX database.
        /// </summary>
        public const string SelectSawJobFromPress01 = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_saw_JOB];";

        /// <summary>
        /// SQL query to retrieve saw job details from the SAE01PRESS02 database.
        /// Queries the V_saw_JOB view in the APEX database.
        /// </summary>
        public const string SelectSawJobFromPress02 = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_saw_JOB];";


    }
}
