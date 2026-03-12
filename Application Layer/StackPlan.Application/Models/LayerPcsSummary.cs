namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a summary of pieces for a specific layer in a stacking plan.
    /// </summary>
    public sealed class LayerPcsSummary
    {
        /// <summary>
        /// Gets or sets the layer number in the stacking plan.
        /// </summary>
        public int Layer { get; set; }

        /// <summary>
        /// Gets or sets the total number of pieces (pcs) on this layer.
        /// </summary>
        public int SumPcs { get; set; }
    }
}
