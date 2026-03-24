namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for synchronizing all configured press work orders.
    /// Implementations of this interface are responsible for ensuring that
    /// press work order data is synchronized according to the application's requirements.
    /// </summary>
    public interface IPressWorkorderSyncService
    {
        /// <summary>
        /// Synchronizes all press work orders that are configured in the system.
        /// This method should be implemented to perform the necessary operations
        /// to update or synchronize press work order data from the relevant sources.
        /// </summary>
        void SyncAllConfiguredPressWorkorders();
    }
}
