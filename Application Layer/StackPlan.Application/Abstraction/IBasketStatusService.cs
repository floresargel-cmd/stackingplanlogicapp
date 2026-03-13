using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines services for managing basket status and production data related to press operations.
    /// Handles updates to current basket shift status and production quantities based on basket information.
    /// </summary>
    public interface IBasketStatusService
    {
        /// <summary>
        /// Updates the current basket shift status when a basket change is detected.
        /// Validates the request, retrieves the piece count sum for the layer, and updates the current job status
        /// while marking prior jobs as completed within a transaction.
        /// </summary>
        /// <param name="request">The request containing current basket shift status information including press server details, basket identifiers, and job information.</param>
        /// <exception cref="System.ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="System.InvalidOperationException">Thrown when no current job row was updated.</exception>
        /// <remarks>
        /// The update is skipped if:
        /// <list type="bullet">
        /// <item><description>Current basket is empty or unchanged from previous basket</description></item>
        /// <item><description>Layer ID is invalid</description></item>
        /// <item><description>Die or current position is invalid</description></item>
        /// <item><description>Current job number is missing</description></item>
        /// </list>
        /// </remarks>
        void UpdateCurrentBasketShiftStatus(CurrentBasketShiftStatusRequest request);
    }
}
