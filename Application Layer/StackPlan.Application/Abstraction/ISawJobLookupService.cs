using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Provides an abstraction for looking up saw job information from a press server.
    /// </summary>
    public interface ISawJobLookupService
    {
        /// <summary>
        /// Retrieves the current saw job information for the specified press server.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>A <see cref="SawJobInfo"/> object containing the current saw job details.</returns>
        SawJobInfo GetCurrentSawJob(string pressServerName);

        /// <summary>
        /// Retrieves the previous saw job information for the specified press server.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>A <see cref="SawJobInfo"/> object containing the previous saw job details.</returns>
        SawJobInfo GetPreviousSawJob(string pressServerName);
    }
}
