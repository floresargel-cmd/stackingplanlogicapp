namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL scripts for querying and manipulating production data in the epicsProduction2 table.
    /// These scripts support operations related to production orders, quantities, temper settings, and job management.
    /// </summary>
    public static class StackPlanLookupSqlScripts
    {
        /// <summary>
        /// SQL script to retrieve the production order for a specific die, sales order number, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @die: The die identifier
        /// - @sonum: The sales order number
        /// - @pressNum: The press number
        /// Returns: The production order value (single row, single column)
        /// </remarks>
        public const string SelectProductionOrder = @"
            SELECT TOP (1) productionOrder
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE DIE = @die
              AND sonum = @sonum
              AND pressNum = @pressNum;";

        /// <summary>
        /// SQL script to retrieve production quantities (baskets and total) for a specific die, sales order number, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @die: The die identifier
        /// - @sonum: The sales order number
        /// - @pressNum: The press number
        /// Returns: quantityInBaskets and totalQuantity (single row, two columns)
        /// </remarks>
        public const string SelectProductionQuantities = @"
            SELECT TOP (1) quantityInBaskets, totalQuantity
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE DIE = @die
              AND sonum = @sonum
              AND pressNum = @pressNum;";

        /// <summary>
        /// SQL script to retrieve the temper value for a specific press number, sales order number, and die.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @pressNum: The press number
        /// - @sonum: The sales order number
        /// - @die: The die identifier
        /// Returns: The temper value (single row, single column)
        /// </remarks>
        public const string SelectTemper = @"
            SELECT TOP (1) temper
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE pressNum = @pressNum
              AND sonum = @sonum
              AND DIE = @die;";

        /// <summary>
        /// SQL script to update the temper value for a specific sales order number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @temper: The new temper value to set
        /// - @sonum: The sales order number
        /// - @die: The die identifier
        /// - @pressNum: The press number
        /// Returns: Number of rows affected
        /// </remarks>
        public const string UpdateTemper = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET temper = @temper
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// SQL script to check if a job exists for a specific sales order number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @sonum: The sales order number
        /// - @die: The die identifier
        /// - @pressNum: The press number
        /// Returns: Count of matching records (1 if exists, 0 if not)
        /// </remarks>
        public const string CheckJobExists = @"
            SELECT COUNT(1)
            FROM [StackPlan].[dbo].[epicsProduction2]
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// SQL script to insert a new job record into the epicsProduction2 table with default values.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @sonum: The sales order number
        /// - @die: The die identifier
        /// - @qty: The total quantity for the job
        /// - @order: The production order number
        /// - @pressNum: The press number
        /// Default values:
        /// - quantityInBaskets: 0
        /// - status: 0
        /// - onNextLayer: 1
        /// - doubleLength: 0
        /// Returns: Number of rows inserted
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
    }
}
