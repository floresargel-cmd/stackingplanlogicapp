namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service for adjusting production orders and their positions within the stack plan.
    /// </summary>
    public interface IProductionOrderAdjustmentService
    {
        /// <summary>
        /// Adjusts a production order when it is moved from one position to another in the stack plan.
        /// </summary>
        /// <param name="previousPosition">The original position of the production order before adjustment.</param>
        /// <param name="currentPosition">The new position of the production order after adjustment.</param>
        /// <param name="previousSoNum">The sales order number at the previous position.</param>
        /// <param name="previousDie">The die identifier at the previous position.</param>
        /// <param name="currentSoNum">The sales order number at the current position.</param>
        /// <param name="currentDie">The die identifier at the current position.</param>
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
        /// Adjusts the previous job's position if necessary based on the current position change.
        /// </summary>
        /// <param name="currentPosition">The new position of the current production order.</param>
        /// <param name="previousPosition">The original position of the current production order.</param>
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
        /// Adjusts the previous job's position if necessary when there is a negative position change.
        /// </summary>
        /// <param name="currentPosition">The new position of the current production order.</param>
        /// <param name="previousPosition">The original position of the current production order.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number associated with the job.</param>
        void AdjustPreviousJobIfNeededNegative(
          int currentPosition,
          int previousPosition,
          string previousSoNum,
          string previousDie,
          int pressNum);
    }
}
