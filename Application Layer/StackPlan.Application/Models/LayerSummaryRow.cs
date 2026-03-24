namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a summary row for a specific layer within a stacking plan.
    /// Contains identifying and quantitative information about the layer, basket, and associated production order.
    /// </summary>
    public sealed class LayerSummaryRow
    {
        /// <summary>
        /// Gets or sets the sales order number associated with this layer.
        /// </summary>
        public string SoNum { get; set; }

        /// <summary>
        /// Gets or sets the die number used in the extrusion process for this layer.
        /// </summary>
        public string DieNumber { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for this summary row.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the layer number within the stacking plan.
        /// </summary>
        public int Layer { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the basket associated with this layer.
        /// </summary>
        public int BasketId { get; set; }

        /// <summary>
        /// Gets or sets the total number of pieces in this layer.
        /// </summary>
        public int TotalPcs { get; set; }

        /// <summary>
        /// Gets or sets the line number of the basket within the stacking plan.
        /// </summary>
        public int LnBasket { get; set; }
    }
}
