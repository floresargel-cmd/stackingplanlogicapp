using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Provides lookup and data manipulation operations for the stack plan system.
    /// Handles production orders, quantities, temper data, and job insertions.
    /// </summary>
    public interface IStackPlanLookupService
    {
        /// <summary>
        /// Retrieves the production order identifier for the specified die, sales order, and press.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The production order identifier as a string.</returns>
        string GetProductionOrder(string die, string soNum, int pressNum);

        /// <summary>
        /// Retrieves production quantities for the specified die, sales order, and press.
        /// </summary>
        /// <param name="die">The die identifier as an integer.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>A <see cref="ProductionQuantities"/> object containing the production quantity information.</returns>
        ProductionQuantities GetProductionQuantities(int die, string soNum, int pressNum);

        /// <summary>
        /// Retrieves the temper specification for the specified die, sales order, and press.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The temper specification as a string.</returns>
        string GetTemper(string die, string soNum, int pressNum);

        /// <summary>
        /// Updates the temper specification for the specified sales order, die, and press.
        /// </summary>
        /// <param name="temper">The new temper specification value.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        void UpdateTemper(string temper, string soNum, string die, int pressNum);

        /// <summary>
        /// Inserts a new job into the stack plan if it does not already exist.
        /// </summary>
        /// <param name="request">The job insertion request containing all necessary job details.</param>
        /// <returns>True if the job was inserted successfully or already exists; otherwise, false.</returns>
        bool InsertJobIfMissing(StackPlanJobInsertRequest request);

        /// <summary>
        /// Updates the total quantity for a job when it is a single occurrence.
        /// </summary>
        /// <param name="currentTotalQuantityText">The current total quantity as text.</param>
        /// <param name="sawQuantityText">The saw quantity as text.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        void UpdateTotalQuantityIfSingle(
           string currentTotalQuantityText,
           string sawQuantityText,
           string soNum,
           string die,
           int pressNum);

        /// <summary>
        /// Inserts a previous job into the stack plan if it is missing and meets the insertion criteria.
        /// </summary>
        /// <param name="currentJobExistsInStackPlan">Indicates whether the current job exists in the stack plan.</param>
        /// <param name="previousJobExistsInStackPlan">Indicates whether the previous job exists in the stack plan.</param>
        /// <param name="currentPositionText">The position text of the current job.</param>
        /// <param name="previousSoNum">The sales order number of the previous job.</param>
        /// <param name="previousDie">The die identifier of the previous job.</param>
        /// <param name="previousSawQtyText">The saw quantity of the previous job as text.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>True if the previous job was inserted successfully; otherwise, false.</returns>
        bool InsertPreviousJobIfMissing(
          bool currentJobExistsInStackPlan,
          bool previousJobExistsInStackPlan,
          string currentPositionText,
          string previousSoNum,
          string previousDie,
          string previousSawQtyText,
          int pressNum);

        /// <summary>
        /// Inserts a missing current job into the stack plan if the previous job exists and meets the insertion criteria.
        /// </summary>
        /// <param name="previousJobExistsInStackPlan">Indicates whether the previous job exists in the stack plan.</param>
        /// <param name="currentJobExistsInStackPlan">Indicates whether the current job exists in the stack plan.</param>
        /// <param name="previousPositionText">The position text of the previous job.</param>
        /// <param name="currentSoNum">The sales order number of the current job.</param>
        /// <param name="currentDie">The die identifier of the current job.</param>
        /// <param name="currentSawQtyText">The saw quantity of the current job as text.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>An <see cref="InsertCurrentJobResult"/> object containing the result of the insertion operation.</returns>
        InsertCurrentJobResult InsertMissingCurrentJobIfPreviousExists(
         bool previousJobExistsInStackPlan,
         bool currentJobExistsInStackPlan,
         string previousPositionText,
         string currentSoNum,
         string currentDie,
         string currentSawQtyText,
         int pressNum);
    }
}

