namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates for querying basket and layer information
    /// from the APEX database. These templates are used to retrieve the most
    /// recent or last completed basket and layer IDs based on job status.
    /// </summary>
    public static class BasketLookupSqlScripts
    {
        /// <summary>
        /// SQL template to select the last (most recent, not completed) basket ID
        /// from the LAYER table, joined with the latest active SAW_JOB.
        /// The template expects a database name as a format argument ({0}).
        /// </summary>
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

        /// <summary>
        /// SQL template to select the last (most recent, not completed) SAW_JOB_ID
        /// from the LAYER table, joined with the latest active SAW_JOB.
        /// The template expects a database name as a format argument ({0}).
        /// </summary>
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

        /// <summary>
        /// SQL template to select the last completed basket ID
        /// from the LAYER table, joined with the latest completed SAW_JOB.
        /// The template expects a database name as a format argument ({0}).
        /// </summary>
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

        /// <summary>
        /// SQL template to select the last completed SAW_JOB_ID
        /// from the LAYER table, joined with the latest completed SAW_JOB.
        /// The template expects a database name as a format argument ({0}).
        /// </summary>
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