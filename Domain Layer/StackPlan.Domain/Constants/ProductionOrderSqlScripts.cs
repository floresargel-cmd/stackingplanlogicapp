namespace StackPlan.Domain.Constants
{
    public static class ProductionOrderSqlScripts
    {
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

        public const string UpdateCurrentJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @nextProductionOrder
            WHERE sonum = @currSonum
              AND DIE = @currDie
              AND pressNum = @pressNum;";

        public const string AdjustPreviousJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum
              AND DIE = @prevDie
              AND pressNum = @pressNum;";

        public const string AdjustPreviousJobProductionOrderNegative = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum
              AND DIE = @prevDie
              AND pressNum = @pressNum;";

        public const string ShiftMatchingProductionOrdersUp = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = productionOrder + 1
            WHERE pressnum = @Pressnum
              AND productionOrder = @ProductionOrder
              AND NOT (pressnum = @Pressnum AND sonum = @Sonum AND die = @Die);";

    }
}
