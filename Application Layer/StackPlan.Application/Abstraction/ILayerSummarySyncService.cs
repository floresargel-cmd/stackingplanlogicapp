using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines the contract for synchronizing layer summary data from press servers to the StackPlan database.
    /// </summary>
    /// <remarks>
    /// This service interface is responsible for orchestrating the synchronization of layer summary data
    /// from specific press servers (PRESS01 or PRESS02) to the StackPlan database.
    /// The synchronization process retrieves press-specific data and updates the target database
    /// within a transactional context to ensure data consistency.
    /// </remarks>
    public interface ILayerSummarySyncService
    {
        /// <summary>
        /// Synchronizes layer summary data from the specified press server to the StackPlan database.
        /// </summary>
        /// <param name="request">
        /// The synchronization request containing the press number, sales order information,
        /// die number, and saw job identifier required to retrieve and sync the layer summary data.
        /// </param>
        /// <remarks>
        /// This method retrieves layer summary data from the press server specified in the request
        /// and synchronizes it to the StackPlan database. The operation is performed within a
        /// database transaction to maintain data integrity.
        /// </remarks>
        void SyncPressData(LayerSummarySyncRequest request);
    }
}
