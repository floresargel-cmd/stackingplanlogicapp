namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides constant SQL script strings for production-related operations.
    /// </summary>
    public static class ProductionSqlScripts
    {
        /// <summary>
        /// SQL script to reorder the <c>productionOrder</c> field for jobs assigned to a specific press,
        /// ensuring sequential ordering based on the current <c>productionOrder</c> values.
        /// </summary>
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
        /// SQL script to set the <c>baskets</c> column to <c>NULL</c> for all records in the
        /// <c>epicsProduction2</c> table.
        /// </summary>
        public const string SetBasketsToNull = @"
			UPDATE dbo.epicsProduction2
			SET baskets = NULL;";

        /// <summary>
        /// SQL script to select all records from the <c>epicsProduction_Test</c> table.
        /// </summary>
        public const string SelectEpicsProductionTest = @"
			SELECT *
			FROM dbo.epicsProduction_Test;";

        /// <summary>
        /// SQL script to select all records from the <c>epicsProduction2</c> table,
        /// ordered by <c>pressNum</c> and <c>productionOrder</c> in ascending order.
        /// </summary>
        public const string SelectEpicsProduction2Ordered = @"
			SELECT *
			FROM dbo.epicsProduction2
			ORDER BY pressNum, productionOrder ASC;";

    }
}
