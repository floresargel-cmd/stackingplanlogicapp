namespace StackPlan.Domain.Constants
{
    public static class SawJobSqlScripts
    {
        public const string SelectSawJobFromPress01 = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_saw_JOB];";

        public const string SelectSawJobFromPress02 = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_saw_JOB];";

        public const string SelectSawJobsForStackPlanFromPress01 = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

        public const string SelectSawJobsForStackPlanFromPress02 = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN];";

    }
}
