namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines maintenance operations for production data management.
    /// Provides methods to update and synchronize production-related data.
    /// </summary>
    public interface IProductionMaintenanceService
    {
        /// <summary>
        /// Updates the linear density values based on die weight measurements.
        /// </summary>
        void UpdateLinearDensityFromDieWeights();

        /// <summary>
        /// Updates the total quantity values by aggregating data from the layer summary.
        /// </summary>
        void UpdateTotalQuantityFromLayerSummary();

        /// <summary>
        /// Updates the profile code spacer configurations.
        /// </summary>
        void UpdateProfileCodeSpacers();

        /// <summary>
        /// Marks rows with long lengths to be placed on the next basket.
        /// </summary>
        void MarkLongLengthRowsAsOnNextBasket();
    }
}

