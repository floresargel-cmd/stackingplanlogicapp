using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for retrieving extrusion job information from various data sources.
    /// </summary>
    public interface IExtrusionLookupService
    {
        /// <summary>
        /// Retrieves the most recently started extrusion job from the specified server.
        /// </summary>
        /// <param name="serverName">The name of the server to query for extrusion job information.</param>
        /// <returns>
        /// An <see cref="ExtrusionJobInfo"/> object containing the latest started extrusion job details,
        /// including sales order number, die name, quantity, and temper name.
        /// </returns>
        ExtrusionJobInfo GetLatestStartedExtrusionJob(string serverName);
    }
}
