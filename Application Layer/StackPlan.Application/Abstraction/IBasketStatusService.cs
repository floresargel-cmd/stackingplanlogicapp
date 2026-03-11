using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines the contract for services that manage and update basket status information during press operations.
    /// </summary>
    /// <remarks>
    /// This service is responsible for tracking basket shifts and updating production order statuses 
    /// in the StackPlan system. A basket shift occurs when a press moves from one basket to another 
    /// during production operations.
    /// </remarks>
    public interface IBasketStatusService
    {
        /// <summary>
        /// Updates the basket shift status for the current job on a press.
        /// </summary>
        /// <param name="request">
        /// The request containing basket shift status information, including:
        /// press server name, current and previous basket identifiers, production order details,
        /// die information, position data, layer ID, and press number.
        /// </param>
        /// <remarks>
        /// This method performs the following operations:
        /// <list type="bullet">
        /// <item><description>Validates basket values to ensure they have changed</description></item>
        /// <item><description>Calculates the sum of pieces in layers for the current basket</description></item>
        /// <item><description>Updates the current job's status and quantity in baskets</description></item>
        /// <item><description>Marks prior jobs as completed based on production order sequence</description></item>
        /// </list>
        /// The operation is executed within a database transaction to ensure data consistency.
        /// If validation fails, the update is skipped and logged without throwing an exception.
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">
        /// Thrown when the <paramref name="request"/> is null.
        /// </exception>
        /// <exception cref="System.InvalidOperationException">
        /// Thrown when the database update fails to modify the expected job record.
        /// </exception>
        void UpdateCurrentBasketShiftStatus(CurrentBasketShiftStatusRequest request);
    }
}
