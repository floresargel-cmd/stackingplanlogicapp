namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Service contract for managing production order status updates in the stack plan system.
    /// Provides methods to handle status transitions based on position changes, basket states, and job completion.
    /// </summary>
    /// <remarks>
    /// Status codes used in the system:
    /// - Status 0: Active production order
    /// - Status 5: Completed production order
    /// </remarks>
    public interface IStatusUpdateService
    {
        /// <summary>
        /// Updates the status to completed (status 5) for production orders that precede the specified position.
        /// </summary>
        /// <param name="pressNum">The press number for which to update statuses.</param>
        /// <param name="previousPositionText">The previous position in text format to parse. Must be greater than 1 for the update to occur.</param>
        /// <remarks>
        /// This method marks all production orders before the previous position as completed.
        /// The update is skipped if the previous position cannot be parsed or equals 1.
        /// </remarks>
        void UpdateStatusIfNeeded(int pressNum, string previousPositionText);

        /// <summary>
        /// Updates the status to active (status 0) for production orders that follow the specified position.
        /// </summary>
        /// <param name="pressNum">The press number for which to update statuses.</param>
        /// <param name="currentPositionText">The current position in text format to parse. Must be greater than 1 for the update to occur.</param>
        /// <remarks>
        /// This method marks all production orders after the current position as active.
        /// The update is skipped if the current position cannot be parsed or equals 1.
        /// </remarks>
        void UpdateStatusForProductionOrder(int pressNum, string currentPositionText);

        /// <summary>
        /// Updates the status to completed (status 5) for a production order when its last basket is empty.
        /// </summary>
        /// <param name="pressNum">The press number associated with the production order.</param>
        /// <param name="soNum">The sales order number identifying the production order. Required for the update to occur.</param>
        /// <param name="die">The die identifier for the production order. Required for the update to occur.</param>
        /// <param name="lastBasket">The last basket value to check for emptiness. Update only occurs if this is null, empty, or whitespace.</param>
        /// <remarks>
        /// This method is typically called to mark a job as complete when all baskets have been processed.
        /// The update is skipped if the last basket is not empty or if required identifiers are missing.
        /// </remarks>
        void UpdateStatusIfLastBasketEmpty(int pressNum, string soNum, string die, string lastBasket);

        /// <summary>
        /// Resets the status to active (status 0) for the current job if it exists in the stack plan.
        /// </summary>
        /// <param name="isCurrentJobInStackPlan">Indicates whether the current job exists in the stack plan. Must be true for the reset to occur.</param>
        /// <param name="soNum">The sales order number identifying the job. Required for the reset to occur.</param>
        /// <param name="die">The die identifier for the job. Required for the reset to occur.</param>
        /// <param name="pressNum">The press number associated with the job.</param>
        /// <remarks>
        /// This method is typically used to reset a job's status back to active state.
        /// The reset is skipped if the job is not in the stack plan or if required identifiers are missing.
        /// </remarks>
        void ResetStatusIfNeeded(bool isCurrentJobInStackPlan, string soNum, string die, int pressNum);
    }
}
