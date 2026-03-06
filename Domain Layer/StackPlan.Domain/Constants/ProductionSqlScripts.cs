namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Holds raw SQL script constants used by production-related data operations.
    /// </summary>
    /// <remarks>
    /// These are raw T-SQL statements stored as string constants. They are intended
    /// to be executed against the StackPlan SQL Server database (dbo schema).
    /// Keep scripts in sync with the database schema and use parameterization
    /// where required to avoid SQL injection.
    /// </remarks>
    public static class ProductionSqlScripts
    {
        /// <summary>
        /// Reorders the <c>productionOrder</c> values for jobs that belong to a specific press.
        /// </summary>
        /// <remarks>
        /// This script:
        /// - Uses a common table expression (CTE) to compute a sequential row number
        ///   ordered by the current <c>productionOrder</c>.
        /// - Updates <c>epicsProduction2.productionOrder</c> to the newly computed sequence.
        ///
        /// Parameters:
        /// - <c>@pressNum</c> (int): Filters rows to the specified press number.
        ///
        /// Side effects:
        /// - This statement performs an UPDATE on <c>dbo.epicsProduction2</c>.
        /// </remarks>
        public const string ReorderProductionOrderByPress = @"
			;WITH OrderedJobs AS
			(
				SELECT
					tid,
					ROW_NUMBER() OVER (ORDER BY productionOrder ASC) AS NewOrder
				FROM [StackPlan].[dbo].[epicsProduction2]
				WHERE pressNum = @pressNum
			)
			UPDATE epics
			SET productionOrder = OrderedJobs.NewOrder
			FROM [StackPlan].[dbo].[epicsProduction2] epics
			INNER JOIN OrderedJobs
				ON epics.tid = OrderedJobs.tid;";

        /// <summary>
        /// Sets the <c>baskets</c> column to NULL for all rows in <c>dbo.epicsProduction2</c>.
        /// </summary>
        /// <remarks>
        /// Use with caution: this is a destructive operation that clears the <c>baskets</c>
        /// column across the entire table.
        /// </remarks>
        public const string SetBasketsToNull = @"
			UPDATE dbo.epicsProduction2
			SET baskets = NULL;";

        /// <summary>
        /// Selects all columns from the test table <c>dbo.epicsProduction_Test</c>.
        /// </summary>
        /// <remarks>
        /// Intended for development or testing scenarios; does not filter results.
        /// </remarks>
        public const string SelectEpicsProductionTest = @"
			SELECT *
			FROM dbo.epicsProduction_Test;";

        /// <summary>
        /// Selects all rows from <c>dbo.epicsProduction2</c> ordered by <c>pressNum</c>
        /// and <c>productionOrder</c> ascending.
        /// </summary>
        /// <remarks>
        /// Useful for retrieving the production queue grouped and ordered by press and order.
        /// </remarks>
        public const string SelectEpicsProduction2Ordered = @"
			SELECT *
			FROM dbo.epicsProduction2
			ORDER BY pressNum, productionOrder ASC;";

    }
}
