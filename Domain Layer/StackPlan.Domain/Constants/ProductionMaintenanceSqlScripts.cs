namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants used for production maintenance operations in the Stacking Plan application.
    /// These scripts are intended for use with the [StackPlan].[dbo].[epicsProduction2] and related tables.
    /// </summary>
    public static class ProductionMaintenanceSqlScripts
    {
        /// <summary>
        /// SQL script to update the <c>linearDencity</c> field in <c>epicsProduction2</c> table
        /// based on the greater value between <c>ActWt</c> and <c>PrintWt</c> from the <c>Die</c> table.
        /// </summary>
        public const string UpdateLinearDensityFromDieWeights = @"
            UPDATE ep
            SET linearDencity = CAST(
                CASE 
                    WHEN die_data.ActWt > die_data.PrintWt THEN die_data.ActWt
                    ELSE die_data.PrintWt
                END AS FLOAT
            )
            FROM [StackPlan].[dbo].[epicsProduction2] ep
            INNER JOIN [Epics].[foy].[Die] die_data
                ON CAST(ep.die AS VARCHAR(50)) = die_data.dienum;";

        /// <summary>
        /// SQL script to update the <c>totalQuantity</c> field in <c>epicsProduction2</c> table
        /// using the sum of <c>total_pcs</c> from the <c>LayerSummary</c> table, grouped by press, die, and sales order.
        /// Only updates rows where the new sum is greater than the current <c>totalQuantity</c>.
        /// </summary>
        public const string UpdateTotalQuantityFromLayerSummary = @"
            UPDATE ep
            SET ep.totalQuantity = ls.sum_total_pcs
            FROM [StackPlan].[dbo].[epicsProduction2] ep
            INNER JOIN
            (
                SELECT
                    pressnum,
                    dienumber,
                    sonum,
                    SUM(total_pcs) AS sum_total_pcs
                FROM [StackPlan].[dbo].[LayerSummary]
                GROUP BY pressnum, dienumber, sonum
            ) ls
                ON ep.pressNum = ls.pressnum
               AND ep.die = ls.dienumber
               AND ep.soNum = ls.sonum
            WHERE ls.sum_total_pcs > ep.totalQuantity;";

        /// <summary>
        /// Name of the stored procedure used to update profile code spacers in the database.
        /// </summary>
        public const string UpdateProfileCodeSpacersStoredProcedure = "dbo.UpdateProfileCodeSpacers";

        /// <summary>
        /// SQL script to mark rows in <c>epicsProduction2</c> as <c>onNextBasket</c> if their length exceeds 7619,
        /// or if they immediately follow such a row within the same press. Uses a temporary table and window functions
        /// to identify and update the relevant rows.
        /// </summary>
        public const string MarkLongLengthRowsAsOnNextBasket = @"
          IF OBJECT_ID('tempdb..#TargetRows') IS NOT NULL
    DROP TABLE #TargetRows;

;WITH OrderedRows AS
(
    SELECT
        tid,
        pressnum,
        productionorder,
        [length],
        LEAD(tid) OVER
        (
            PARTITION BY pressnum
            ORDER BY productionorder, tid
        ) AS NextTid
    FROM [StackPlan].[dbo].[epicsProduction2]
)
SELECT DISTINCT tid
INTO #TargetRows
FROM
(
    SELECT tid
    FROM OrderedRows
    WHERE [length] > 7619

    UNION ALL

    SELECT NextTid
    FROM OrderedRows
    WHERE [length] > 7619
      AND NextTid IS NOT NULL
) X;

CREATE UNIQUE CLUSTERED INDEX IX_TargetRows_tid
    ON #TargetRows(tid);

UPDATE ep
SET ep.[onNextBasket] = 1
FROM [StackPlan].[dbo].[epicsProduction2] ep WITH (UPDLOCK, ROWLOCK)
INNER JOIN #TargetRows t
    ON ep.tid = t.tid
WHERE ISNULL(ep.[onNextBasket], 0) <> 1;";
    }
}
