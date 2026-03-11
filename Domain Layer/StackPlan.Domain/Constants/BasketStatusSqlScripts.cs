namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script templates for managing basket status and production order updates.
    /// </summary>
    /// <remarks>
    /// This class provides parameterized SQL queries for:
    /// - Calculating piece counts from layers across baskets
    /// - Updating production job basket status
    /// - Marking prior production jobs as completed
    /// </remarks>
    public static class BasketStatusSqlScripts
    {
        /// <summary>
        /// SQL template to calculate the sum of pieces (PCS) from the LAYER table for a specific saw job,
        /// excluding a specified basket.
        /// </summary>
        /// <remarks>
        /// <para>Template parameter: {0} = Database/Server name</para>
        /// <para>SQL Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@currentBasket - The basket ID to exclude from the sum calculation</description></item>
        /// <item><description>@layerId - The saw job ID to filter layers by</description></item>
        /// </list>
        /// </remarks>
        public const string SelectLayerPcsSumTemplate = @"
            SELECT SUM(ISNULL(PCS, 0))
            FROM [{0}].[APEX].[dbo].[LAYER]
            WHERE BASKET_ID <> @currentBasket
              AND SAW_JOB_ID = @layerId;";

        /// <summary>
        /// SQL script to update the basket status and quantity for a current production job.
        /// Sets the quantity in baskets and resets the status to 0 (in progress).
        /// </summary>
        /// <remarks>
        /// <para>SQL Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@sumPCS - The total quantity of pieces in baskets</description></item>
        /// <item><description>@sonum - The sales order number</description></item>
        /// <item><description>@die - The die identifier</description></item>
        /// <item><description>@pressNum - The press number</description></item>
        /// </list>
        /// <para>Status value: 0 = In Progress</para>
        /// </remarks>
        public const string UpdateCurrentJobBasketStatus = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET quantityInBaskets = @sumPCS,
                status = 0
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// SQL script to update the status of prior production jobs to completed (status = 5).
        /// Targets all jobs for a specific press with a production order less than the current position.
        /// </summary>
        /// <remarks>
        /// <para>SQL Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@pressNum - The press number to filter jobs by</description></item>
        /// <item><description>@cpos - The current production order position; jobs with lower order numbers will be marked completed</description></item>
        /// </list>
        /// <para>Status value: 5 = Completed</para>
        /// </remarks>
        public const string UpdatePriorJobsToCompletedStatus = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET status = 5
        WHERE pressNum = @pressNum
          AND productionOrder < @cpos;";
    }
}
