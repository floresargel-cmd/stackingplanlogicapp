namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL scripts for maintaining and updating production data.
    /// These scripts synchronize data between the StackPlan database and external data sources.
    /// </summary>
    public static class ProductionMaintenanceSqlScripts
    {
        /// <summary>
        /// Updates the linear density field in the epicsProduction2 table based on die weight data.
        /// Selects the maximum value between actual weight (ActWt) and print weight (PrintWt) from the Die table.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This script performs the following operations:
        /// - Joins epicsProduction2 with the Epics.foy.Die table on die number
        /// - Compares ActWt and PrintWt from the Die table
        /// - Updates linearDencity with the higher of the two weight values
        /// </para>
        /// <para>
        /// Tables involved:
        /// - StackPlan.dbo.epicsProduction2 (target table)
        /// - Epics.foy.Die (source table for weight data)
        /// </para>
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
        /// Updates the total quantity in the epicsProduction2 table from aggregated LayerSummary data.
        /// Only updates records where the calculated sum exceeds the current totalQuantity value.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This script performs the following operations:
        /// - Aggregates total_pcs from LayerSummary by press number, die number, and sales order number
        /// - Joins the aggregated results with epicsProduction2 on matching keys
        /// - Updates totalQuantity only when the new sum is greater than the existing value
        /// </para>
        /// <para>
        /// Tables involved:
        /// - StackPlan.dbo.epicsProduction2 (target table)
        /// - StackPlan.dbo.LayerSummary (source table for aggregation)
        /// </para>
        /// <para>
        /// Join conditions:
        /// - pressNum = pressnum
        /// - die = dienumber
        /// - soNum = sonum
        /// </para>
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
    }
}
