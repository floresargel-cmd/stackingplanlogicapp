namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to insert a new stack plan job into the system.
    /// </summary>
    public sealed class StackPlanJobInsertRequest
    {
        /// <summary>
        /// Gets or sets the sales order number.
        /// </summary>
        public string SoNum { get; set; }

        /// <summary>
        /// Gets or sets the die identifier.
        /// </summary>
        public string Die { get; set; }

        /// <summary>
        /// Gets or sets the quantity to be produced.
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// Gets or sets the production order number.
        /// </summary>
        public int ProductionOrder { get; set; }

        /// <summary>
        /// Gets or sets the press machine number.
        /// </summary>
        public int PressNum { get; set; }
    }
}
