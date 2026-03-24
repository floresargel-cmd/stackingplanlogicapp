using System.Data;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for upserting production data into EPICS from a grid row.
    /// </summary>
    public interface IEpicsProductionUpsertService
    {
        /// <summary>
        /// Inserts or updates EPICS production data based on the provided grid row values.
        /// </summary>
        /// <param name="pressNum">The press number associated with the production entry.</param>
        /// <param name="dieNum">The die number used in the production process.</param>
        /// <param name="soNum">The sales order number related to the production entry.</param>
        /// <param name="soItemNum">The sales order item number for the specific item.</param>
        /// <param name="lot">The lot identifier for the production batch.</param>
        /// <param name="pcsNum">The number of pieces produced or to be recorded.</param>
        /// <param name="temper">The temper or material condition for the production entry.</param>
        /// <returns>
        /// A <see cref="DataTable"/> containing the result of the upsert operation, 
        /// which may include status, updated records, or error information.
        /// </returns>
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
