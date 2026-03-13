namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines service operations for adjusting production orders and managing job positions within a press schedule.
    /// </summary>
    public interface IProductionOrderAdjustmentService
    {
        /// <summary>
        /// Adjusts a production order by updating its position and related information based on previous and current states.
        /// </summary>
        /// <param name="previousPosition">The previous position of the production order in the schedule.</param>
        /// <param name="currentPosition">The current position of the production order in the schedule.</param>
        /// <param name="previousSoNum">The previous sales order number associated with the production order.</param>
        /// <param name="previousDie">The previous die identifier associated with the production order.</param>
        /// <param name="currentSoNum">The current sales order number associated with the production order.</param>
        /// <param name="currentDie">The current die identifier associated with the production order.</param>
        /// <param name="pressNum">The press number where the production order is scheduled.</param>
        void AdjustProductionOrder(
            int previousPosition,
            int currentPosition,
            string previousSoNum,
            string previousDie,
            string currentSoNum,
            string currentDie,
            int pressNum);

        /// <summary>
        /// Adjusts the previous job if needed when a position change occurs (positive position shift).
        /// </summary>
        /// <param name="currentPosition">The current position in the schedule.</param>
        /// <param name="previousPosition">The previous position in the schedule.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number where the job is scheduled.</param>
        void AdjustPreviousJobIfNeeded(
           int currentPosition,
           int previousPosition,
           string previousSoNum,
           string previousDie,
           int pressNum);

        /// <summary>
        /// Adjusts the previous job if needed when a position change occurs (negative position shift).
        /// </summary>
        /// <param name="currentPosition">The current position in the schedule.</param>
        /// <param name="previousPosition">The previous position in the schedule.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number where the job is scheduled.</param>
        void AdjustPreviousJobIfNeededNegative(
          int currentPosition,
          int previousPosition,
          string previousSoNum,
          string previousDie,
          int pressNum);

        /// <summary>
        /// Shifts all matching production orders up in the schedule based on the specified criteria.
        /// </summary>
        /// <param name="pressNum">The press number to filter production orders.</param>
        /// <param name="productionOrderText">The production order text identifier to match.</param>
        /// <param name="soNum">The sales order number to match.</param>
        /// <param name="die">The die identifier to match.</param>
        void ShiftMatchingProductionOrdersUp(
            int pressNum,
            string productionOrderText,
            string soNum,
            string die);
    }
}
