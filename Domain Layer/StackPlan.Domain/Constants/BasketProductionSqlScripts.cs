namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script templates for basket production operations.
    /// Provides queries for calculating basket piece counts, updating production records,
    /// and managing production statuses.
    /// </summary>
    public static class BasketProductionSqlScripts
    {
        /// <summary>
        /// SQL template to calculate the total sum of pieces (PCS) for a specific basket and layer.
        /// </summary>
        /// <remarks>
        /// This is a parameterized template where {0} should be replaced with the database name.
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@basketId - The unique identifier of the basket</description></item>
        /// <item><description>@layerID - The saw job identifier for the layer</description></item>
        /// </list>
        /// <para>Returns: The sum of all PCS values for the specified basket and layer, or 0 if null.</para>
        /// </remarks>
        public const string SelectBasketPcsSumTemplate = @"
SELECT SUM(ISNULL(PCS, 0))
FROM [{0}].[APEX].[dbo].[LAYER]
WHERE BASKET_ID = @basketId
  AND SAW_JOB_ID = @layerID;";

        /// <summary>
        /// SQL script to update production records with basket data and reset basket-related fields.
        /// Sets the total quantity from basket count and resets quantity in baskets to 0 with status 0.
        /// </summary>
        /// <remarks>
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@sumPCS - The total piece count to set</description></item>
        /// <item><description>@sonum - The sales order number</description></item>
        /// <item><description>@die - The die identifier</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// <para>Updates the epicsProduction2 table to reflect completed basket processing.</para>
        /// </remarks>
        public const string UpdateProductionFromBasket = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET totalQuantity = @sumPCS,
    quantityInBaskets = 0,
    status = 0
WHERE sonum = @sonum
  AND DIE = @die
  AND pressNum = @pressNum;";

        /// <summary>
        /// SQL script to update the status of prior production orders to completed (status 5).
        /// Marks all production orders with lower order numbers as completed for a specific press.
        /// </summary>
        /// <remarks>
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@pressNum - The press number to filter by</description></item>
        /// <item><description>@ppos - The production order position threshold</description></item>
        /// </list>
        /// <para>Sets status to 5 (completed) for all orders before the specified production order.</para>
        /// </remarks>
        public const string UpdatePriorStatuses = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET status = 5
WHERE pressNum = @pressNum
  AND productionOrder < @ppos;";
    }
}
