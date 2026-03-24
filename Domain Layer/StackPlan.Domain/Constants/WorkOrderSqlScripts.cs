namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides constant SQL scripts for querying work order data from different press databases.
    /// </summary>
    public static class WorkOrderSqlScripts
    {
        /// <summary>
        /// SQL script to select all columns from the <c>V_WORKORDER</c> view in the <c>SAE01PRESS01</c> database,
        /// filtered by work order item and lot.
        /// Parameters:
        /// <list type="bullet">
        ///   <item><description><c>@wo_item</c>: The work order item identifier.</description></item>
        ///   <item><description><c>@wo_lot</c>: The work order lot identifier.</description></item>
        /// </list>
        /// </summary>
        public const string SelectWorkOrderFromPress01ByItemAndLot = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_WORKORDER]
            WHERE wo_item = @wo_item
              AND wo_lot = @wo_lot;";

        /// <summary>
        /// SQL script to select all columns from the <c>V_WORKORDER</c> view in the <c>SAE01PRESS02</c> database,
        /// filtered by work order item and lot.
        /// Parameters:
        /// <list type="bullet">
        ///   <item><description><c>@wo_item</c>: The work order item identifier.</description></item>
        ///   <item><description><c>@wo_lot</c>: The work order lot identifier.</description></item>
        /// </list>
        /// </summary>
        public const string SelectWorkOrderFromPress02ByItemAndLot = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_WORKORDER]
            WHERE wo_item = @wo_item
              AND wo_lot = @wo_lot;";
    }
}
