namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines the contract for a service that retrieves saw job status information.
    /// </summary>
    public interface ISawJobStatusService
    {
        /// <summary>
        /// Retrieves the current job number based on the specified query.
        /// </summary>
        /// <param name="query">The SQL query or identifier used to retrieve the job number.</param>
        /// <returns>The current job number as a string.</returns>
        string GetCurrentJobNumber(string query);
    }
}
