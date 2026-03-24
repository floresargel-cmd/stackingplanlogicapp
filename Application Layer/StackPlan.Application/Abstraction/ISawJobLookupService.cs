using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines methods for retrieving saw job information for a specified press server.
    /// </summary>
    public interface ISawJobLookupService
    {
        /// <summary>
        /// Gets information about the current saw job for the specified press server.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>
        /// A <see cref="SawJobInfo"/> object containing details of the current saw job,
        /// or <c>null</c> if no current job is found.
        /// </returns>
        SawJobInfo GetCurrentSawJob(string pressServerName);

        /// <summary>
        /// Gets information about the previous saw job for the specified press server.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>
        /// A <see cref="SawJobInfo"/> object containing details of the previous saw job,
        /// or <c>null</c> if no previous job is found.
        /// </returns>
        SawJobInfo GetPreviousSawJob(string pressServerName);
    }
}
