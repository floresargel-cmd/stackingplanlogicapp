namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to retrieve or update the current basket shift status for a press operation.
    /// </summary>
    public sealed class CurrentBasketShiftStatusRequest
    {
        /// <summary>
        /// Gets or sets the name of the press server.
        /// </summary>
        public string PressServerName { get; set; }

        /// <summary>
        /// Gets or sets the text identifier for the current basket.
        /// </summary>
        public string CurrentBasketText { get; set; }

        /// <summary>
        /// Gets or sets the text identifier for the previous basket.
        /// </summary>
        public string PreviousBasketText { get; set; }

        /// <summary>
        /// Gets or sets the current sales order number.
        /// </summary>
        public string CurrentSoNum { get; set; }

        /// <summary>
        /// Gets or sets the die text identifier.
        /// </summary>
        public string DieText { get; set; }

        /// <summary>
        /// Gets or sets the current position text identifier.
        /// </summary>
        public string CurrentPositionText { get; set; }

        /// <summary>
        /// Gets or sets the layer ID text identifier.
        /// </summary>
        public string LayerIdText { get; set; }

        /// <summary>
        /// Gets or sets the press number.
        /// </summary>
        public int PressNum { get; set; }
    }
}
