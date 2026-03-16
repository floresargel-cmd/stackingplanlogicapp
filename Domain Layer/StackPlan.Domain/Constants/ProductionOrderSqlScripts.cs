namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL scripts for managing production orders in the <c>epicsProduction2</c> table.
    /// These scripts are intended to be used with parameterized ADO.NET (or equivalent) commands
    /// to update and shift the <c>productionOrder</c> values for jobs (rows) identified by
    /// <c>sonum</c>, <c>DIE</c> and <c>pressNum</c>.
    /// </summary>
    /// <remarks>
    /// Usage notes:
    /// - All scripts use parameter placeholders (e.g. <c>@newProductionOrder</c>) and MUST be executed
    ///   with properly parameterized commands to avoid SQL injection.
    /// - These statements assume the presence of the following columns in <c>epicsProduction2</c>:
    ///   <c>sonum</c> (sales order), <c>DIE</c> (die identifier), <c>pressNum</c> (press number),
    ///   and <c>productionOrder</c> (integer sequence).
    /// - Consider wrapping related updates in a transaction when performing multi-statement
    ///   reordering to ensure atomicity and to avoid transient duplicate productionOrder values.
    /// - The class exposes semantically-named scripts. Some scripts may contain the same SQL text
    ///   but are separated to express the intent (for example, <see cref="AdjustPreviousJobProductionOrder"/>
    ///   versus <see cref="AdjustPreviousJobProductionOrderNegative"/>).
    /// - Concurrency: if multiple processes may reorder simultaneously, use appropriate locking
    ///   or a serialized transaction isolation level to prevent race conditions or unique-sequence conflicts.
    /// </remarks>
    public static class ProductionOrderSqlScripts
    {
        /// <summary>
        /// Updates the production order for a previous job identified by SO number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description><c>@newProductionOrder</c> - The new production order value to set (int)</description></item>
        /// <item><description><c>@prevSonum</c> - The SO number of the previous job (string/int depending on schema)</description></item>
        /// <item><description><c>@prevDie</c> - The die identifier of the previous job (string)</description></item>
        /// <item><description><c>@pressNum</c> - The press number (int)</description></item>
        /// </list>
        /// Example (ADO.NET):
        /// <code>
        /// using (var cmd = new SqlCommand(ProductionOrderSqlScripts.UpdatePreviousJobProductionOrder, conn, tx))
        /// {
        ///     cmd.Parameters.AddWithValue("@newProductionOrder", newOrder);
        ///     cmd.Parameters.AddWithValue("@prevSonum", prevSonum);
        ///     cmd.Parameters.AddWithValue("@prevDie", prevDie);
        ///     cmd.Parameters.AddWithValue("@pressNum", pressNum);
        ///     cmd.ExecuteNonQuery();
        /// }
        /// </code>
        /// </remarks>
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
        /// Updates the production order for the current job identified by SO number, die, and press number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description><c>@nextProductionOrder</c> - The new production order value to set (int)</description></item>
        /// <item><description><c>@currSonum</c> - The SO number of the current job</description></item>
        /// <item><description><c>@currDie</c> - The die identifier of the current job</description></item>
        /// <item><description><c>@pressNum</c> - The press number</description></item>
        /// </list>
        /// Example: similar to the example above but using <c>@nextProductionOrder</c>, <c>@currSonum</c>, <c>@currDie</c>.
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
        /// <item><description><c>@newProductionOrder</c> - The adjusted production order value (int)</description></item>
        /// <item><description><c>@prevSonum</c> - The SO number of the previous job</description></item>
        /// <item><description><c>@prevDie</c> - The die identifier of the previous job</description></item>
        /// <item><description><c>@pressNum</c> - The press number</description></item>
        /// </list>
        /// Note: This statement has the same SQL text as <see cref="UpdatePreviousJobProductionOrder"/> but
        /// is named to communicate a different domain intent (an adjustment operation).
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
        /// <item><description><c>@newProductionOrder</c> - The adjusted production order value (int)</description></item>
        /// <item><description><c>@prevSonum</c> - The SO number of the previous job</description></item>
        /// <item><description><c>@prevDie</c> - The die identifier of the previous job</description></item>
        /// <item><description><c>@pressNum</c> - The press number</description></item>
        /// </list>
        /// This variant is provided to make intent explicit in calling code when the adjustment
        /// is part of a negative-direction move. Behavior is identical to other update scripts
        /// but naming differentiates the domain scenario.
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
        /// <item><description><c>@Pressnum</c> - The press number to filter by (int)</description></item>
        /// <item><description><c>@ProductionOrder</c> - The production order value to match (int)</description></item>
        /// <item><description><c>@Sonum</c> - The SO number of the job to exclude from the update</description></item>
        /// <item><description><c>@Die</c> - The die identifier of the job to exclude from the update</description></item>
        /// </list>
        /// Important considerations:
        /// - If multiple rows share the same <c>productionOrder</c> value, this updates all of them (except the excluded).
        /// - When using this to "make room", run it inside a transaction together with the subsequent insert/update
        ///   to avoid temporary duplicates or constraint violations.
        /// - The final WHERE clause explicitly excludes the job being moved so it doesn't get its order incremented.
        /// Example:
        /// <code>
        /// // Shift existing rows with productionOrder = 5 up by 1, except job (pressNum=1, sonum='SO123', die='D1')
        /// cmd.CommandText = ProductionOrderSqlScripts.ShiftMatchingProductionOrdersUp;
        /// cmd.Parameters.AddWithValue("@Pressnum", 1);
        /// cmd.Parameters.AddWithValue("@ProductionOrder", 5);
        /// cmd.Parameters.AddWithValue("@Sonum", "SO123");
        /// cmd.Parameters.AddWithValue("@Die", "D1");
        /// cmd.ExecuteNonQuery();
        /// </code>
        /// </remarks>
        public const string ShiftMatchingProductionOrdersUp = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = productionOrder + 1
            WHERE pressnum = @Pressnum
              AND productionOrder = @ProductionOrder
              AND NOT (pressnum = @Pressnum AND sonum = @Sonum AND die = @Die);";

    }
}
