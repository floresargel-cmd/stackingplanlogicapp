namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to update basket production information for a press.
    /// </summary>
    public sealed class BasketProductionUpdateRequest
    {
        /// <summary>
        /// Gets or sets the name of the press server.
        /// </summary>
        public string PressServerName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the current basket text identifier.
        /// </summary>
        public string BasketCurrentText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the previous basket text identifier.
        /// </summary>
        public string BasketPreviousText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the previous sales order number.
        /// </summary>
        public string PreviousSoNum { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the previous die text identifier.
        /// </summary>
        public string PreviousDieText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the previous position text identifier.
        /// </summary>
        public string PreviousPositionText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the layer ID text identifier.
        /// </summary>
        public string LayerIdText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the press number.
        /// </summary>
        public int PressNum { get; set; }
    }
}
