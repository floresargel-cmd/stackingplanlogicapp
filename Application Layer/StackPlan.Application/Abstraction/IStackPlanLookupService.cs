using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Service interface for stack plan lookup operations including production orders, quantities, and temper information.
    /// </summary>
    public interface IStackPlanLookupService
    {
        /// <summary>
        /// Retrieves the production order for the specified die, sales order, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The production order as a string.</returns>
        string GetProductionOrder(string die, string soNum, int pressNum);

        /// <summary>
        /// Retrieves the production quantities for the specified die, sales order, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>A <see cref="ProductionQuantities"/> object containing the production quantity information.</returns>
        ProductionQuantities GetProductionQuantities(int die, string soNum, int pressNum);

        /// <summary>
        /// Retrieves the temper value for the specified die, sales order, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The temper value as a string.</returns>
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
        /// Inserts a new job if it does not already exist in the system.
        /// </summary>
        /// <param name="request">The <see cref="StackPlanJobInsertRequest"/> containing job information to insert.</param>
        /// <returns><c>true</c> if the job was inserted successfully or already exists; otherwise, <c>false</c>.</returns>
        bool InsertJobIfMissing(StackPlanJobInsertRequest request);
    }
}
