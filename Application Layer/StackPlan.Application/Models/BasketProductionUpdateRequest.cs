namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to update basket production information.
    /// Contains details about the press, basket states, and previous production context.
    /// </summary>
    public sealed class BasketProductionUpdateRequest
    {
        /// <summary>
        /// Gets or sets the name of the press server associated with the update.
        /// </summary>
        public string PressServerName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the current text or identifier for the basket.
        /// </summary>
        public string BasketCurrentText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the previous text or identifier for the basket.
        /// </summary>
        public string BasketPreviousText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the previous sales order number related to the basket.
        /// </summary>
        public string PreviousSoNum { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the previous die text or identifier used in production.
        /// </summary>
        public string PreviousDieText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the previous position text or identifier for the basket.
        /// </summary>
        public string PreviousPositionText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the layer ID text associated with the basket update.
        /// </summary>
        public string LayerIdText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the press number involved in the basket production update.
        /// </summary>
        public int PressNum { get; set; }
    }
}
