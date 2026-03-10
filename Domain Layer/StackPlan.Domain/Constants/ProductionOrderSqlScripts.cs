namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for managing production order updates in the epicsProduction2 table.
    /// </summary>
    public static class ProductionOrderSqlScripts
    {
        /// <summary>
        /// Updates the production order for a previous job identified by sales order number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@newProductionOrder: The new production order value to set</description></item>
        /// <item><description>@prevSonum: The sales order number of the previous job</description></item>
        /// <item><description>@prevDie: The die identifier of the previous job</description></item>
        /// <item><description>@pressNum: The press number</description></item>
        /// </list>
        /// </remarks>
        public const string UpdatePreviousJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum
              AND DIE = @prevDie
              AND pressNum = @pressNum;";

        /// <summary>
        /// Updates the production order for the current job identified by sales order number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@nextProductionOrder: The next production order value to set</description></item>
        /// <item><description>@currSonum: The sales order number of the current job</description></item>
        /// <item><description>@currDie: The die identifier of the current job</description></item>
        /// <item><description>@pressNum: The press number</description></item>
        /// </list>
        /// </remarks>
        public const string UpdateCurrentJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @nextProductionOrder
            WHERE sonum = @currSonum
              AND DIE = @currDie
              AND pressNum = @pressNum;";

        /// <summary>
        /// Adjusts the production order for a previous job identified by sales order number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@newProductionOrder: The adjusted production order value to set</description></item>
        /// <item><description>@prevSonum: The sales order number of the previous job</description></item>
        /// <item><description>@prevDie: The die identifier of the previous job</description></item>
        /// <item><description>@pressNum: The press number</description></item>
        /// </list>
        /// </remarks>
        public const string AdjustPreviousJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum
              AND DIE = @prevDie
              AND pressNum = @pressNum;";

        /// <summary>
        /// Adjusts the production order for a previous job when dealing with negative adjustments,
        /// identified by sales order number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@newProductionOrder: The adjusted production order value to set (for negative scenarios)</description></item>
        /// <item><description>@prevSonum: The sales order number of the previous job</description></item>
        /// <item><description>@prevDie: The die identifier of the previous job</description></item>
        /// <item><description>@pressNum: The press number</description></item>
        /// </list>
        /// </remarks>
        public const string AdjustPreviousJobProductionOrderNegative = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum
              AND DIE = @prevDie
              AND pressNum = @pressNum;";
    }
}
