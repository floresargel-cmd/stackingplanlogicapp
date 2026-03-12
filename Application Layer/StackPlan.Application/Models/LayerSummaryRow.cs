namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a row of layer summary data from a press machine's layer grouping process.
    /// This model is used to transfer layer information from the EDW database (via linked server to press machines)
    /// to the StackPlan database for basket stacking analysis.
    /// </summary>
    /// <remarks>
    /// This class is populated from the grouped layer query that aggregates piece counts by layer and basket,
    /// and is used in the upsert operation to maintain the LayerSummary table in the StackPlan database.
    /// The data originates from the APEX.dbo.LAYER table on press servers (SAE01PRESS01 or SAE01PRESS02).
    /// </remarks>
    public sealed class LayerSummaryRow
    {
        /// <summary>
        /// Gets or sets the sales order number associated with this layer summary.
        /// </summary>
        public string SoNum { get; set; }

        /// <summary>
        /// Gets or sets the die number identifier for this layer summary.
        /// </summary>
        public string DieNumber { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier from the source LAYER table.
        /// Represents the maximum ID from the grouped layer records.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the layer number within the basket.
        /// </summary>
        public int Layer { get; set; }

        /// <summary>
        /// Gets or sets the basket identifier that groups related layers together.
        /// </summary>
        public int BasketId { get; set; }

        /// <summary>
        /// Gets or sets the total number of pieces in this layer.
        /// Represents the aggregated sum of pieces across grouped layer records.
        /// </summary>
        public int TotalPcs { get; set; }

        /// <summary>
        /// Gets or sets the sequential line number of this layer within its basket.
        /// Calculated as the row number ordered by layer within each basket partition, zero-based.
        /// </summary>
        public int LnBasket { get; set; }
    }
}
