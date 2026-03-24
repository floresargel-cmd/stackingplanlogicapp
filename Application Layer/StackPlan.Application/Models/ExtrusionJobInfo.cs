namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents information about an extrusion job, including sales order, die, quantity, and temper details.
    /// </summary>
    public sealed class ExtrusionJobInfo
    {
        /// <summary>
        /// Gets or sets the sales order number associated with the extrusion job.
        /// </summary>
        public string SoNum { get; set; }

        /// <summary>
        /// Gets or sets the name of the die used in the extrusion job.
        /// </summary>
        public string DieName { get; set; }

        /// <summary>
        /// Gets or sets the quantity for the extrusion job.
        /// </summary>
        public string Quantity { get; set; }

        /// <summary>
        /// Gets or sets the name of the temper for the extrusion job.
        /// </summary>
        public string TemperName { get; set; }

        /// <summary>
        /// Gets a value indicating whether any of the job information fields contain data.
        /// Returns true if at least one of the properties is not null, empty, or whitespace.
        /// </summary>
        public bool HasData =>
            !string.IsNullOrWhiteSpace(SoNum) ||
            !string.IsNullOrWhiteSpace(DieName) ||
            !string.IsNullOrWhiteSpace(Quantity) ||
            !string.IsNullOrWhiteSpace(TemperName);
    }
}
