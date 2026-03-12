namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for performing production maintenance operations on the StackPlan database.
    /// This service provides automated data synchronization and updates between production systems (Epics)
    /// and the StackPlan database to ensure data consistency and accuracy.
    /// </summary>
    public interface IProductionMaintenanceService
    {
        /// <summary>
        /// Updates the linear density values in the epicsProduction2 table based on die weight data.
        /// Synchronizes linear density from the Epics Die table, using the higher value between 
        /// actual weight (ActWt) and print weight (PrintWt) for each die.
        /// </summary>
        /// <remarks>
        /// This operation:
        /// <list type="bullet">
        /// <item><description>Joins epicsProduction2 with the Epics Die table on die number</description></item>
        /// <item><description>Updates linearDencity field with the maximum of ActWt or PrintWt</description></item>
        /// <item><description>Executes within a transaction with a 180-second timeout</description></item>
        /// <item><description>Logs the number of rows affected</description></item>
        /// </list>
        /// </remarks>
        void UpdateLinearDensityFromDieWeights();

        /// <summary>
        /// Updates the total quantity values in the epicsProduction2 table from aggregated LayerSummary data.
        /// Ensures production quantities reflect the sum of pieces across all layers for each production order.
        /// Only updates records where the LayerSummary total exceeds the current totalQuantity value.
        /// </summary>
        /// <remarks>
        /// This operation:
        /// <list type="bullet">
        /// <item><description>Aggregates total_pcs from LayerSummary grouped by press number, die number, and SO number</description></item>
        /// <item><description>Updates totalQuantity in epicsProduction2 where LayerSummary total is greater</description></item>
        /// <item><description>Executes within a transaction with ReadCommitted isolation level</description></item>
        /// <item><description>Uses a 180-second timeout for the operation</description></item>
        /// <item><description>Logs the number of rows affected</description></item>
        /// </list>
        /// </remarks>
        void UpdateTotalQuantityFromLayerSummary();
    }
}
