namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a summary of pieces (Pcs) for a specific layer in a stacking plan.
    /// </summary>
    /// <remarks>
    /// This model is used to aggregate the total number of pieces for a given layer,
    /// typically as part of reporting or calculation logic within the stacking plan application.
    /// </remarks>
    public sealed class LayerPcsSummary
    {
        /// <summary>
        /// Gets or sets the layer number in the stacking plan.
        /// </summary>
        public int Layer { get; set; }

        /// <summary>
        /// Gets or sets the total number of pieces (Pcs) in the specified layer.
        /// </summary>
        public int SumPcs { get; set; }
    }
}
