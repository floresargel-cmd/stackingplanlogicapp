namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines methods for updating and resetting the status of production orders and baskets
    /// within the stacking plan application.
    /// </summary>
    public interface IStatusUpdateService
    {
        /// <summary>
        /// Updates the status of a press if a change is needed based on the previous position text.
        /// </summary>
        /// <param name="pressNum">The press number to update.</param>
        /// <param name="previousPositionText">The previous position text used to determine if an update is required.</param>
        void UpdateStatusIfNeeded(int pressNum, string previousPositionText);

        /// <summary>
        /// Updates the status for a production order based on the current position text.
        /// </summary>
        /// <param name="pressNum">The press number associated with the production order.</param>
        /// <param name="currentPositionText">The current position text used for the update.</param>
        void UpdateStatusForProductionOrder(int pressNum, string currentPositionText);

        /// <summary>
        /// Updates the status if the last basket for a given production order is empty.
        /// </summary>
        /// <param name="pressNum">The press number associated with the basket.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="lastBasket">The identifier of the last basket.</param>
        void UpdateStatusIfLastBasketEmpty(int pressNum, string soNum, string die, string lastBasket);

        /// <summary>
        /// Resets the status if needed, based on whether the current job is in the stack plan.
        /// </summary>
        /// <param name="isCurrentJobInStackPlan">Indicates if the current job is present in the stack plan.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number to reset.</param>
        void ResetStatusIfNeeded(bool isCurrentJobInStackPlan, string soNum, string die, int pressNum);
    }
}
