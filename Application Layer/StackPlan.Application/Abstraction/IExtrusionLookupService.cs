using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for retrieving extrusion job information.
    /// </summary>
    public interface IExtrusionLookupService
    {
        /// <summary>
        /// Retrieves the most recently started extrusion job for the specified server.
        /// </summary>
        /// <param name="serverName">The name of the server to query for the latest started extrusion job.</param>
        /// <returns>
        /// An <see cref="ExtrusionJobInfo"/> object containing details of the latest started extrusion job,
        /// or <c>null</c> if no job is found for the given server.
        /// </returns>
        ExtrusionJobInfo GetLatestStartedExtrusionJob(string serverName);
    }
}
