namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Collection of parameterized T-SQL lookup and mutation statements used by the StackPlan data access layer.
    /// All scripts target the table <c>[StackPlan].[dbo].[epicsProduction2]</c> and use SQL parameters to avoid
    /// string concatenation and SQL injection. Keep these queries stable and immutable; update here when the
    /// schema or business rules change.
    /// </summary>
    public static class StackPlanLookupSqlScripts
    {
        /// <summary>
        /// Selects the first matching production order for the given job keys.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - <c>@die</c>: Die identifier.
        /// - <c>@sonum</c>: Sales order number.
        /// - <c>@pressNum</c>: Press number.
        /// Returns: single column <c>productionOrder</c>. Uses <c>TOP (1)</c> to return at most one row.
        /// </remarks>
        public const string SelectProductionOrder = @"
            SELECT TOP (1) productionOrder
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE DIE = @die
              AND sonum = @sonum
              AND pressNum = @pressNum;";

        /// <summary>
        /// Retrieves the production quantities for a job: number placed in baskets and the total required quantity.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - <c>@die</c>, <c>@sonum</c>, <c>@pressNum</c>.
        /// Returns: <c>quantityInBaskets</c>, <c>totalQuantity</c> from the first matching row.
        /// </remarks>
        public const string SelectProductionQuantities = @"
            SELECT TOP (1) quantityInBaskets, totalQuantity
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE DIE = @die
              AND sonum = @sonum
              AND pressNum = @pressNum;";

        /// <summary>
        /// Reads the temper (material temperature/group) for a specific job.
        /// </summary>
        /// <remarks>
        /// Parameters: <c>@pressNum</c>, <c>@sonum</c>, <c>@die</c>.
        /// Returns: single column <c>temper</c> from the first matching row.
        /// </remarks>
        public const string SelectTemper = @"
            SELECT TOP (1) temper
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE pressNum = @pressNum
              AND sonum = @sonum
              AND DIE = @die;";

        /// <summary>
        /// Checks whether a job exists by returning the count of matching rows.
        /// </summary>
        /// <remarks>
        /// Parameters: <c>@sonum</c>, <c>@die</c>, <c>@pressNum</c>.
        /// Returns: integer count (0 means missing, >0 means exists).
        /// </remarks>
        public const string CheckJobExists = @"
            SELECT COUNT(1)
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Inserts a minimal new job row when a job is missing.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - <c>@sonum</c>, <c>@die</c>, <c>@qty</c> (totalQuantity), <c>@order</c> (productionOrder), <c>@pressNum</c>.
        /// Inserted defaults: <c>quantityInBaskets = 0</c>, <c>status = 0</c>, <c>onNextLayer = 1</c>, <c>doubleLength = 0</c>.
        /// </remarks>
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

        /// <summary>
        /// Updates the total quantity for a job (used when the current job is a single and must be adjusted).
        /// </summary>
        /// <remarks>
        /// Parameters: <c>@newQty</c>, <c>@sonum</c>, <c>@die</c>, <c>@pressNum</c>.
        /// </remarks>
        public const string UpdateTotalQuantityIfCurrentIsSingle = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET totalQuantity = @newQty
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Inserts a previous/previously missing job record with provided total quantity and production order.
        /// </summary>
        /// <remarks>
        /// Parameters: <c>@sonum</c>, <c>@die</c>, <c>@totalQty</c>, <c>@productionOrder</c>, <c>@pressNum</c>.
        /// Defaults: <c>quantityInBaskets = 0</c>, <c>status = 0</c>, <c>onNextLayer = 1</c>, <c>doubleLength = 0</c>.
        /// Note: semantically similar to <c>InsertMissingJob</c> but uses different parameter names.
        /// </remarks>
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

        /// <summary>
        /// Updates the <c>onNextBasket</c> flag for a job (used when grouping by temper or adjusting batching behavior).
        /// </summary>
        /// <remarks>
        /// Parameters: <c>@onNextBasket</c> (new value), <c>@sonum</c>, <c>@die</c>, <c>@pressNum</c>.
        /// </remarks>
        public const string UpdateOnNextBasketByTemperGroup = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET onNextBasket = @onNextBasket
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Updates the production order for an extrusion job and resets its status to 0.
        /// </summary>
        /// <remarks>
        /// Parameters: <c>@productionOrder</c>, <c>@sonum</c>, <c>@die</c>, <c>@pressNum</c>.
        /// </remarks>
        public const string UpdateExtrusionJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @productionOrder,
                status = 0
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Inserts an extrusion-specific job row that includes the <c>temper</c> column.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - <c>@sonum</c>, <c>@die</c>, <c>@totalQty</c>, <c>@productionOrder</c>, <c>@pressNum</c>, <c>@temper</c>.
        /// Defaults: <c>quantityInBaskets = 0</c>, <c>status = 0</c>, <c>onNextLayer = 1</c>, <c>doubleLength = 0</c>.
        /// </remarks>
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

        /// <summary>
        /// Sets the total quantity to a new value (used when the saw-run total is lower and needs to be applied).
        /// </summary>
        /// <remarks>
        /// Parameters: <c>@totalQty</c>, <c>@sonum</c>, <c>@die</c>, <c>@pressNum</c>.
        /// </remarks>
        public const string UpdateTotalQuantityIfLessThanSaw = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET totalQuantity = @totalQty
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";


    }
}
