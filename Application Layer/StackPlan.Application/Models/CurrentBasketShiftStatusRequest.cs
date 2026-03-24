namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request model containing the current and previous basket shift status
    /// for a press operation within the stacking plan application.
    /// </summary>
    /// <remarks>
    /// This model is used to transfer information about the current and previous basket,
    /// sales order, die, position, and layer identifiers, as well as press server and number.
    /// </remarks>
    public sealed class CurrentBasketShiftStatusRequest
    {
        /// <summary>
        /// Gets or sets the name of the press server.
        /// </summary>
        public string PressServerName { get; set; }

        /// <summary>
        /// Gets or sets the text representing the current basket.
        /// </summary>
        public string CurrentBasketText { get; set; }

        /// <summary>
        /// Gets or sets the text representing the previous basket.
        /// </summary>
        public string PreviousBasketText { get; set; }

        /// <summary>
        /// Gets or sets the current sales order number.
        /// </summary>
        public string CurrentSoNum { get; set; }

        /// <summary>
        /// Gets or sets the text representing the current die.
        /// </summary>
        public string CurrentDieText { get; set; }

        /// <summary>
        /// Gets or sets the text representing the current position.
        /// </summary>
        public string CurrentPositionText { get; set; }

        /// <summary>
        /// Gets or sets the text representing the current layer identifier.
        /// </summary>
        public string LayerIdText { get; set; }

        /// <summary>
        /// Gets or sets the press number.
        /// </summary>
        public int PressNum { get; set; }
    }
}
