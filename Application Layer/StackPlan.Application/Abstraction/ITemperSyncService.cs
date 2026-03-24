using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for synchronizing and updating temper information for the current job.
    /// </summary>
    public interface ITemperSyncService
    {
        /// <summary>
        /// Updates the temper data for the current job based on the provided request.
        /// </summary>
        /// <param name="request">The request containing the necessary data to update the temper for the current job.</param>
        /// <returns>
        /// A <see cref="CurrentJobTemperUpdateResult"/> representing the outcome of the temper update operation.
        /// </returns>
        CurrentJobTemperUpdateResult UpdateTemperForCurrentJob(CurrentJobTemperUpdateRequest request);
    }
}
