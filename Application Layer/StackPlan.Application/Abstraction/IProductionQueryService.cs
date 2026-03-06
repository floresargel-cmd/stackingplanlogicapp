using System.Data;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines query operations that return production-related data for epics.
    /// Implementations execute read-only queries and return results as a <see cref="DataTable"/>.
    /// </summary>
    public interface IProductionQueryService
    {
        /// <summary>
        /// Executes a production query used for testing or development scenarios and returns the result set.
        /// </summary>
        /// <returns>
        /// A <see cref="DataTable"/> containing rows returned by the "epics production" test query.
        /// The exact table schema (column names/types) is implementation-specific; callers should
        /// inspect the table before assuming a particular structure.
        /// </returns>
        DataTable GetEpicsProductionTest();

        /// <summary>
        /// Executes the production query for epics and returns the results in a deterministic, ordered form.
        /// </summary>
        /// <returns>
        /// A <see cref="DataTable"/> containing the ordered result set for epics production data.
        /// The ordering applied is determined by the concrete implementation (for example by date, priority, or sequence).
        /// Consumers should validate the presence of expected columns and handle empty result sets.
        /// </returns>
        DataTable GetEpicsProduction2Ordered();
    }
}
