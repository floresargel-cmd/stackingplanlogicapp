using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Provides lookup and upsert operations used by the Stack Plan processing logic.
    /// Implementations resolve production data (orders, quantities, temper groups) and
    /// perform conditional inserts/updates for jobs and extrusion records when they are missing
    /// or require adjustment based on saw/total quantities and temper grouping rules.
    /// </summary>
    public interface IStackPlanLookupService
    {
        /// <summary>
        /// Retrieves the production order identifier for the given die, sales order number, and press.
        /// </summary>
        /// <param name="die">The die identifier (may be numeric or string-encoded).</param>
        /// <param name="soNum">The sales order number associated with the job.</param>
        /// <param name="pressNum">The press number where the job will run.</param>
        /// <returns>The production order string if found; otherwise null or empty string.</returns>
        string GetProductionOrder(string die, string soNum, int pressNum);

        /// <summary>
        /// Retrieves production quantity information for a specific die, sales order and press.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>
        /// A <see cref="ProductionQuantities"/> instance containing the current totals,
        /// saw quantities and any other quantity-related values used by the processing logic.
        /// </returns>
        ProductionQuantities GetProductionQuantities(int die, string soNum, int pressNum);

        /// <summary>
        /// Retrieves the temper group or temper value for the specified die, sales order and press.
        /// Temper grouping is used to determine stacking behavior between consecutive jobs.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The temper string if available; otherwise null or empty string.</returns>
        string GetTemper(string die, string soNum, int pressNum);

        /// <summary>
        /// Inserts a stack plan job when the job does not already exist.
        /// Implementations should ensure idempotency and return whether an insertion occurred.
        /// </summary>
        /// <param name="request">Details required to insert the missing job.</param>
        /// <returns>True if a new job record was inserted; otherwise false.</returns>
        bool InsertJobIfMissing(StackPlanJobInsertRequest request);

        /// <summary>
        /// Updates the total quantity for a job when the job is the only entry (single)
        /// and the total needs to be reconciled with the saw quantity.
        /// </summary>
        /// <param name="currentTotalQuantityText">Text representation of the current total quantity.</param>
        /// <param name="sawQuantityText">Text representation of the saw quantity.</param>
        /// <param name="soNum">The sales order number for the job.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        void UpdateTotalQuantityIfSingle(
           string currentTotalQuantityText,
           string sawQuantityText,
           string soNum,
           string die,
           int pressNum);

        /// <summary>
        /// Inserts a previous job into the stack plan when it is missing and certain conditions are met.
        /// Typically used when the previous job must exist to maintain correct positions or grouping.
        /// </summary>
        /// <param name="currentJobExistsInStackPlan">True if the current job already exists in the stack plan.</param>
        /// <param name="previousJobExistsInStackPlan">True if the previous job already exists in the stack plan.</param>
        /// <param name="currentPositionText">Text representation of the current job's position.</param>
        /// <param name="previousSoNum">Sales order number of the previous job.</param>
        /// <param name="previousDie">Die identifier of the previous job.</param>
        /// <param name="previousSawQtyText">Text representation of the previous job's saw quantity.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>True if a previous job was inserted; otherwise false.</returns>
        bool InsertPreviousJobIfMissing(
          bool currentJobExistsInStackPlan,
          bool previousJobExistsInStackPlan,
          string currentPositionText,
          string previousSoNum,
          string previousDie,
          string previousSawQtyText,
          int pressNum);

        /// <summary>
        /// Inserts the current job when it is missing and the previous job exists.
        /// Returns an <see cref="InsertCurrentJobResult"/> describing the result and any new position/ids.
        /// </summary>
        /// <param name="previousJobExistsInStackPlan">True if the previous job exists in the stack plan.</param>
        /// <param name="currentJobExistsInStackPlan">True if the current job already exists in the stack plan.</param>
        /// <param name="previousPositionText">Text representation of the previous job's position.</param>
        /// <param name="currentSoNum">Sales order number for the current job.</param>
        /// <param name="currentDie">Die identifier for the current job.</param>
        /// <param name="currentSawQtyText">Text representation of the current job's saw quantity.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>An <see cref="InsertCurrentJobResult"/> describing whether an insert occurred and related metadata.</returns>
        InsertCurrentJobResult InsertMissingCurrentJobIfPreviousExists(
         bool previousJobExistsInStackPlan,
         bool currentJobExistsInStackPlan,
         string previousPositionText,
         string currentSoNum,
         string currentDie,
         string currentSawQtyText,
         int pressNum);

        /// <summary>
        /// Updates the "on next basket" or next-basket flags for jobs based on temper grouping rules.
        /// This method compares the current and previous job tempers and applies updates needed to maintain grouping.
        /// </summary>
        /// <param name="currentSoNum">Sales order number for the current job.</param>
        /// <param name="previousSoNum">Sales order number for the previous job.</param>
        /// <param name="die">The die identifier shared or compared between jobs.</param>
        /// <param name="pressNum">The press number.</param>
        /// <param name="currentTemper">Temper value/group for the current job.</param>
        /// <param name="previousTemper">Temper value/group for the previous job.</param>
        void UpdateOnNextBasketBasedOnTemperGroup(
           string currentSoNum,
           string previousSoNum,
           string die,
           int pressNum,
           string currentTemper,
           string previousTemper);

        /// <summary>
        /// Inserts or updates an extrusion job record based on the supplied request.
        /// Implementations should perform an upsert: update when a matching record exists or insert when missing.
        /// </summary>
        /// <param name="request">Details required to insert or update the extrusion job.</param>
        void UpdateOrInsertExtrusionJob(ExtrusionUpsertRequest request);

        /// <summary>
        /// Updates the total quantity when the current total is less than the saw quantity.
        /// This helps ensure totals are not undercounted relative to the saw value.
        /// </summary>
        /// <param name="currentTotalQuantityText">Text representation of the current total quantity.</param>
        /// <param name="sawQuantityText">Text representation of the saw quantity.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>True if the total quantity was updated; otherwise false.</returns>
        bool UpdateTotalQuantityIfLessThanSaw(
           string currentTotalQuantityText,
           string sawQuantityText,
           string soNum,
           string die,
           int pressNum);
    }
}

