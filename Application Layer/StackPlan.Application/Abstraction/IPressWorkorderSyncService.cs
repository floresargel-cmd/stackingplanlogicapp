namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for synchronizing all configured press workorders.
    /// Implementations of this interface are responsible for ensuring that
    /// press workorder data is synchronized according to the application's requirements.
    /// </summary>
    public interface IPressWorkorderSyncService
    {
        /// <summary>
        /// Synchronizes all press workorders that are configured in the system.
        /// This method should be implemented to perform the necessary operations
        /// to update or synchronize press workorder data from the relevant sources.
        /// </summary>
        void SyncAllConfiguredPressWorkorders();
    }
}
