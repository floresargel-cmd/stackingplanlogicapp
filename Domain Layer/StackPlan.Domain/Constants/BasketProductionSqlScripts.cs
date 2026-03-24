namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates related to basket production operations.
    /// These scripts are used for querying and updating production data in the StackPlan system.
    /// </summary>
    public static class BasketProductionSqlScripts
    {
        /// <summary>
        /// SQL template to select the sum of PCS (pieces) for a specific basket and layer.
        /// The template expects the database name as a format argument and uses parameters for basket and layer IDs.
        /// </summary>
        public const string SelectBasketPcsSumTemplate = @"
SELECT SUM(ISNULL(PCS, 0))
FROM [{0}].[APEX].[dbo].[LAYER]
WHERE BASKET_ID = @basketId
  AND SAW_JOB_ID = @layerID;";

        /// <summary>
        /// SQL script to update the production record in the epicsProduction2 table
        /// with the total quantity from baskets, resetting basket quantities and status.
        /// Uses parameters for sales order number, die, press number, and the sum of PCS.
        /// </summary>
        public const string UpdateProductionFromBasket = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET totalQuantity = @sumPCS,
    quantityInBaskets = 0,
    status = 0
WHERE sonum = @sonum
  AND DIE = @die
  AND pressNum = @pressNum;";

        /// <summary>
        /// SQL script to update the status of prior production orders for a given press number.
        /// Sets the status to 5 for all orders with a production order less than the specified value.
        /// </summary>
        public const string UpdatePriorStatuses = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET status = 5
WHERE pressNum = @pressNum
  AND productionOrder < @ppos;";
    }
}
