namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents information about a saw job, including die, sales order number, piece number, and temper.
    /// </summary>
    public sealed class SawJobInfo
    {
        /// <summary>
        /// Gets or sets the die identifier associated with the saw job.
        /// </summary>
        public string Die { get; set; }

        /// <summary>
        /// Gets or sets the sales order number related to the saw job.
        /// </summary>
        public string SoNum { get; set; }

        /// <summary>
        /// Gets or sets the piece number for the saw job.
        /// </summary>
        public string PcsNum { get; set; }

        /// <summary>
        /// Gets or sets the temper value for the saw job.
        /// </summary>
        public string Temper { get; set; }

        /// <summary>
        /// Gets a value indicating whether any of the saw job properties contain data.
        /// Returns true if at least one property is not null, empty, or whitespace.
        /// </summary>
        public bool HasData =>
            !string.IsNullOrWhiteSpace(Die) ||
            !string.IsNullOrWhiteSpace(SoNum) ||
            !string.IsNullOrWhiteSpace(PcsNum) ||
            !string.IsNullOrWhiteSpace(Temper);
    }
}
