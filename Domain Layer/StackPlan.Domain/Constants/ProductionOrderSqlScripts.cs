namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL scripts for managing production orders in the epicsProduction2 table.
    /// These scripts handle updating, adjusting, and shifting production order sequences.
    /// </summary>
    public static class ProductionOrderSqlScripts
    {
        /// <summary>
        /// Updates the production order for a previous job identified by SO number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@newProductionOrder - The new production order value to set</description></item>
        /// <item><description>@prevSonum - The SO number of the previous job</description></item>
        /// <item><description>@prevDie - The die identifier of the previous job</description></item>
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
        /// Updates the production order for the current job identified by SO number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@nextProductionOrder - The new production order value to set</description></item>
        /// <item><description>@currSonum - The SO number of the current job</description></item>
        /// <item><description>@currDie - The die identifier of the current job</description></item>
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
        /// Adjusts the production order for a previous job to a new value.
        /// Used when reordering jobs in the production sequence.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@newProductionOrder - The adjusted production order value</description></item>
        /// <item><description>@prevSonum - The SO number of the previous job</description></item>
        /// <item><description>@prevDie - The die identifier of the previous job</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// </remarks>
        public const string AdjustPreviousJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum
              AND DIE = @prevDie
              AND pressNum = @pressNum;";

        /// <summary>
        /// Adjusts the production order for a previous job in scenarios involving negative direction movements.
        /// Used when moving jobs backward in the production sequence.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@newProductionOrder - The adjusted production order value</description></item>
        /// <item><description>@prevSonum - The SO number of the previous job</description></item>
        /// <item><description>@prevDie - The die identifier of the previous job</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// </remarks>
        public const string AdjustPreviousJobProductionOrderNegative = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum
              AND DIE = @prevDie
              AND pressNum = @pressNum;";

        /// <summary>
        /// Increments production order by 1 for all jobs matching the specified press and production order,
        /// excluding the specified job (identified by press number, SO number, and die).
        /// Used to make room in the sequence when inserting or reordering jobs.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@Pressnum - The press number to filter by</description></item>
        /// <item><description>@ProductionOrder - The production order value to match</description></item>
        /// <item><description>@Sonum - The SO number of the job to exclude from the update</description></item>
        /// <item><description>@Die - The die identifier of the job to exclude from the update</description></item>
        /// </list>
        /// </remarks>
        public const string ShiftMatchingProductionOrdersUp = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = productionOrder + 1
            WHERE pressnum = @Pressnum
              AND productionOrder = @ProductionOrder
              AND NOT (pressnum = @Pressnum AND sonum = @Sonum AND die = @Die);";

    }
}
