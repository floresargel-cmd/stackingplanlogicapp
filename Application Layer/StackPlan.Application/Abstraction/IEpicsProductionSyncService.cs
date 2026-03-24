namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for synchronizing incomplete production rows with the Epics system.
    /// Implementations of this interface are responsible for identifying and syncing
    /// production data that has not yet been completed or transferred.
    /// </summary>
    public interface IEpicsProductionSyncService
    {
        /// <summary>
        /// Synchronizes all incomplete production rows.
        /// This method should locate production records that are not fully processed
        /// and perform the necessary operations to update or transfer them to the Epics system.
        /// </summary>
        void SyncIncompleteProductionRows();
    }
}
