namespace StackPlan.Application.Abstractions
{
    public interface IBasketLookupService
    {
        string GetLastBasketId(string sqlServerName);
        string GetLastBasketLayerId(string sqlServerName);
        string GetLastCompletedBasketId(string sqlServerName);
        string GetLastCompletedBasketLayerId(string sqlServerName);
    }
}