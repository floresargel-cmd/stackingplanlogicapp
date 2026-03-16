using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Provides operations for updating and managing the current basket shift status for a press.
    /// Implementations are responsible for interpreting <see cref="CurrentBasketShiftStatusRequest"/>
    /// and performing any necessary persistence, notification or business-rule evaluation to reflect
    /// a change in the current basket/shift state.
    /// </summary>
    public interface ICurrentBasketStatusService
    {
        /// <summary>
        /// Update the current basket shift status for a press using the values contained in
        /// <paramref name="request"/>.
        /// </summary>
        /// <param name="request">
        /// A <see cref="CurrentBasketShiftStatusRequest"/> containing identifying information
        /// about the press, current and previous basket identifiers, position, die and order
        /// references required to determine and persist the current basket/shift status.
        /// </param>
        /// <remarks>
        /// This method is intended to be called when the press reports a change in basket or
        /// when external systems need to synchronize the current basket state. Implementations
        /// may validate fields on <paramref name="request"/>, apply domain rules, and persist
        /// the resulting status to storage or publish change events.
        /// </remarks>
        void UpdateCurrentBasketShiftStatus(CurrentBasketShiftStatusRequest request);
    }
}
