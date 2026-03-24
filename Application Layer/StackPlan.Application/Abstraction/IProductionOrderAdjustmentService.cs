namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines operations for adjusting production orders within the stacking plan application.
    /// Provides methods to update, shift, or correct production order positions and related job data.
    /// </summary>
    public interface IProductionOrderAdjustmentService
    {
        /// <summary>
        /// Adjusts a production order's position and related details.
        /// </summary>
        /// <param name="previousPosition">The previous position of the production order.</param>
        /// <param name="currentPosition">The new/current position of the production order.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="currentSoNum">The sales order number of the current job.</param>
        /// <param name="currentDie">The die identifier of the current job.</param>
        /// <param name="pressNum">The press number associated with the production order.</param>
        void AdjustProductionOrder(
            int previousPosition,
            int currentPosition,
            string previousSoNum,
            string previousDie,
            string currentSoNum,
            string currentDie,
            int pressNum);

        /// <summary>
        /// Adjusts the previous job if necessary based on the current and previous positions.
        /// </summary>
        /// <param name="currentPosition">The current position of the job.</param>
        /// <param name="previousPosition">The previous position of the job.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number associated with the job.</param>
        void AdjustPreviousJobIfNeeded(
           int currentPosition,
           int previousPosition,
           string previousSoNum,
           string previousDie,
           int pressNum);

        /// <summary>
        /// Adjusts the previous job if a negative adjustment is needed, based on the current and previous positions.
        /// </summary>
        /// <param name="currentPosition">The current position of the job.</param>
        /// <param name="previousPosition">The previous position of the job.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number associated with the job.</param>
        void AdjustPreviousJobIfNeededNegative(
          int currentPosition,
          int previousPosition,
          string previousSoNum,
          string previousDie,
          int pressNum);

        /// <summary>
        /// Shifts all matching production orders up in the sequence for a given press and criteria.
        /// </summary>
        /// <param name="pressNum">The press number to filter production orders.</param>
        /// <param name="productionOrderText">The text identifying the production order(s) to shift.</param>
        /// <param name="soNum">The sales order number to match.</param>
        /// <param name="die">The die identifier to match.</param>
        void ShiftMatchingProductionOrdersUp(
            int pressNum,
            string productionOrderText,
            string soNum,
            string die);
    }
}
