namespace StackPlan.Domain.Constants
{
    public static class ProductionSqlScripts
    {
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

        public const string SetBasketsToNull = @"
			UPDATE dbo.epicsProduction2
			SET baskets = NULL;";

        public const string SelectEpicsProductionTest = @"
			SELECT *
			FROM dbo.epicsProduction_Test;";

        public const string SelectEpicsProduction2Ordered = @"
			SELECT *
			FROM dbo.epicsProduction2
			ORDER BY pressNum, productionOrder ASC;";

    }
}
