namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents the result of a job number query operation.
    /// </summary>
    public sealed class JobNumberResult
    {
        /// <summary>
        /// Gets or sets the job number retrieved from the query.
        /// </summary>
        /// <value>
        /// The job number string, or "No Active Job." if no active job exists.
        /// </value>
        public string JobNumber { get; set; }

        /// <summary>
        /// Gets a value indicating whether a valid active job exists.
        /// </summary>
        /// <value>
        /// <c>true</c> if the job number is not null, not whitespace, and not equal to "No Active Job."; otherwise, <c>false</c>.
        /// </value>
        public bool HasJob => !string.IsNullOrWhiteSpace(JobNumber) && JobNumber != "No Active Job.";
    }
}
