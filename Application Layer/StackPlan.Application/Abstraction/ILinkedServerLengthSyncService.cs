namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service for synchronizing length data from linked servers.
    /// </summary>
    public interface ILinkedServerLengthSyncService
    {
        /// <summary>
        /// Updates length data by retrieving information from all configured linked servers.
        /// </summary>
        void UpdateLengthsFromAllLinkedServers();

        /// <summary>
        /// Updates length data by retrieving information from a specific linked server.
        /// </summary>
        /// <param name="linkedServerName">The name of the linked server to retrieve length data from.</param>
        void UpdateLengthFromLinkedServer(string linkedServerName);
    }
}
