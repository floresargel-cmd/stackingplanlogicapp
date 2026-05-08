namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates for managing and updating the status of baskets and jobs
    /// within the StackPlan application domain. These scripts are used to perform operations
    /// such as summing PCS values for other baskets, updating the status and quantity of the
    /// current job's basket, and updating prior statuses for the current basket.
    /// </summary>
    public static class CurrentBasketStatusSqlScripts
    {
        /// <summary>
        /// SQL template to select the sum of PCS (pieces) from the LAYER table for all baskets
        /// except the current one, filtered by the specified SAW_JOB_ID (layerID).
        /// The database name is provided as a format argument.
        /// </summary>
        public const string SelectOtherBasketPcsSumTemplate = @"
SELECT 
    SUM(total_pcs) AS total_in_baskets
FROM StackPlan.dbo.LayerSummary
WHERE sonum =
(
    SELECT TOP 1 ls.sonum
    FROM StackPlan.dbo.LayerSummary ls
    WHERE ls.id =
    (
        SELECT TOP 1 id
        FROM [sae01press02].[apex].[dbo].[layer]
        WHERE SAW_JOB_ID = @layerID 
          AND BASKET_ID <>  @currentBasket
    )
)";


        /// <summary>
        /// SQL script to update the quantity and status of a job's basket in the epicsProduction2 table.
        /// If no rows are affected by the update, an insert is performed to add a new record with the
        /// provided values. The status is set to 0 for the current job's basket.
        /// </summary>
        public const string UpdateCurrentJobBasketStatus = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET quantityInBaskets = @sumPCS,
    status = 0
WHERE sonum = @sonum
  AND die = @die
  AND pressNum = @pressNum;

IF @@ROWCOUNT = 0
BEGIN
    INSERT INTO [StackPlan].[dbo].[epicsProduction2]
    (
        sonum,
        die,
        pressNum,
        quantityInBaskets,
        status
    )
    VALUES
    (
        @sonum,
        @die,
        @pressNum,
        @sumPCS,
        0
    );
END
";

        /// <summary>
        /// SQL script to update the status of prior production orders for the current basket.
        /// Sets the status to 5 for all records in epicsProduction2 where the press number matches
        /// and the production order is less than the current position (cpos).
        /// </summary>
        public const string UpdatePriorStatusesForCurrentBasket = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET status = 5
WHERE pressNum = @pressNum
  AND productionOrder < @cpos;";
    }
}
