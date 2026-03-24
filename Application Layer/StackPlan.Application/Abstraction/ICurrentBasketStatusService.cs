using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for updating the status of the current basket shift.
    /// Implementations of this interface are responsible for handling the logic
    /// to update the shift status of a basket based on the provided request data.
    /// </summary>
    public interface ICurrentBasketStatusService
    {
        /// <summary>
        /// Updates the current basket's shift status using the specified request data.
        /// </summary>
        /// <param name="request">
        /// The <see cref="CurrentBasketShiftStatusRequest"/> containing the information
        /// required to update the basket's shift status.
        /// </param>
        void UpdateCurrentBasketShiftStatus(CurrentBasketShiftStatusRequest request);
    }
}
