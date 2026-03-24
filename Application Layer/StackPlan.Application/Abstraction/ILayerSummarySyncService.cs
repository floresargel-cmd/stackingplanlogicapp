using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for synchronizing press data related to layer summaries.
    /// Implementations of this interface are responsible for handling the logic
    /// required to synchronize or update press data using the provided request model.
    /// </summary>
    public interface ILayerSummarySyncService
    {
        /// <summary>
        /// Synchronizes press data based on the specified <see cref="LayerSummarySyncRequest"/>.
        /// </summary>
        /// <param name="request">
        /// The request object containing the data necessary for synchronizing layer summary press data.
        /// </param>
        void SyncPressData(LayerSummarySyncRequest request);
    }
}
