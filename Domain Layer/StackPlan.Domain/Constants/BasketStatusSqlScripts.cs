namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script templates for managing basket status and production quantities.
    /// These scripts handle operations related to layer piece counts, basket updates, and production status transitions.
    /// </summary>
    public static class BasketStatusSqlScripts
    {
        /// <summary>
        /// SQL template to calculate the sum of pieces (PCS) in layers excluding the current basket.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - {0}: Server name for dynamic database selection
        /// - @currentBasket: The basket ID to exclude from the sum
        /// - @layerId: The saw job ID to filter layers
        /// Returns: Sum of PCS from all layers except those in the current basket for the specified saw job.
        /// </remarks>
        public const string SelectLayerPcsSumTemplate = @"
            SELECT SUM(ISNULL(PCS, 0))
            FROM [{0}].[APEX].[dbo].[LAYER]
            WHERE BASKET_ID <> @currentBasket
              AND SAW_JOB_ID = @layerId;";

        /// <summary>
        /// Updates the current job's basket status with the calculated quantity and resets status to 0 (active/in-progress).
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @sumPCS: The total quantity to set in baskets
        /// - @sonum: Sales order number
        /// - @die: Die identifier
        /// - @pressNum: Press number
        /// Updates: Sets quantityInBaskets and resets status to 0 for the matching production record.
        /// </remarks>
        public const string UpdateCurrentJobBasketStatus = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET quantityInBaskets = @sumPCS,
                status = 0
            WHERE sonum = @sonum
              AND DIE = @die
              AND pressNum = @pressNum;";

        /// <summary>
        /// Marks all prior production jobs as completed (status = 5) for a given press before the specified production order.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @pressNum: Press number to filter jobs
        /// - @cpos: Current production order sequence (jobs with lower order numbers will be marked completed)
        /// Updates: Sets status to 5 (completed) for all jobs with production orders less than the specified value.
        /// </remarks>
        public const string UpdatePriorJobsToCompletedStatus = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET status = 5
        WHERE pressNum = @pressNum
          AND productionOrder < @cpos;";

        /// <summary>
        /// SQL template to calculate the sum of pieces (PCS) in layers for a specific basket.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - {0}: Server name for dynamic database selection
        /// - @basketId: The basket ID to sum pieces for
        /// - @layerId: The saw job ID to filter layers
        /// Returns: Sum of PCS from all layers in the specified basket for the given saw job.
        /// </remarks>
        public const string SelectBasketLayerPcsSumTemplate = @"
        SELECT SUM(ISNULL(PCS, 0))
        FROM [{0}].[APEX].[dbo].[LAYER]
        WHERE BASKET_ID = @basketId
          AND SAW_JOB_ID = @layerId;";

        /// <summary>
        /// Updates a production record by moving quantity from baskets back to total quantity and resetting basket quantity and status.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @sumPCS: The total quantity to set
        /// - @sonum: Sales order number
        /// - @die: Die identifier
        /// - @pressNum: Press number
        /// Updates: Sets totalQuantity, clears quantityInBaskets (sets to 0), and resets status to 0 for the matching record.
        /// </remarks>
        public const string UpdatePreviousProductionFromBasket = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET totalQuantity = @sumPCS,
            quantityInBaskets = 0,
            status = 0
        WHERE sonum = @sonum
          AND DIE = @die
          AND pressNum = @pressNum;";

        /// <summary>
        /// Marks all production jobs as completed (status = 5) for a given press before the specified production order.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// - @pressNum: Press number to filter jobs
        /// - @ppos: Previous production order sequence (jobs with lower order numbers will be marked completed)
        /// Updates: Sets status to 5 (completed) for all jobs with production orders less than the specified value.
        /// </remarks>
        public const string UpdatePriorStatusesBeforeProductionOrder = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET status = 5
        WHERE pressNum = @pressNum
          AND productionOrder < @ppos;";
    }
}
