namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for updating production order statuses in the stack plan system.
    /// Manages status transitions for production orders based on position changes and basket states.
    /// </summary>
    public interface IStatusUpdateService
    {
        /// <summary>
        /// Updates the completed status for production orders positioned before a specified position.
        /// Only executes if the previous position is greater than 1 and can be parsed as an integer.
        /// </summary>
        /// <param name="pressNum">The press number identifying the production line.</param>
        /// <param name="previousPositionText">The previous position as a text value to be parsed.</param>
        /// <remarks>
        /// This method does nothing if:
        /// <list type="bullet">
        /// <item><description>The previous position text cannot be parsed as an integer</description></item>
        /// <item><description>The previous position equals 1</description></item>
        /// </list>
        /// </remarks>
        void UpdateStatusIfNeeded(int pressNum, string previousPositionText);

        /// <summary>
        /// Updates the active status for production orders positioned after a specified position.
        /// Only executes if the current position is greater than 1 and can be parsed as an integer.
        /// </summary>
        /// <param name="pressNum">The press number identifying the production line.</param>
        /// <param name="currentPositionText">The current position as a text value to be parsed.</param>
        /// <remarks>
        /// This method does nothing if:
        /// <list type="bullet">
        /// <item><description>The current position text cannot be parsed as an integer</description></item>
        /// <item><description>The current position equals 1</description></item>
        /// </list>
        /// </remarks>
        void UpdateStatusForProductionOrder(int pressNum, string currentPositionText);

        /// <summary>
        /// Updates the completed status for a production order when the last basket field is empty.
        /// Only executes when the last basket is empty/whitespace and both sales order number and die are provided.
        /// </summary>
        /// <param name="pressNum">The press number identifying the production line.</param>
        /// <param name="soNum">The sales order number identifying the production order.</param>
        /// <param name="die">The die identifier for the production order.</param>
        /// <param name="lastBasket">The last basket value to check for emptiness.</param>
        /// <remarks>
        /// This method does nothing if:
        /// <list type="bullet">
        /// <item><description>The last basket parameter is not empty or whitespace</description></item>
        /// <item><description>Either sales order number or die is empty or whitespace</description></item>
        /// </list>
        /// </remarks>
        void UpdateStatusIfLastBasketEmpty(int pressNum, string soNum, string die, string lastBasket);
    }
}
