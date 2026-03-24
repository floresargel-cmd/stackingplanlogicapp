namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to insert or update extrusion job details.
    /// </summary>
    /// <remarks>
    /// This model is used to transfer data related to an extrusion operation,
    /// including sales order, die, quantity, production order, press number, and temper.
    /// </remarks>
    public sealed class ExtrusionUpsertRequest
    {
        /// <summary>
        /// Gets or sets the sales order number associated with the extrusion job.
        /// </summary>
        public string SoNum { get; set; }

        /// <summary>
        /// Gets or sets the die identifier used in the extrusion process.
        /// </summary>
        public string Die { get; set; }

        /// <summary>
        /// Gets or sets the total quantity to be produced in the extrusion job.
        /// </summary>
        public int TotalQuantity { get; set; }

        /// <summary>
        /// Gets or sets the production order number for the extrusion job.
        /// </summary>
        public int ProductionOrder { get; set; }

        /// <summary>
        /// Gets or sets the press number assigned to the extrusion job.
        /// </summary>
        public int PressNum { get; set; }

        /// <summary>
        /// Gets or sets the temper specification for the extrusion job.
        /// </summary>
        public string Temper { get; set; }
    }
}
