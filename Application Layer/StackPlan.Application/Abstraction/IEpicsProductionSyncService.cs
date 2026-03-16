namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines operations to synchronize incomplete EPICS production rows from the source
    /// EPICS table into the application's target EPICS production table.
    /// </summary>
    /// <remarks>
    /// Implementations are expected to:
    /// - Select incomplete rows from the source EPICS production table (ordered by press number and production order).
    /// - Stage source rows into a temporary table.
    /// - Update existing target rows where a matching record (by die and sales order) exists.
    /// - Insert missing target rows for source rows that do not yet exist in the target table.
    /// - Mark the administrative user as needing an update when the synchronization completes.
    ///
    /// The synchronization should be resilient to partial failures and designed so repeated calls
    /// safely bring the target table into sync with available source rows (idempotent where possible).
    /// Implementations will typically interact with the database and should propagate or handle
    /// exceptions related to connectivity or SQL execution as appropriate for the application.
    /// </remarks>
    public interface IEpicsProductionSyncService
    {
        /// <summary>
        /// Synchronizes incomplete production rows from the source EPICS production table into the target table.
        /// </summary>
        /// <remarks>
        /// This call performs a complete synchronization of currently incomplete rows:
        /// - Reads incomplete source rows (where completed = 0).
        /// - Creates a temporary staging table for processing.
        /// - Updates existing rows in the target with values from the source.
        /// - Inserts rows missing from the target.
        /// - Flags the admin user as requiring an update.
        ///
        /// The method is synchronous and returns when the operation finishes. Exceptions may be thrown
        /// for database errors or other unexpected conditions; callers should handle or surface them
        /// according to the application's error-handling policy.
        /// </remarks>
        void SyncIncompleteProductionRows();
    }
}
