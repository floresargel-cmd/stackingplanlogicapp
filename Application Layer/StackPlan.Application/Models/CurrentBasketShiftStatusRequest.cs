namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request DTO used to query or report the current basket shift status for a press.
    /// This model is intended to carry identifying information about the press and the
    /// current/previous basket, position, die and order identifiers used by services that
    /// determine or update basket shift status.
    /// </summary>
    public sealed class CurrentBasketShiftStatusRequest
    {
        /// <summary>
        /// Gets or sets the logical or network name of the press server where the press is connected.
        /// Example: "PRESS-SERVER-01" or an IP/hostname used by infrastructure to locate the press.
        /// </summary>
        public string PressServerName { get; set; }

        /// <summary>
        /// Gets or sets the textual identifier for the current basket in the press.
        /// Example: "BASKET-01" or a label shown on the HMI.
        /// </summary>
        public string CurrentBasketText { get; set; }

        /// <summary>
        /// Gets or sets the textual identifier for the previous basket.
        /// May be null or empty if there is no previous basket.
        /// </summary>
        public string PreviousBasketText { get; set; }

        /// <summary>
        /// Gets or sets the current sales/order number (SO number) associated with the basket.
        /// Used to correlate the basket with production orders or work orders.
        /// </summary>
        public string CurrentSoNum { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the die currently in use.
        /// Example: a die code or name used by production tracking.
        /// </summary>
        public string CurrentDieText { get; set; }

        /// <summary>
        /// Gets or sets the textual representation of the current position on the press.
        /// This may be a numeric string, a named position or other positional descriptor.
        /// </summary>
        public string CurrentPositionText { get; set; }

        /// <summary>
        /// Gets or sets the textual layer identifier (if applicable) for the current basket or operation.
        /// Example: a stacking layer id or similar domain-specific layer marker.
        /// </summary>
        public string LayerIdText { get; set; }

        /// <summary>
        /// Gets or sets the numeric press identifier. Typically a 1-based press number used to
        /// select the correct press in environments with multiple presses.
        /// </summary>
        public int PressNum { get; set; }
    }
}
