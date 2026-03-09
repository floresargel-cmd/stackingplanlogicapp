namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for managing production order updates in the epicsProduction2 table.
    /// </summary>
    public static class ProductionOrderSqlScripts
    {
        /// <summary>
        /// Updates the production order for a previous job based on sales order number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@newProductionOrder - The new production order value to set</description></item>
        /// <item><description>@prevSonum - The previous sales order number</description></item>
        /// <item><description>@prevDie - The previous die identifier</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// </remarks>
        public const string UpdatePreviousJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum
              AND DIE = @prevDie
              AND pressNum = @pressNum;";

        /// <summary>
        /// Updates the production order for the current job based on sales order number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@nextProductionOrder - The next production order value to set</description></item>
        /// <item><description>@currSonum - The current sales order number</description></item>
        /// <item><description>@currDie - The current die identifier</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// </remarks>
        public const string UpdateCurrentJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @nextProductionOrder
            WHERE sonum = @currSonum
              AND DIE = @currDie
              AND pressNum = @pressNum;";

        /// <summary>
        /// Adjusts the production order for a previous job based on sales order number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@newProductionOrder - The new production order value to set</description></item>
        /// <item><description>@prevSonum - The previous sales order number</description></item>
        /// <item><description>@prevDie - The previous die identifier</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// </remarks>
        public const string AdjustPreviousJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum
              AND DIE = @prevDie
              AND pressNum = @pressNum;";
    }
}
