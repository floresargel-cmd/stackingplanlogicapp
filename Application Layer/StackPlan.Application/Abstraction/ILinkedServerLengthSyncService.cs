namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for synchronizing length data from all linked servers.
    /// Implementations of this interface are responsible for updating length-related
    /// information by aggregating or retrieving data from multiple linked server sources.
    /// </summary>
    public interface ILinkedServerLengthSyncService
    {
        /// <summary>
        /// Updates length information by synchronizing data from all configured linked servers.
        /// This method should be called to ensure that the application's length data is consistent
        /// with the data available on all linked servers.
        /// </summary>
        void UpdateLengthsFromAllLinkedServers();
    }
}
