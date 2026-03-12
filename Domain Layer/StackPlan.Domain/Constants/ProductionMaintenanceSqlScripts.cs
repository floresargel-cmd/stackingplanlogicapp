namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL scripts for production maintenance operations in the StackPlan system.
    /// </summary>
    public static class ProductionMaintenanceSqlScripts
    {
        /// <summary>
        /// SQL script that updates the linear density values in the epicsProduction2 table 
        /// based on die weight data from the Epics database.
        /// </summary>
        /// <remarks>
        /// This script performs the following operations:
        /// <list type="bullet">
        /// <item><description>Joins the StackPlan.dbo.epicsProduction2 table with Epics.foy.Die table on die number</description></item>
        /// <item><description>Updates the linearDencity field with the greater value between ActWt (Actual Weight) and PrintWt (Print Weight)</description></item>
        /// <item><description>Casts the selected weight value to FLOAT for proper decimal precision</description></item>
        /// </list>
        /// The script ensures that the most accurate weight measurement is used for linear density calculations.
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
    }
}
