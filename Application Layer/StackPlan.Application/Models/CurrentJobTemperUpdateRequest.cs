namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to update the temper information for the current job on a specific press.
    /// </summary>
    /// <remarks>
    /// This model is used to transfer data related to the current job's temper update operation,
    /// including press identification and job details.
    /// </remarks>
    public sealed class CurrentJobTemperUpdateRequest
    {
        /// <summary>
        /// Gets or sets the name of the press server where the job is running.
        /// </summary>
        public string PressServerName { get; set; }

        /// <summary>
        /// Gets or sets the numeric identifier of the press.
        /// </summary>
        public int PressNum { get; set; }

        /// <summary>
        /// Gets or sets the sales order number associated with the job.
        /// </summary>
        public string SoNum { get; set; }

        /// <summary>
        /// Gets or sets the die identifier used in the job.
        /// </summary>
        public string Die { get; set; }
    }
}
