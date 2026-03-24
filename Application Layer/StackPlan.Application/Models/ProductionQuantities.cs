namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents production quantity information, including the number of items in baskets and the total quantity produced.
    /// </summary>
    public sealed class ProductionQuantities
    {
        /// <summary>
        /// Gets or sets the quantity of items contained in baskets.
        /// </summary>
        public int QuantityInBaskets { get; set; }

        /// <summary>
        /// Gets or sets the total quantity produced.
        /// </summary>
        public int TotalQuantity { get; set; }
    }
}
