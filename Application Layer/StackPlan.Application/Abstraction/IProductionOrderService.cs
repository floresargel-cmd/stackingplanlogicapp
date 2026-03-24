namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines operations related to production orders within the application.
    /// </summary>
    public interface IProductionOrderService
    {
        /// <summary>
        /// Reorders the production orders and resets the associated baskets to their initial state.
        /// This operation is typically used to restore or reorganize the production sequence and ensure basket data consistency.
        /// </summary>
        void ReorderProductionOrdersAndResetBaskets();
    }
}
