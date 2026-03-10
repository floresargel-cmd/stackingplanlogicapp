namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for querying and manipulating production data in the epicsProduction2 table.
    /// These scripts support production order management, quantity tracking, and temper updates for the StackPlan system.
    /// </summary>
    public static class StackPlanLookupSqlScripts
    {
        /// <summary>
        /// Retrieves the production order for a specific job identified by die, sales order number, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@die - The die identifier</description></item>
        /// <item><description>@sonum - The sales order number</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// Returns: productionOrder (single value)
        /// </remarks>
        public const string SelectProductionOrder = @"
            SELECT TOP (1) productionOrder
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE DIE = @die
              AND sonum = @sonum
              AND pressNum = @pressNum;";

        /// <summary>
        /// Retrieves the quantity in baskets and total quantity for a specific production job.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@die - The die identifier</description></item>
        /// <item><description>@sonum - The sales order number</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// Returns: quantityInBaskets, totalQuantity
        /// </remarks>
        public const string SelectProductionQuantities = @"
            SELECT TOP (1) quantityInBaskets, totalQuantity
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE DIE = @die
              AND sonum = @sonum
              AND pressNum = @pressNum;";

        /// <summary>
        /// Retrieves the temper value for a specific production job.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@pressNum - The press number</description></item>
        /// <item><description>@sonum - The sales order number</description></item>
        /// <item><description>@die - The die identifier</description></item>
        /// </list>
        /// Returns: temper (single value)
        /// </remarks>
        public const string SelectTemper = @"
            SELECT TOP (1) temper
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE pressNum = @pressNum
              AND sonum = @sonum
              AND DIE = @die;";

        /// <summary>
        /// Updates the temper value for a specific production job.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@temper - The new temper value to set</description></item>
        /// <item><description>@sonum - The sales order number</description></item>
        /// <item><description>@die - The die identifier</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// </remarks>
        public const string UpdateTemper = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET temper = @temper
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Checks if a production job exists in the epicsProduction2 table.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@sonum - The sales order number</description></item>
        /// <item><description>@die - The die identifier</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// Returns: COUNT(1) - Returns 1 if the job exists, 0 if it does not
        /// </remarks>
        public const string CheckJobExists = @"
            SELECT COUNT(1)
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Inserts a new production job record into the epicsProduction2 table when the job is missing.
        /// Initializes default values for status (0), onNextLayer (1), and doubleLength (0).
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@sonum - The sales order number</description></item>
        /// <item><description>@die - The die identifier</description></item>
        /// <item><description>@qty - The total quantity for the job</description></item>
        /// <item><description>@order - The production order number</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// Default values: quantityInBaskets=0, status=0, onNextLayer=1, doubleLength=0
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
        /// Updates the total quantity for an existing production job when the current quantity is for a single item.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@newQty - The new total quantity value</description></item>
        /// <item><description>@sonum - The sales order number</description></item>
        /// <item><description>@die - The die identifier</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// </remarks>
        public const string UpdateTotalQuantityIfCurrentIsSingle = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET totalQuantity = @newQty
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Inserts a previous production job record if it is missing from the epicsProduction2 table.
        /// Used for historical job tracking with default initialization values.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@sonum - The sales order number</description></item>
        /// <item><description>@die - The die identifier</description></item>
        /// <item><description>@totalQty - The total quantity for the job</description></item>
        /// <item><description>@productionOrder - The production order number</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// Default values: quantityInBaskets=0, status=0, onNextLayer=1, doubleLength=0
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

    }
}
