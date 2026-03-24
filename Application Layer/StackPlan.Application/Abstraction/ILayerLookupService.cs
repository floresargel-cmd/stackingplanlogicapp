using StackPlan.Application.Models;
using System.Collections.Generic;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for retrieving summary information about layer pieces (pcs) 
    /// within a stacking plan context.
    /// </summary>
    public interface ILayerLookupService
    {
        /// <summary>
        /// Retrieves a read-only list of <see cref="LayerPcsSummary"/> objects representing
        /// the summarized piece counts for a specific layer, basket, and press server.
        /// </summary>
        /// <param name="pressServerName">
        /// The name of the press server to query for layer piece summaries.
        /// </param>
        /// <param name="basketIdText">
        /// The identifier of the basket as a string.
        /// </param>
        /// <param name="layerIdText">
        /// The identifier of the layer as a string.
        /// </param>
        /// <returns>
        /// A read-only list of <see cref="LayerPcsSummary"/> containing the summarized data for the specified parameters.
        /// </returns>
        IReadOnlyList<LayerPcsSummary> GetLayerPcsSums(
            string pressServerName,
            string basketIdText,
            string layerIdText);
    }
}
