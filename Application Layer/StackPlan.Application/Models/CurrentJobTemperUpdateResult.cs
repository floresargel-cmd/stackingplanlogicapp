namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents the outcome of an attempt to update the temper for the current job.
    /// </summary>
    /// <remarks>
    /// Returned by application services that try to change the job's temper so callers
    /// can inspect the resulting temper name and whether the update was applied.
    /// </remarks>
    public sealed class CurrentJobTemperUpdateResult
    {
        /// <summary>
        /// The temper name that is currently set or was applied to the job.
        /// May be <c>null</c> if no temper is available.
        /// </summary>
        public string TemperName { get; set; }

        /// <summary>
        /// True when the temper value was changed by the update operation; otherwise false.
        /// </summary>
        public bool WasUpdated { get; set; }
    }
}
