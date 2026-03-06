namespace StackPlan.Application.Abstraction
{
    public interface IDataLoadOrchestrator
    {
        void RunIfNotExecutedToday(string syncKey, string storedProcedureName, string sourceConnectionString);
    }
}
