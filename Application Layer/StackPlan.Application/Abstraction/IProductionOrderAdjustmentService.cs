namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines service operations for adjusting production orders and managing job positions within a press schedule.
    /// </summary>
    /// <remarks>
    /// Implementations of this interface encapsulate logic that updates the ordering/positioning of production orders
    /// on a press schedule. Typical responsibilities include validating position changes, updating persisted schedule
    /// records, correcting neighboring jobs when a job is moved, and shifting groups of matching orders when needed.
    /// 
    /// Implementations should:
    /// - Treat operations as atomic where possible (persist updates within a single transaction).
    /// - Validate inputs and no-op when no change is required (for example when previousPosition == currentPosition).
    /// - Emit meaningful logging or domain events for external consumers when reorder operations occur.
    /// - Document and surface any exceptions (for example, ArgumentException for invalid parameters or
    ///   InvalidOperationException for schedule inconsistencies).
    /// </remarks>
    public interface IProductionOrderAdjustmentService
    {
        /// <summary>
        /// Adjusts a production order by updating its position and related information based on previous and current states.
        /// </summary>
        /// <param name="previousPosition">The previous (original) position of the production order in the schedule. Must be &gt;= 0.</param>
        /// <param name="currentPosition">The new (desired) position of the production order in the schedule. Must be &gt;= 0.</param>
        /// <param name="previousSoNum">The previous sales order number associated with the production order. May be null or empty if not applicable.</param>
        /// <param name="previousDie">The previous die identifier associated with the production order. May be null or empty if not applicable.</param>
        /// <param name="currentSoNum">The current sales order number associated with the production order after change. May be null or empty if not applicable.</param>
        /// <param name="currentDie">The current die identifier associated with the production order after change. May be null or empty if not applicable.</param>
        /// <param name="pressNum">The press number where the production order is scheduled. Used to scope adjustments to a single press.</param>
        /// <remarks>
        /// Implementations should update the persisted schedule so the item previously at <paramref name="previousPosition"/>
        /// is now at <paramref name="currentPosition"/>, and also reconcile any metadata changes between
        /// <paramref name="previousSoNum"/> / <paramref name="previousDie"/> and <paramref name="currentSoNum"/> / <paramref name="currentDie"/>.
        /// If the move causes other jobs to shift, implementations may call helper operations such as
        /// <see cref="AdjustPreviousJobIfNeeded"/> or <see cref="AdjustPreviousJobIfNeededNegative"/> to repair adjacent items.
        /// </remarks>
        /// <example>
        /// Example:
        /// <code>
        /// // Move job originally at position 5 to position 2 on press 1:
        /// service.AdjustProductionOrder(5, 2, "SO123", "DIE-A", "SO123", "DIE-A", 1);
        /// </code>
        /// </example>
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
        /// <param name="currentPosition">The current position in the schedule after the move.</param>
        /// <param name="previousPosition">The previous position in the schedule before the move.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number where the job is scheduled.</param>
        /// <remarks>
        /// This method is intended to be invoked when an item moves upward in the schedule index (e.g., from a larger
        /// index value to a smaller index value), and the adjacent/previous job(s) may require their position or metadata
        /// adjusted to maintain a consistent schedule ordering. Implementations should be careful to:
        /// - Only adjust jobs within the same press (<paramref name="pressNum"/>).
        /// - Validate that adjustments are necessary before performing updates.
        /// - Avoid creating gaps or duplicate positions.
        /// </remarks>
        void AdjustPreviousJobIfNeeded(
           int currentPosition,
           int previousPosition,
           string previousSoNum,
           string previousDie,
           int pressNum);

        /// <summary>
        /// Adjusts the previous job if needed when a position change occurs (negative position shift).
        /// </summary>
        /// <param name="currentPosition">The current position in the schedule after the move.</param>
        /// <param name="previousPosition">The previous position in the schedule before the move.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="pressNum">The press number where the job is scheduled.</param>
        /// <remarks>
        /// This method is intended to be invoked when an item moves downward in the schedule index (e.g., from a smaller
        /// index value to a larger index value). It should handle the complementary adjustments to neighboring jobs
        /// compared to <see cref="AdjustPreviousJobIfNeeded(int,int,string,string,int)"/>.
        /// </remarks>
        void AdjustPreviousJobIfNeededNegative(
          int currentPosition,
          int previousPosition,
          string previousSoNum,
          string previousDie,
          int pressNum);

        /// <summary>
        /// Shifts all matching production orders up in the schedule based on the specified criteria.
        /// </summary>
        /// <param name="pressNum">The press number to filter production orders. Only jobs on this press will be considered.</param>
        /// <param name="productionOrderText">The production order text identifier to match. Implementations may treat this as a prefix or exact match depending on domain rules.</param>
        /// <param name="soNum">The sales order number to match. May be null or empty to ignore this criterion.</param>
        /// <param name="die">The die identifier to match. May be null or empty to ignore this criterion.</param>
        /// <remarks>
        /// When called, implementations should find all production orders on the specified press that match the provided
        /// criteria and shift them up (toward lower index values) to fill a freed position or to recompact the schedule.
        /// The exact semantics (how many positions to shift by, whether to shift by one or compact to remove gaps) are
        /// implementation-defined and should be documented by concrete implementations.
        /// </remarks>
        /// <example>
        /// Example:
        /// <code>
        /// // Shift up all orders on press 2 that match production order text "PO-2026" and die "DIE-A":
        /// service.ShiftMatchingProductionOrdersUp(2, "PO-2026", null, "DIE-A");
        /// </code>
        /// </example>
        void ShiftMatchingProductionOrdersUp(
            int pressNum,
            string productionOrderText,
            string soNum,
            string die);
    }
}
