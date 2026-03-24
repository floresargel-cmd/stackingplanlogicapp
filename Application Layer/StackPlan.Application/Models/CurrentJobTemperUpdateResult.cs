namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents the result of an attempt to update the temper associated with the current job.
    /// </summary>
    public sealed class CurrentJobTemperUpdateResult
    {
        /// <summary>
        /// Gets or sets the name of the temper that was targeted for update.
        /// </summary>
        public string TemperName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the temper was successfully updated.
        /// </summary>
        public bool WasUpdated { get; set; }
    }
}
