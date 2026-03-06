namespace StackPlan.Application.Abstraction
{
    public interface IProductionOrderService
    {
        void ReorderProductionOrdersAndResetBaskets();
    }
}
