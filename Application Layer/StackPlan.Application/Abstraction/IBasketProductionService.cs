using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines the contract for services that manage basket production updates from press operations.
    /// </summary>
    /// <remarks>
    /// This service interface provides operations to update production records based on basket data
    /// received from press operations. Implementations handle validation of basket information,
    /// retrieval of piece counts, and updating production records within transactional contexts.
    /// </remarks>
    public interface IBasketProductionService
    {
        /// <summary>
        /// Updates production records based on basket data from press operations.
        /// </summary>
        /// <param name="request">
        /// The request containing basket and production information including press server details,
        /// current and previous basket identifiers, sales order number, die information, position data,
        /// and layer information.
        /// </param>
        /// <remarks>
        /// Implementations should validate basket information, ensure data consistency,
        /// and update production records atomically. The operation typically involves
        /// cross-database queries and transactional updates.
        /// </remarks>
        void UpdateProductionFromBasket(BasketProductionUpdateRequest request);
    }
}
