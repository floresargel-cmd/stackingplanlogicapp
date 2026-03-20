namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains constant SQL scripts and stored procedure names used by
    /// <see cref="StackPlan.Application.Services.ProductionMaintenanceService"/> to synchronize
    /// and correct production data in the <c>[StackPlan].[dbo].[epicsProduction2]</c> table.
    /// </summary>
    /// <remarks>
    /// Each script targets the <c>epicsProduction2</c> table and is designed to be executed within
    /// a SQL transaction with deadlock retry logic via an <c>ISqlExecutionStrategy</c>.
    /// </remarks>
    public static class ProductionMaintenanceSqlScripts
    {
        /// <summary>
        /// SQL script that updates the <c>linearDencity</c> column in <c>[epicsProduction2]</c>
        /// using die weight data from <c>[Epics].[foy].[Die]</c>.
        /// </summary>
        /// <remarks>
        /// For each row where <c>ep.die</c> matches <c>die_data.dienum</c>, the greater of
        /// <c>ActWt</c> (actual weight) and <c>PrintWt</c> (print weight) is selected and
        /// cast to <c>FLOAT</c> as the new linear density value.
        /// </remarks>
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
        /// SQL script that updates the <c>totalQuantity</c> column in <c>[epicsProduction2]</c>
        /// by aggregating <c>total_pcs</c> from the <c>[LayerSummary]</c> table.
        /// </summary>
        /// <remarks>
        /// Rows are joined on <c>pressNum</c>, <c>die</c>/<c>dienumber</c>, and <c>soNum</c>.
        /// The update is applied only when the summed <c>total_pcs</c> from <c>LayerSummary</c>
        /// exceeds the current <c>totalQuantity</c> value in <c>epicsProduction2</c>.
        /// </remarks>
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
        /// The fully qualified name of the stored procedure that updates profile code spacer
        /// configurations in <c>[epicsProduction2]</c>.
        /// </summary>
        /// <remarks>
        /// This constant is passed as a <see cref="System.Data.CommandType.StoredProcedure"/>
        /// command rather than inline SQL.
        /// </remarks>
        public const string UpdateProfileCodeSpacersStoredProcedure = "dbo.UpdateProfileCodeSpacers";

        /// <summary>
        /// SQL batch script that marks rows in <c>[epicsProduction2]</c> as requiring placement
        /// on the next basket by setting <c>onNextBasket = 1</c>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The script identifies rows whose <c>[length]</c> exceeds 7619 as well as their
        /// immediately following row (determined by <c>LEAD</c> over <c>productionorder</c>
        /// and <c>tid</c>, partitioned by <c>pressnum</c>). Both the long-length row and its
        /// successor are collected into a temporary table <c>#TargetRows</c>.
        /// </para>
        /// <para>
        /// A unique clustered index is created on <c>#TargetRows</c> before the final
        /// <c>UPDATE</c>, which applies <c>UPDLOCK</c> and <c>ROWLOCK</c> hints and only
        /// modifies rows where <c>onNextBasket</c> is not already set to <c>1</c>.
        /// </para>
        /// </remarks>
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
