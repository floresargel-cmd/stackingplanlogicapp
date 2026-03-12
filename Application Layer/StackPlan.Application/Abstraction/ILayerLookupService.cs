using StackPlan.Application.Models;
using System.Collections.Generic;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines the contract for layer lookup operations that retrieve piece count summaries 
    /// from press server databases in the Enterprise Data Warehouse (EDW).
    /// </summary>
    /// <remarks>
    /// This service is used to query layer-based stacking plan data, providing aggregated 
    /// piece counts for specific baskets and layers across distributed press server databases.
    /// </remarks>
    public interface ILayerLookupService
    {
        /// <summary>
        /// Retrieves layer piece count summaries for a specific basket and layer from the press server database.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query. Cannot be null or whitespace.</param>
        /// <param name="basketIdText">The basket identifier as text. Returns empty results if null or whitespace.</param>
        /// <param name="layerIdText">The layer identifier as text. Must be parseable as an integer; otherwise, returns empty results.</param>
        /// <returns>
        /// A read-only list of <see cref="LayerPcsSummary"/> objects containing layer numbers and their corresponding 
        /// piece counts. Returns an empty list if input validation fails or no data is found.
        /// </returns>
        /// <exception cref="System.ArgumentException">Thrown when <paramref name="pressServerName"/> is null or whitespace.</exception>
        /// <remarks>
        /// This method queries the EDW database to aggregate piece counts by layer for the specified basket.
        /// The press server name is sanitized to prevent SQL injection attacks, and the query uses parameterized 
        /// SQL execution for security.
        /// </remarks>
        IReadOnlyList<LayerPcsSummary> GetLayerPcsSums(
            string pressServerName,
            string basketIdText,
            string layerIdText);
    }
}
