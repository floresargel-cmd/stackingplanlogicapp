namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to retrieve production information from basket data.
    /// This model encapsulates the necessary parameters for querying production details
    /// associated with current and previous basket states.
    /// </summary>
    public sealed class ProductionFromBasketRequest
    {
        /// <summary>
        /// Gets or sets the name of the press server.
        /// </summary>
        public string PressServerName { get; set; }

        /// <summary>
        /// Gets or sets the text identifier or description of the current basket.
        /// </summary>
        public string CurrentBasketText { get; set; }

        /// <summary>
        /// Gets or sets the text identifier or description of the previous basket.
        /// </summary>
        public string PreviousBasketText { get; set; }

        /// <summary>
        /// Gets or sets the previous sales order number.
        /// </summary>
        public string PreviousSoNum { get; set; }

        /// <summary>
        /// Gets or sets the text identifier or description of the previous die.
        /// </summary>
        public string PreviousDieText { get; set; }

        /// <summary>
        /// Gets or sets the text identifier or description of the previous position.
        /// </summary>
        public string PreviousPositionText { get; set; }

        /// <summary>
        /// Gets or sets the text identifier of the layer.
        /// </summary>
        public string LayerIdText { get; set; }

        /// <summary>
        /// Gets or sets the press number.
        /// </summary>
        public int PressNum { get; set; }
    }
}
