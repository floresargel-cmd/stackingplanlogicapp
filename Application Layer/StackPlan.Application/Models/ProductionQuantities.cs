namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents production quantities for a stacking plan operation.
    /// This sealed class contains quantity information related to production baskets and totals.
    /// </summary>
    public sealed class ProductionQuantities
    {
        /// <summary>
        /// Gets or sets the quantity measured in baskets.
        /// </summary>
        /// <value>The number of items organized in baskets.</value>
        public int QuantityInBaskets { get; set; }

        /// <summary>
        /// Gets or sets the total quantity across all measurements.
        /// </summary>
        /// <value>The total number of items in production.</value>
        public int TotalQuantity { get; set; }
    }
}
