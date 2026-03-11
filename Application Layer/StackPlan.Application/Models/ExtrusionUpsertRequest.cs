namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to insert or update an extrusion record in the stack plan system.
    /// </summary>
    public sealed class ExtrusionUpsertRequest
    {
        /// <summary>
        /// Gets or sets the sales order number associated with the extrusion.
        /// </summary>
        public string SoNum { get; set; }

        /// <summary>
        /// Gets or sets the die identifier used for the extrusion process.
        /// </summary>
        public string Die { get; set; }

        /// <summary>
        /// Gets or sets the total quantity of items to be produced.
        /// </summary>
        public int TotalQuantity { get; set; }

        /// <summary>
        /// Gets or sets the production order sequence number.
        /// </summary>
        public int ProductionOrder { get; set; }

        /// <summary>
        /// Gets or sets the press machine number used for production.
        /// </summary>
        public int PressNum { get; set; }

        /// <summary>
        /// Gets or sets the temper specification for the extruded material.
        /// </summary>
        public string Temper { get; set; }
    }
}
