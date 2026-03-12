namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for synchronizing length data from linked SQL servers.
    /// This service coordinates the retrieval and update of length information from remote database servers
    /// into the StackPlan database.
    /// </summary>
    public interface ILinkedServerLengthSyncService
    {
        /// <summary>
        /// Updates length data from all configured linked servers.
        /// </summary>
        /// <remarks>
        /// This method orchestrates the synchronization process by sequentially updating length data
        /// from all configured linked SQL servers (SAE01PRESS02 and SAE01PRESS01).
        /// The operation validates linked server existence and communication before performing
        /// transactional updates to ensure data consistency.
        /// </remarks>
        void UpdateLengthsFromAllLinkedServers();
    }
}
