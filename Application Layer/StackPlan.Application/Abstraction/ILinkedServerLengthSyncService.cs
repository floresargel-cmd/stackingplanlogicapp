namespace StackPlan.Application.Abstraction
{
    public interface ILinkedServerLengthSyncService
    {
        void UpdateLengthsFromAllLinkedServers();
        void UpdateLengthFromLinkedServer(string linkedServerName);
    }
}
