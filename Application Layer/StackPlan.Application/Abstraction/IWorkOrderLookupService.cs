namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Provides lookup operations related to work orders.
    /// Implementations should query the appropriate data source (for example, a press server)
    /// to obtain work order related values such as die number prefixes and piece counts.
    /// </summary>
    public interface IWorkOrderLookupService
    {
        /// <summary>
        /// Retrieves the die number prefix for the specified job on the provided press server.
        /// </summary>
        /// <param name="jobNumber">The job identifier to look up (for example, a production job number).</param>
        /// <param name="pressServer">The press server name or address to query for the job data.</param>
        /// <returns>
        /// A string containing the die number prefix associated with the job.
        /// Implementations may return an empty string or <c>null</c> when no prefix is found.
        /// </returns>
        string GetDieNumberPrefix(string jobNumber, string pressServer);

        /// <summary>
        /// Retrieves the piece count (PCS) for the specified job on the provided press server.
        /// </summary>
        /// <param name="jobNumber">The job identifier to look up.</param>
        /// <param name="pressServer">The press server name or address to query for the job data.</param>
        /// <returns>
        /// A string representing the piece count for the job.
        /// Implementations may return an empty string or <c>null</c> when the piece count is unavailable.
        /// </returns>
        string GetPcsNum(string jobNumber, string pressServer);
    }
}
