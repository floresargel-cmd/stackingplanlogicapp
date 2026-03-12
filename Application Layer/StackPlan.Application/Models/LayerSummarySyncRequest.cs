namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to synchronize layer summary data for a specific press operation.
    /// </summary>
    public sealed class LayerSummarySyncRequest
    {
        /// <summary>
        /// Gets or sets the press number identifier.
        /// </summary>
        public int PressNum { get; set; }

        /// <summary>
        /// Gets or sets the current sales order number.
        /// </summary>
        public string CurrentSoNum { get; set; }

        /// <summary>
        /// Gets or sets the current die number being processed.
        /// </summary>
        public int CurrentDieNumber { get; set; }

        /// <summary>
        /// Gets or sets the saw job identifier.
        /// </summary>
        public int SawJobId { get; set; }
    }
}
