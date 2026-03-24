namespace StackPlan.Domain.Constants
{
    public static class WorkOrderSqlScripts
    {
        public const string SelectWorkOrderFromPress01ByItemAndLot = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_WORKORDER]
            WHERE wo_item = @wo_item
              AND wo_lot = @wo_lot;";

        public const string SelectWorkOrderFromPress02ByItemAndLot = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_WORKORDER]
            WHERE wo_item = @wo_item
              AND wo_lot = @wo_lot;";
    }
}
