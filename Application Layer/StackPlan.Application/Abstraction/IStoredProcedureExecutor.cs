namespace StackPlan.Application.Abstraction
{
    public interface IStoredProcedureExecutor
    {
        void Execute(string connectionString, string storedProcedureName, int commandTimeoutSeconds = 300);
    }
}
