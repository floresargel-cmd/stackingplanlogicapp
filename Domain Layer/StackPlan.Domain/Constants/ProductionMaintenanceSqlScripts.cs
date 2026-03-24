namespace StackPlan.Domain.Constants
{
    public static class ProductionMaintenanceSqlScripts
    {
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

        public const string UpdateProfileCodeSpacersStoredProcedure = "dbo.UpdateProfileCodeSpacers";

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
