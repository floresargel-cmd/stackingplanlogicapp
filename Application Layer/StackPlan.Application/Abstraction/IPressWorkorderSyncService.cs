namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for synchronizing press workorders from configured press servers
    /// to the StackPlan database.
    /// </summary>
    public interface IPressWorkorderSyncService
    {
        /// <summary>
        /// Synchronizes press workorders from all configured press servers (SAE01PRESS01 and SAE01PRESS02)
        /// to the StackPlan database. The operation is performed within database transactions
        /// with ReadCommitted isolation level.
        /// </summary>
        void SyncAllConfiguredPressWorkorders();
    }
}
