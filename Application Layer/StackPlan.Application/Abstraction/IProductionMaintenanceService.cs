namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines operations for maintaining and updating production-related data within the stacking plan application.
    /// Implementations of this interface provide methods to recalculate and synchronize key production metrics.
    /// </summary>
    public interface IProductionMaintenanceService
    {
        /// <summary>
        /// Updates the linear density values for production items based on their associated die weights.
        /// Typically used to ensure that calculated densities reflect the latest die weight data.
        /// </summary>
        void UpdateLinearDensityFromDieWeights();

        /// <summary>
        /// Recalculates and updates the total quantity for production items using data from the layer summary.
        /// Ensures that total quantities are consistent with the summarized layer information.
        /// </summary>
        void UpdateTotalQuantityFromLayerSummary();

        /// <summary>
        /// Updates the profile code spacers for production items.
        /// This may involve recalculating or synchronizing spacer information based on current production data.
        /// </summary>
        void UpdateProfileCodeSpacers();

        /// <summary>
        /// Marks rows with long lengths as being assigned to the next basket in the stacking plan.
        /// Used to manage the allocation of oversized items to subsequent baskets for processing.
        /// </summary>
        void MarkLongLengthRowsAsOnNextBasket();
    }
}

