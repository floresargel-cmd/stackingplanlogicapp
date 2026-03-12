namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL scripts for updating production order status in the StackPlan database.
    /// </summary>
    /// <remarks>
    /// Status codes:
    /// - 0: Active
    /// - 5: Completed
    /// </remarks>
    public static class StatusUpdateSqlScripts
    {
        /// <summary>
        /// SQL script to mark production orders as completed (status = 5) for orders before a specified production order number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @ppos: The production order number threshold
        /// - @pressnum: The press number to filter by
        /// </remarks>
        public const string UpdateCompletedStatusBeforeProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 5
            WHERE productionOrder < @ppos
              AND pressnum = @pressnum;";

        /// <summary>
        /// SQL script to mark production orders as active (status = 0) for orders after a specified production order number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @ppos: The production order number threshold
        /// - @pressnum: The press number to filter by
        /// </remarks>
        public const string UpdateActiveStatusAfterProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 0
            WHERE productionOrder > @ppos
              AND pressnum = @pressnum;";

        /// <summary>
        /// SQL script to mark a production order as completed (status = 5) when the last basket is empty.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @sonum: The sales order number
        /// - @die: The die identifier
        /// - @pressnum: The press number
        /// </remarks>
        public const string UpdateCompletedStatusIfLastBasketEmpty = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 5
            WHERE sonum = @sonum
              AND die = @die
              AND pressnum = @pressnum;";
    }
}
