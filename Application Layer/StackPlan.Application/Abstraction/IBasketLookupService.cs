namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Provides methods for retrieving basket and layer identifiers from the APEX database.
    /// </summary>
    public interface IBasketLookupService
    {
        /// <summary>
        /// Retrieves the most recent basket identifier from the basket table.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>The last basket ID ordered by basket_id in descending order.</returns>
        string GetLastBasketId(string pressServerName);

        /// <summary>
        /// Retrieves the most recent completed basket identifier from the basket table.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>The last completed basket ID where completed_dt is not null, ordered by completed_dt and basket_id in descending order.</returns>
        string GetLastCompletedBasketId(string pressServerName);

        /// <summary>
        /// Retrieves the most recent completed layer identifier from the basket table.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>The last completed layer ID where both completed_dt and layer_id are not null, ordered by completed_dt and layer_id in descending order.</returns>
        string GetLastCompletedLayerId(string pressServerName);

        /// <summary>
        /// Retrieves the most recent layer identifier from the basket table.
        /// </summary>
        /// <param name="pressServerName">The name of the press server to query.</param>
        /// <returns>The last layer ID where layer_id is not null, ordered by basket_id and layer_id in descending order.</returns>
        string GetLastLayerId(string pressServerName);
    }
}
