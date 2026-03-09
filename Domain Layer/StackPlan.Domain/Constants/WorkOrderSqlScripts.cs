namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for querying work order data from different press databases.
    /// </summary>
    public static class WorkOrderSqlScripts
    {
        /// <summary>
        /// SQL query to retrieve work order records from the SAE01PRESS01 database.
        /// Filters results by item and lot number using parameterized values.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@wo_item - The work order item identifier</description></item>
        /// <item><description>@wo_lot - The work order lot number</description></item>
        /// </list>
        /// </remarks>
        public const string SelectWorkOrderFromPress01ByItemAndLot = @"
            SELECT *
            FROM [SAE01PRESS01].[APEX].[dbo].[V_WORKORDER]
            WHERE wo_item = @wo_item
              AND wo_lot = @wo_lot;";

        /// <summary>
        /// SQL query to retrieve work order records from the SAE01PRESS02 database.
        /// Filters results by item and lot number using parameterized values.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@wo_item - The work order item identifier</description></item>
        /// <item><description>@wo_lot - The work order lot number</description></item>
        /// </list>
        /// </remarks>
        public const string SelectWorkOrderFromPress02ByItemAndLot = @"
            SELECT *
            FROM [SAE01PRESS02].[APEX].[dbo].[V_WORKORDER]
            WHERE wo_item = @wo_item
              AND wo_lot = @wo_lot;";
    }
}
