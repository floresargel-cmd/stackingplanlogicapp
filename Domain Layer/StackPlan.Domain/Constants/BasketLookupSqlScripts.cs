namespace StackPlan.Domain.Constants
{
    public static class BasketLookupSqlScripts
    {
        public const string SelectLastBasketIdTemplate = @"
            SELECT TOP 1
                l.[BASKET_ID]
            FROM [{0}].[APEX].[dbo].[LAYER] l
            JOIN
            (
                SELECT TOP (1)
                    ID AS SAW_JOB_ID,
                    SONUM,
                    SOITEMNUM,
                    LOT
                FROM [{0}].[APEX].[dbo].[SAW_JOB]
                WHERE START_DT IS NOT NULL
                  AND STOP_DT IS NULL
                ORDER BY START_DT DESC
            ) sj
                ON l.SAW_JOB_ID = sj.SAW_JOB_ID
            ORDER BY l.ID DESC;";

        public const string SelectLastBasketLayerIdTemplate = @"
            SELECT TOP 1
                l.SAW_JOB_ID
            FROM [{0}].[APEX].[dbo].[LAYER] l
            JOIN
            (
                SELECT TOP (1)
                    ID AS SAW_JOB_ID,
                    SONUM,
                    SOITEMNUM,
                    LOT
                FROM [{0}].[APEX].[dbo].[SAW_JOB]
                WHERE START_DT IS NOT NULL
                  AND STOP_DT IS NULL
                ORDER BY START_DT DESC
            ) sj
                ON l.SAW_JOB_ID = sj.SAW_JOB_ID
            ORDER BY l.ID DESC;";

        public const string SelectLastCompletedBasketIdTemplate = @"
            SELECT TOP 1
                l.[BASKET_ID]
            FROM [{0}].[APEX].[dbo].[LAYER] l
            JOIN
            (
                SELECT TOP (1)
                    [ID] AS SAW_JOB_ID,
                    [SONUM],
                    [SOITEMNUM],
                    [LOT]
                FROM [{0}].[APEX].[dbo].[SAW_JOB]
                WHERE START_DT IS NOT NULL
                  AND STOP_DT IS NOT NULL
                ORDER BY STOP_DT DESC
            ) sj
                ON l.SAW_JOB_ID = sj.SAW_JOB_ID
            ORDER BY l.ID DESC;";

        public const string SelectLastCompletedBasketLayerIdTemplate = @"
            SELECT TOP 1
                l.SAW_JOB_ID
            FROM [{0}].[APEX].[dbo].[LAYER] l
            JOIN
            (
                SELECT TOP (1)
                    [ID] AS SAW_JOB_ID,
                    [SONUM],
                    [SOITEMNUM],
                    [LOT]
                FROM [{0}].[APEX].[dbo].[SAW_JOB]
                WHERE START_DT IS NOT NULL
                  AND STOP_DT IS NOT NULL
                ORDER BY STOP_DT DESC
            ) sj
                ON l.SAW_JOB_ID = sj.SAW_JOB_ID
            ORDER BY l.ID DESC;";
    }
}