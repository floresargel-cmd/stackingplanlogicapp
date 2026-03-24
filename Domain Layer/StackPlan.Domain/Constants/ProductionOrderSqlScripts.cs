namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for managing production order updates in the epicsProduction2 table.
    /// These scripts are used to update, insert, or shift production orders for jobs in the stacking plan system.
    /// </summary>
    public static class ProductionOrderSqlScripts
    {
        /// <summary>
        /// Updates the production order of the previous job. If no matching record is found, inserts a new record.
        /// Parameters:
        /// - @newProductionOrder: The new production order value.
        /// - @prevSonum: The sales order number of the previous job.
        /// - @prevDie: The die identifier of the previous job.
        /// - @pressNum: The press number.
        /// </summary>
        public const string UpdatePreviousJobProductionOrder = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET productionOrder = @newProductionOrder
WHERE sonum = @prevSonum
  AND die = @prevDie
  AND pressNum = @pressNum;

IF @@ROWCOUNT = 0
BEGIN
    INSERT INTO [StackPlan].[dbo].[epicsProduction2]
    (
        sonum,
        die,
        pressNum,
        productionOrder
    )
    VALUES
    (
        @prevSonum,
        @prevDie,
        @pressNum,
        @newProductionOrder
    );
END
";

        /// <summary>
        /// Updates the production order of the current job.
        /// Parameters:
        /// - @nextProductionOrder: The new production order value.
        /// - @currSonum: The sales order number of the current job.
        /// - @currDie: The die identifier of the current job.
        /// - @pressNum: The press number.
        /// </summary>
        public const string UpdateCurrentJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @nextProductionOrder
            WHERE sonum = @currSonum
              AND DIE = @currDie
              AND pressNum = @pressNum;";

        /// <summary>
        /// Adjusts the production order of the previous job to a new value.
        /// Parameters:
        /// - @newProductionOrder: The new production order value.
        /// - @prevSonum: The sales order number of the previous job.
        /// - @prevDie: The die identifier of the previous job.
        /// - @pressNum: The press number.
        /// </summary>
        public const string AdjustPreviousJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum
              AND DIE = @prevDie
              AND pressNum = @pressNum;";

        /// <summary>
        /// Adjusts the production order of the previous job to a new value (negative adjustment scenario).
        /// Parameters:
        /// - @newProductionOrder: The new production order value.
        /// - @prevSonum: The sales order number of the previous job.
        /// - @prevDie: The die identifier of the previous job.
        /// - @pressNum: The press number.
        /// </summary>
        public const string AdjustPreviousJobProductionOrderNegative = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum
              AND DIE = @prevDie
              AND pressNum = @pressNum;";

        /// <summary>
        /// Increments the production order by 1 for all matching jobs except the specified one.
        /// Parameters:
        /// - @Pressnum: The press number.
        /// - @ProductionOrder: The production order value to match.
        /// - @Sonum: The sales order number to exclude.
        /// - @Die: The die identifier to exclude.
        /// </summary>
        public const string ShiftMatchingProductionOrdersUp = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = productionOrder + 1
            WHERE pressnum = @Pressnum
              AND productionOrder = @ProductionOrder
              AND NOT (pressnum = @Pressnum AND sonum = @Sonum AND die = @Die);";

    }
}
