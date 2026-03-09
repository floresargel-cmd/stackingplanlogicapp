namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines operations for adjusting production orders within a stack plan.
    /// Handles position changes and job sequencing adjustments for production orders on presses.
    /// </summary>
    public interface IProductionOrderAdjustmentService
    {
        /// <summary>
        /// Adjusts a production order when it is moved from one position to another in the production sequence.
        /// Updates both the previous and current job positions and their associated data.
        /// </summary>
        /// <param name="previousPosition">The original position of the production order in the sequence.</param>
        /// <param name="currentPosition">The new position of the production order in the sequence.</param>
        /// <param name="previousSoNum">The sales order number of the job at the previous position.</param>
        /// <param name="previousDie">The die identifier used for the job at the previous position.</param>
        /// <param name="currentSoNum">The sales order number of the job at the current position.</param>
        /// <param name="currentDie">The die identifier used for the job at the current position.</param>
        /// <param name="pressNum">The press number where the production order is being adjusted.</param>
        void AdjustProductionOrder(
            int previousPosition,
            int currentPosition,
            string previousSoNum,
            string previousDie,
            string currentSoNum,
            string currentDie,
            int pressNum);

        /// <summary>
        /// Adjusts the previous job in the sequence if necessary based on position changes.
        /// This method is typically called to maintain proper sequencing when a production order is moved.
        /// </summary>
        /// <param name="currentPosition">The current position in the production sequence.</param>
        /// <param name="previousPosition">The previous position in the production sequence.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier used for the previous job.</param>
        /// <param name="pressNum">The press number where the adjustment is being made.</param>
        void AdjustPreviousJobIfNeeded(
           int currentPosition,
           int previousPosition,
           string previousSoNum,
           string previousDie,
           int pressNum);
    }
}
