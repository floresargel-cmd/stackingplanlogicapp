// -------------------------------------------------------------------------------------------------
// <summary>
//     Contains constant SQL script strings for querying and manipulating production job data
//     in the [StackPlan].[dbo].[epicsProduction2] table. These scripts are used throughout
//     the domain layer to perform lookups, inserts, and updates related to production orders,
//     quantities, job existence, and related attributes.
// </summary>
// <remarks>
//     - All scripts use parameterized queries to prevent SQL injection.
//     - Intended for use with ADO.NET or similar data access layers.
//     - Centralizes SQL logic for maintainability and reuse.
// </remarks>
// -------------------------------------------------------------------------------------------------
namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script constants for StackPlan production job lookups and modifications.
    /// </summary>
    public static class StackPlanLookupSqlScripts
    {
        /// <summary>
        /// Selects the production order for a specific die, sales order, and press number.
        /// </summary>
        public const string SelectProductionOrder = @"
            SELECT TOP (1) productionOrder
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE DIE = @die
              AND sonum = @sonum
              AND pressNum = @pressNum;";

        /// <summary>
        /// Selects the quantity in baskets and total quantity for a specific job.
        /// </summary>
        public const string SelectProductionQuantities = @"
            SELECT TOP (1) quantityInBaskets, totalQuantity
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE DIE = @die
              AND sonum = @sonum
              AND pressNum = @pressNum;";

        /// <summary>
        /// Selects the temper value for a specific press, sales order, and die.
        /// </summary>
        public const string SelectTemper = @"
            SELECT TOP (1) temper
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE pressNum = @pressNum
              AND sonum = @sonum
              AND DIE = @die;";

        /// <summary>
        /// Checks if a job exists for the given sales order, die, and press number.
        /// Returns the count of matching records.
        /// </summary>
        public const string CheckJobExists = @"
            SELECT COUNT(1)
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Inserts a new job record if it is missing, with default values for some fields.
        /// </summary>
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
        /// Updates the total quantity for a job if the current value is single.
        /// </summary>
        public const string UpdateTotalQuantityIfCurrentIsSingle = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET totalQuantity = @newQty
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Inserts a previous job record if it is missing, with specified production order and total quantity.
        /// </summary>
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
        /// Updates the onNextBasket flag for a job, typically used for temper group operations.
        /// </summary>
        public const string UpdateOnNextBasketByTemperGroup = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET onNextBasket = @onNextBasket
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Updates the production order and resets the status for an extrusion job.
        /// </summary>
        public const string UpdateExtrusionJobProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @productionOrder,
                status = 0
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Inserts a new extrusion job record with temper and other default values.
        /// </summary>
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
        /// Updates the total quantity for a job if it is less than the saw quantity.
        /// </summary>
        public const string UpdateTotalQuantityIfLessThanSaw = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET totalQuantity = @totalQty
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";
    }
}
