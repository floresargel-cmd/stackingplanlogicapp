namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for retrieving the current job number associated with a given query.
    /// Implementations of this interface are responsible for providing logic to determine
    /// the current job number, typically for saw job status tracking within the application.
    /// </summary>
    public interface ISawJobStatusService
    {
        /// <summary>
        /// Gets the current job number based on the specified query.
        /// </summary>
        /// <param name="query">
        /// A string representing the criteria or identifier used to look up the current job number.
        /// </param>
        /// <returns>
        /// The current job number as a string, or <c>null</c> if no job number is found for the query.
        /// </returns>
        string GetCurrentJobNumber(string query);
    }
}
