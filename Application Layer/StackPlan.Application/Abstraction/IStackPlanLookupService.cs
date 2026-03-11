using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines operations for stack plan lookup, retrieval, and updates related to production orders, jobs, and extrusion data.
    /// </summary>
    public interface IStackPlanLookupService
    {
        /// <summary>
        /// Retrieves the production order identifier for the specified die, sales order, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The production order identifier.</returns>
        string GetProductionOrder(string die, string soNum, int pressNum);

        /// <summary>
        /// Retrieves the production quantities for the specified die, sales order, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The production quantities information.</returns>
        ProductionQuantities GetProductionQuantities(int die, string soNum, int pressNum);

        /// <summary>
        /// Retrieves the temper value for the specified die, sales order, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The temper value.</returns>
        string GetTemper(string die, string soNum, int pressNum);

        /// <summary>
        /// Updates the temper value for the specified sales order, die, and press number.
        /// </summary>
        /// <param name="temper">The new temper value to set.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        void UpdateTemper(string temper, string soNum, string die, int pressNum);

        /// <summary>
        /// Inserts a job into the stack plan if it does not already exist.
        /// </summary>
        /// <param name="request">The stack plan job insert request containing job details.</param>
        /// <returns><c>true</c> if the job was inserted; otherwise, <c>false</c>.</returns>
        bool InsertJobIfMissing(StackPlanJobInsertRequest request);

        /// <summary>
        /// Updates the total quantity if there is only a single job matching the criteria.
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
        /// Inserts the previous job into the stack plan if it is missing based on existence conditions.
        /// </summary>
        /// <param name="currentJobExistsInStackPlan">Indicates whether the current job exists in the stack plan.</param>
        /// <param name="previousJobExistsInStackPlan">Indicates whether the previous job exists in the stack plan.</param>
        /// <param name="currentPositionText">The current position as text.</param>
        /// <param name="previousSoNum">The previous sales order number.</param>
        /// <param name="previousDie">The previous die identifier.</param>
        /// <param name="previousSawQtyText">The previous saw quantity as text.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns><c>true</c> if the previous job was inserted; otherwise, <c>false</c>.</returns>
        bool InsertPreviousJobIfMissing(
          bool currentJobExistsInStackPlan,
          bool previousJobExistsInStackPlan,
          string currentPositionText,
          string previousSoNum,
          string previousDie,
          string previousSawQtyText,
          int pressNum);

        /// <summary>
        /// Inserts the current job if it is missing and the previous job exists in the stack plan.
        /// </summary>
        /// <param name="previousJobExistsInStackPlan">Indicates whether the previous job exists in the stack plan.</param>
        /// <param name="currentJobExistsInStackPlan">Indicates whether the current job exists in the stack plan.</param>
        /// <param name="previousPositionText">The previous position as text.</param>
        /// <param name="currentSoNum">The current sales order number.</param>
        /// <param name="currentDie">The current die identifier.</param>
        /// <param name="currentSawQtyText">The current saw quantity as text.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The result of the current job insertion operation.</returns>
        InsertCurrentJobResult InsertMissingCurrentJobIfPreviousExists(
         bool previousJobExistsInStackPlan,
         bool currentJobExistsInStackPlan,
         string previousPositionText,
         string currentSoNum,
         string currentDie,
         string currentSawQtyText,
         int pressNum);

        /// <summary>
        /// Updates the "on next basket" status based on the temper group comparison between current and previous jobs.
        /// </summary>
        /// <param name="currentSoNum">The current sales order number.</param>
        /// <param name="previousSoNum">The previous sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        /// <param name="currentTemper">The current temper value.</param>
        /// <param name="previousTemper">The previous temper value.</param>
        void UpdateOnNextBasketBasedOnTemperGroup(
           string currentSoNum,
           string previousSoNum,
           string die,
           int pressNum,
           string currentTemper,
           string previousTemper);

        /// <summary>
        /// Updates an existing extrusion job or inserts a new one if it does not exist.
        /// </summary>
        /// <param name="request">The extrusion upsert request containing job details.</param>
        void UpdateOrInsertExtrusionJob(ExtrusionUpsertRequest request);

        /// <summary>
        /// Updates the total quantity if it is less than the saw quantity.
        /// </summary>
        /// <param name="currentTotalQuantityText">The current total quantity as text.</param>
        /// <param name="sawQuantityText">The saw quantity as text.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns><c>true</c> if the total quantity was updated; otherwise, <c>false</c>.</returns>
        bool UpdateTotalQuantityIfLessThanSaw(
           string currentTotalQuantityText,
           string sawQuantityText,
           string soNum,
           string die,
           int pressNum);
    }
}

