using System.Data;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines the contract for upserting EPICS production data.
    /// Provides functionality to insert or update production records from grid row data.
    /// </summary>
    public interface IEpicsProductionUpsertService
    {
        /// <summary>
        /// Upserts (inserts or updates) EPICS production data based on grid row information.
        /// </summary>
        /// <param name="pressNum">The press number associated with the production entry.</param>
        /// <param name="dieNum">The die number used in the production process.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="soItemNum">The sales order item number.</param>
        /// <param name="lot">The lot identifier for the production batch.</param>
        /// <param name="pcsNum">The number of pieces produced.</param>
        /// <param name="temper">The temper specification for the production item.</param>
        /// <returns>A <see cref="DataTable"/> containing the result of the upsert operation.</returns>
        DataTable UpsertFromGridRow(
            int pressNum,
            int dieNum,
            string soNum,
            string soItemNum,
            string lot,
            int pcsNum,
            string temper);
    }
}
