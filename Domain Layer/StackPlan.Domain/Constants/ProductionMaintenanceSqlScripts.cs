namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL scripts used for production maintenance operations.
    /// These scripts update and maintain production data in the epicsProduction2 table.
    /// </summary>
    public static class ProductionMaintenanceSqlScripts
    {
        /// <summary>
        /// Updates the linear density field in epicsProduction2 by selecting the greater value 
        /// between the actual weight and print weight from the Die table in the Epics database.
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
        /// Updates the total quantity in epicsProduction2 from the LayerSummary table.
        /// Only updates records where the summed layer summary total exceeds the current total quantity.
        /// Groups by press number, die number, and sales order number.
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
        /// Stored procedure name for updating profile code spacers in the production data.
        /// </summary>
        public const string UpdateProfileCodeSpacersStoredProcedure = "dbo.UpdateProfileCodeSpacers";

        /// <summary>
        /// Marks production rows with length greater than 7619 (25 feet) and their immediate next rows 
        /// as requiring placement on the next basket. Uses window functions to identify sequential rows 
        /// within each press number ordered by production order.
        /// </summary>
        public const string MarkLongLengthRowsAsOnNextBasket = @"
            WITH CTE AS
            (
                SELECT
                    *,
                    LEAD([tid]) OVER (PARTITION BY [pressnum] ORDER BY [productionorder]) AS NextTid
                FROM [StackPlan].[dbo].[epicsProduction2]
            ),
            ToUpdate AS
            (
                SELECT tid
                FROM CTE
                WHERE [length] > 7619

                UNION ALL

                SELECT NextTid
                FROM CTE
                WHERE [length] > 7619
                  AND NextTid IS NOT NULL
            )
            UPDATE ep
            SET [onNextBasket] = 1
            FROM [StackPlan].[dbo].[epicsProduction2] ep
            INNER JOIN ToUpdate tu
                ON ep.tid = tu.tid;";
    }
}
