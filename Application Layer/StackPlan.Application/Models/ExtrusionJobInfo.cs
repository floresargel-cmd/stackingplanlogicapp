namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents information about an extrusion job, including sales order details, die information, and production specifications.
    /// </summary>
    public sealed class ExtrusionJobInfo
    {
        /// <summary>
        /// Gets or sets the sales order number associated with the extrusion job.
        /// </summary>
        public string SoNum { get; set; }

        /// <summary>
        /// Gets or sets the name of the die used in the extrusion process.
        /// </summary>
        public string DieName { get; set; }

        /// <summary>
        /// Gets or sets the quantity for the extrusion job.
        /// </summary>
        public string Quantity { get; set; }

        /// <summary>
        /// Gets or sets the temper name specification for the extrusion job.
        /// </summary>
        public string TemperName { get; set; }

        /// <summary>
        /// Gets a value indicating whether this instance contains any data.
        /// </summary>
        /// <value>
        /// <c>true</c> if any of the properties (SoNum, DieName, Quantity, or TemperName) have non-null and non-whitespace values; otherwise, <c>false</c>.
        /// </value>
        public bool HasData =>
            !string.IsNullOrWhiteSpace(SoNum) ||
            !string.IsNullOrWhiteSpace(DieName) ||
            !string.IsNullOrWhiteSpace(Quantity) ||
            !string.IsNullOrWhiteSpace(TemperName);
    }
}
