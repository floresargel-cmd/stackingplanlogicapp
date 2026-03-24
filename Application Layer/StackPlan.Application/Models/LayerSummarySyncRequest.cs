namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to synchronize layer summary data for a specific press operation.
    /// </summary>
    /// <remarks>
    /// This model is used to transfer information required to update or synchronize
    /// the summary of layers associated with a press, sales order, die, and saw job.
    /// </remarks>
    public sealed class LayerSummarySyncRequest
    {
        /// <summary>
        /// Gets or sets the press number associated with the layer summary.
        /// </summary>
        public int PressNum { get; set; }

        /// <summary>
        /// Gets or sets the current sales order number.
        /// </summary>
        public string CurrentSoNum { get; set; }

        /// <summary>
        /// Gets or sets the current die number in use.
        /// </summary>
        public int CurrentDieNumber { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the saw job related to the layer summary.
        /// </summary>
        public int SawJobId { get; set; }
    }
}
