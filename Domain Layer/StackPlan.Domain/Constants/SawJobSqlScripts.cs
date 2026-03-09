namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for querying saw job data from different press database servers.
    /// </summary>
    public static class SawJobSqlScripts
    {
        /// <summary>
        /// SQL query to retrieve all saw jobs from the PRESS01 server's APEX database.
        /// Queries the V_SAW_JOB_FOR_STACKPLAN view.
        /// </summary>
        public const string SelectSawJobsFromPress01 = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

        /// <summary>
        /// SQL query to retrieve all saw jobs from the PRESS02 server's APEX database.
        /// Queries the V_SAW_JOB_FOR_STACKPLAN view.
        /// </summary>
        public const string SelectSawJobsFromPress02 = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

        /// <summary>
        /// SQL query to retrieve saw job information from the PRESS01 server's APEX database.
        /// Queries the V_saw_JOB view.
        /// </summary>
        public const string SelectSawJobFromPress01 = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_saw_JOB];";

    }
}
