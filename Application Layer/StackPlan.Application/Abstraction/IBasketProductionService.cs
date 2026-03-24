using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for services that handle production updates based on basket data.
    /// </summary>
    public interface IBasketProductionService
    {
        /// <summary>
        /// Updates production information using the data provided in the specified basket update request.
        /// </summary>
        /// <param name="request">
        /// The <see cref="BasketProductionUpdateRequest"/> containing the details required to update production from a basket.
        /// </param>
        void UpdateProductionFromBasket(BasketProductionUpdateRequest request);
    }
}
