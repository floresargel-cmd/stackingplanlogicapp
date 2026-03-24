namespace StackPlan.Domain.Constants
{
    public static class StatusUpdateSqlScripts
    {
        public const string UpdateCompletedStatusBeforeProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 5
            WHERE productionOrder < @ppos
              AND pressnum = @pressnum;";

        public const string UpdateActiveStatusAfterProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 0
            WHERE productionOrder > @ppos
              AND pressnum = @pressnum;";

        public const string UpdateCompletedStatusIfLastBasketEmpty = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 5
            WHERE sonum = @sonum
              AND die = @die
              AND pressnum = @pressnum;";

        public const string ResetStatusForCurrentJob = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 0
            WHERE pressNum = @pressNum
              AND sonum = @sonum
              AND DIE = @die;";
    }
}

