namespace StackPlan.Application.Abstraction
{
    public interface IPressWorkorderSyncService
    {
        void SyncPressWorkorders(string pressServer);
        void SyncAllConfiguredPressWorkorders();
    }
}
