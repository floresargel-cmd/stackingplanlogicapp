namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL query templates for retrieving basket and layer information from the APEX database.
    /// All queries use parameterized database names via string formatting with placeholder {0}.
    /// </summary>
    public static class BasketLookupSqlScripts
    {
        /// <summary>
        /// SQL query template to retrieve the BASKET_ID from the most recent layer 
        /// associated with the currently active (started but not completed) SAW_JOB.
        /// The query joins the LAYER table with SAW_JOB table where START_DT is not null 
        /// and STOP_DT is null, indicating an in-progress job.
        /// </summary>
        /// <remarks>
        /// Parameter {0}: Database name to be formatted into the query.
        /// Returns: BASKET_ID of the most recent layer for the active saw job.
        /// </remarks>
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
        /// SQL query template to retrieve the SAW_JOB_ID from the most recent layer 
        /// associated with the currently active (started but not completed) SAW_JOB.
        /// The query joins the LAYER table with SAW_JOB table where START_DT is not null 
        /// and STOP_DT is null, indicating an in-progress job.
        /// </summary>
        /// <remarks>
        /// Parameter {0}: Database name to be formatted into the query.
        /// Returns: SAW_JOB_ID of the most recent layer for the active saw job.
        /// </remarks>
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
        /// SQL query template to retrieve the BASKET_ID from the most recent layer 
        /// associated with the most recently completed SAW_JOB.
        /// The query joins the LAYER table with SAW_JOB table where both START_DT and STOP_DT 
        /// are not null, indicating a completed job.
        /// </summary>
        /// <remarks>
        /// Parameter {0}: Database name to be formatted into the query.
        /// Returns: BASKET_ID of the most recent layer for the last completed saw job.
        /// </remarks>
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
        /// SQL query template to retrieve the SAW_JOB_ID from the most recent layer 
        /// associated with the most recently completed SAW_JOB.
        /// The query joins the LAYER table with SAW_JOB table where both START_DT and STOP_DT 
        /// are not null, indicating a completed job.
        /// </summary>
        /// <remarks>
        /// Parameter {0}: Database name to be formatted into the query.
        /// Returns: SAW_JOB_ID of the most recent layer for the last completed saw job.
        /// </remarks>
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