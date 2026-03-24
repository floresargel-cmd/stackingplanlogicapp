using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines lookup and update operations for stack plan jobs and related production data.
    /// Provides methods to retrieve production orders, quantities, and temper information,
    /// as well as to insert or update job records and quantities in the stack plan.
    /// </summary>
    public interface IStackPlanLookupService
    {
        /// <summary>
        /// Retrieves the production order identifier for a given die, sales order number, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The production order string.</returns>
        string GetProductionOrder(string die, string soNum, int pressNum);

        /// <summary>
        /// Gets the production quantities for a specified die, sales order number, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>A <see cref="ProductionQuantities"/> object containing quantity details.</returns>
        ProductionQuantities GetProductionQuantities(int die, string soNum, int pressNum);

        /// <summary>
        /// Retrieves the temper value for a given die, sales order number, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The temper string.</returns>
        string GetTemper(string die, string soNum, int pressNum);

        /// <summary>
        /// Inserts a job into the stack plan if it does not already exist.
        /// </summary>
        /// <param name="request">The job insert request details.</param>
        /// <returns>True if the job was inserted; otherwise, false.</returns>
        bool InsertJobIfMissing(StackPlanJobInsertRequest request);

        /// <summary>
        /// Updates the total quantity for a job if it is a single job in the stack plan.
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
        /// Inserts the previous job into the stack plan if it is missing, based on the current and previous job existence and position.
        /// </summary>
        /// <param name="currentJobExistsInStackPlan">Indicates if the current job exists in the stack plan.</param>
        /// <param name="previousJobExistsInStackPlan">Indicates if the previous job exists in the stack plan.</param>
        /// <param name="currentPositionText">The current job's position text.</param>
        /// <param name="previousSoNum">The previous job's sales order number.</param>
        /// <param name="previousDie">The previous job's die identifier.</param>
        /// <param name="previousSawQtyText">The previous job's saw quantity as text.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>True if the previous job was inserted; otherwise, false.</returns>
        bool InsertPreviousJobIfMissing(
          bool currentJobExistsInStackPlan,
          bool previousJobExistsInStackPlan,
          string currentPositionText,
          string previousSoNum,
          string previousDie,
          string previousSawQtyText,
          int pressNum);

        /// <summary>
        /// Inserts the current job into the stack plan if the previous job exists and the current job is missing.
        /// </summary>
        /// <param name="previousJobExistsInStackPlan">Indicates if the previous job exists in the stack plan.</param>
        /// <param name="currentJobExistsInStackPlan">Indicates if the current job exists in the stack plan.</param>
        /// <param name="previousPositionText">The previous job's position text.</param>
        /// <param name="currentSoNum">The current job's sales order number.</param>
        /// <param name="currentDie">The current job's die identifier.</param>
        /// <param name="currentSawQtyText">The current job's saw quantity as text.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>An <see cref="InsertCurrentJobResult"/> indicating the result of the operation.</returns>
        InsertCurrentJobResult InsertMissingCurrentJobIfPreviousExists(
         bool previousJobExistsInStackPlan,
         bool currentJobExistsInStackPlan,
         string previousPositionText,
         string currentSoNum,
         string currentDie,
         string currentSawQtyText,
         int pressNum);

        /// <summary>
        /// Updates the stack plan on the next basket based on the temper group of the current and previous jobs.
        /// </summary>
        /// <param name="currentSoNum">The current job's sales order number.</param>
        /// <param name="previousSoNum">The previous job's sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        /// <param name="currentTemper">The current job's temper.</param>
        /// <param name="previousTemper">The previous job's temper.</param>
        void UpdateOnNextBasketBasedOnTemperGroup(
           string currentSoNum,
           string previousSoNum,
           string die,
           int pressNum,
           string currentTemper,
           string previousTemper);

        /// <summary>
        /// Updates or inserts an extrusion job in the stack plan.
        /// </summary>
        /// <param name="request">The extrusion upsert request details.</param>
        void UpdateOrInsertExtrusionJob(ExtrusionUpsertRequest request);

        /// <summary>
        /// Updates the total quantity for a job if it is less than the saw quantity.
        /// </summary>
        /// <param name="currentTotalQuantityText">The current total quantity as text.</param>
        /// <param name="sawQuantityText">The saw quantity as text.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>True if the total quantity was updated; otherwise, false.</returns>
        bool UpdateTotalQuantityIfLessThanSaw(
           string currentTotalQuantityText,
           string sawQuantityText,
           string soNum,
           string die,
           int pressNum);
    }
}

