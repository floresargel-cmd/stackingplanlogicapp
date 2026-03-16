namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to update the current job temper information for a specific press.
    /// </summary>
    /// <remarks>
    /// This model is used to carry the minimal identifying information required to update
    /// temper data for a running job on a press. All properties are simple data holders
    /// (POCO) and are intended to be validated by the caller or a higher-level service.
    /// </remarks>
    public sealed class CurrentJobTemperUpdateRequest
    {
        /// <summary>
        /// Gets or sets the name or network identifier of the press server that hosts the press.
        /// Example: "PressServer01" or an IP/DNS name.
        /// </summary>
        public string PressServerName { get; set; }

        /// <summary>
        /// Gets or sets the numeric identifier of the press on the server.
        /// Example: 1 for the first press.
        /// </summary>
        public int PressNum { get; set; }

        /// <summary>
        /// Gets or sets the sales order number (SO number) associated with the current job.
        /// This value is used to correlate the temper update with the active production order.
        /// </summary>
        public string SoNum { get; set; }

        /// <summary>
        /// Gets or sets the die identifier being used for the current job.
        /// This can be a die name, number, or other identifier used in the press tooling system.
        /// </summary>
        public string Die { get; set; }
    }
}
