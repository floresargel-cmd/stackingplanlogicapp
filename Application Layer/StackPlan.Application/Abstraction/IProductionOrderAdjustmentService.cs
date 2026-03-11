namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Service interface for managing production order adjustments and position changes.
    /// Handles the logic for adjusting production orders when positions change on a press,
    /// including shifting and reordering operations.
    /// </summary>
    public interface IProductionOrderAdjustmentService
    {
        /// <summary>
        /// Adjusts a production order when it moves from one position to another.
        /// Handles both the previous and current production order information.
        /// </summary>
        /// <param name="previousPosition">The original position of the production order.</param>
        /// <param name="currentPosition">The new position of the production order.</param>
        /// <param name="previousSoNum">The sales order number from the previous position.</param>
        /// <param name="previousDie">The die identifier from the previous position.</param>
        /// <param name="currentSoNum">The sales order number for the current position.</param>
        /// <param name="currentDie">The die identifier for the current position.</param>
        /// <param name="pressNum">The press number where the adjustment is being made.</param>
        void AdjustProductionOrder(
            int previousPosition,
            int currentPosition,
            string previousSoNum,
            string previousDie,
            string currentSoNum,
            string currentDie,
            int pressNum);

        /// <summary>
        /// Conditionally adjusts a previous job when a production order position changes.
        /// This method handles upward position movements (positive direction).
        /// </summary>
        /// <param name="currentPosition">The new position of the production order.</param>
        /// <param name="previousPosition">The original position of the production order.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number where the adjustment is being made.</param>
        void AdjustPreviousJobIfNeeded(
           int currentPosition,
           int previousPosition,
           string previousSoNum,
           string previousDie,
           int pressNum);

        /// <summary>
        /// Conditionally adjusts a previous job when a production order position changes.
        /// This method handles downward position movements (negative direction).
        /// </summary>
        /// <param name="currentPosition">The new position of the production order.</param>
        /// <param name="previousPosition">The original position of the production order.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number where the adjustment is being made.</param>
        void AdjustPreviousJobIfNeededNegative(
          int currentPosition,
          int previousPosition,
          string previousSoNum,
          string previousDie,
          int pressNum);

        /// <summary>
        /// Shifts all matching production orders up by one position on the specified press.
        /// This is typically used when a production order is removed or repositioned.
        /// </summary>
        /// <param name="pressNum">The press number where the shift operation occurs.</param>
        /// <param name="productionOrderText">The production order text to match against.</param>
        /// <param name="soNum">The sales order number to match.</param>
        /// <param name="die">The die identifier to match.</param>
        void ShiftMatchingProductionOrdersUp(
            int pressNum,
            string productionOrderText,
            string soNum,
            string die);
    }
}
