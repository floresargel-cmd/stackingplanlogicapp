namespace StackPlan.Domain.Constants
{
    public static class SawJobStatusSqlScripts
    {
        public const string SelectCurrentSawJobPress01 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS01].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NULL;";

        public const string SelectPreviousSawJobPress01 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS01].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NOT NULL
            ORDER BY STOP_DT DESC;";

        public const string SelectCurrentSawJobPress02 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS02].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NULL;";

        public const string SelectPreviousSawJobPress02 = @"
            SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
            FROM [SAE01PRESS02].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL
              AND STOP_DT IS NOT NULL
            ORDER BY STOP_DT DESC;";
    }
}
