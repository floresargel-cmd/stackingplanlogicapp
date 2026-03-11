namespace StackPlan.Domain.Constants
{
    public static class StackPlanLookupSqlScripts
    {
        public const string SelectProductionOrder = @"
            SELECT TOP (1) productionOrder
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE DIE = @die
              AND sonum = @sonum
              AND pressNum = @pressNum;";

        public const string SelectProductionQuantities = @"
            SELECT TOP (1) quantityInBaskets, totalQuantity
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE DIE = @die
              AND sonum = @sonum
              AND pressNum = @pressNum;";

        public const string SelectTemper = @"
            SELECT TOP (1) temper
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE pressNum = @pressNum
              AND sonum = @sonum
              AND DIE = @die;";

        public const string UpdateTemper = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET temper = @temper
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        public const string CheckJobExists = @"
            SELECT COUNT(1)
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        public const string InsertMissingJob = @"
            INSERT INTO [StackPlan].[dbo].[epicsProduction2]
            (
                sonum,
                DIE,
                totalQuantity,
                quantityInBaskets,
                productionOrder,
                pressNum,
                status,
                onNextLayer,
                doubleLength
            )
            VALUES
            (
                @sonum,
                @die,
                @qty,
                0,
                @order,
                @pressNum,
                0,
                1,
                0
            );";

        public const string UpdateTotalQuantityIfCurrentIsSingle = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET totalQuantity = @newQty
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        public const string InsertPreviousJobIfMissing = @"
                INSERT INTO [StackPlan].[dbo].[epicsProduction2]
                (
                    sonum,
                    DIE,
                    totalQuantity,
                    quantityInBaskets,
                    productionOrder,
                    pressNum,
                    status,
                    onNextLayer,
                    doubleLength
                )
                VALUES
                (
                    @sonum,
                    @die,
                    @totalQty,
                    0,
                    @productionOrder,
                    @pressNum,
                    0,
                    1,
                    0
                );";

        public const string UpdateOnNextBasketByTemperGroup = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET onNextBasket = @onNextBasket
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        public const string UpdateExtrusionJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @productionOrder,
                status = 0
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        public const string InsertExtrusionJob = @"
            INSERT INTO [StackPlan].[dbo].[epicsProduction2]
            (
                sonum,
                DIE,
                totalQuantity,
                quantityInBaskets,
                productionOrder,
                pressNum,
                status,
                onNextLayer,
                doubleLength,
                temper
            )
            VALUES
            (
                @sonum,
                @die,
                @totalQty,
                0,
                @productionOrder,
                @pressNum,
                0,
                1,
                0,
                @temper
            );";

        public const string UpdateTotalQuantityIfLessThanSaw = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET totalQuantity = @totalQty
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";


    }
}
