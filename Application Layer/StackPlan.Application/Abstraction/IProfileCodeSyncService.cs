namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for synchronizing or updating profile codes from die information.
    /// Implementations of this interface are responsible for ensuring that profile codes
    /// are kept up-to-date based on the latest die data, typically as part of a data
    /// synchronization or integration process.
    /// </summary>
    public interface IProfileCodeSyncService
    {
        /// <summary>
        /// Updates the profile code information using data sourced from die records.
        /// This method should be implemented to perform the necessary synchronization
        /// logic to ensure profile codes reflect the current state of die data.
        /// </summary>
        void UpdateProfileCodeFromDie();
    }
}
