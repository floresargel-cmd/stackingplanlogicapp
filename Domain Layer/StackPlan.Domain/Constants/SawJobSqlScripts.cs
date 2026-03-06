namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for querying saw job data from APEX database systems.
    /// </summary>
    /// <remarks>
    /// This class provides SQL queries to retrieve saw job information from different press databases
    /// for stack planning operations.
    /// </remarks>
    public static class SawJobSqlScripts
    {
        /// <summary>
        /// SQL query to retrieve all saw jobs from the Press 01 APEX database.
        /// </summary>
        /// <remarks>
        /// Queries the V_SAW_JOB_FOR_STACKPLAN view on the SAE01PRESS01 server.
        /// </remarks>
        public const string SelectSawJobsFromPress01 = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

        /// <summary>
        /// SQL query to retrieve all saw jobs from the Press 02 APEX database.
        /// </summary>
        /// <remarks>
        /// Queries the V_SAW_JOB_FOR_STACKPLAN view on the SAE01PRESS02 server.
        /// </remarks>
        public const string SelectSawJobsFromPress02 = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

    }
}
