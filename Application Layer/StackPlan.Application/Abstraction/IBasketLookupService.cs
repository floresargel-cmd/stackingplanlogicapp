namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines methods for retrieving basket and basket layer identifiers from a SQL Server instance.
    /// </summary>
    public interface IBasketLookupService
    {
        /// <summary>
        /// Retrieves the identifier of the most recently created basket from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name or connection string of the SQL Server instance.</param>
        /// <returns>The last basket identifier as a string.</returns>
        string GetLastBasketId(string sqlServerName);

        /// <summary>
        /// Retrieves the identifier of the most recently created basket layer from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name or connection string of the SQL Server instance.</param>
        /// <returns>The last basket layer identifier as a string.</returns>
        string GetLastBasketLayerId(string sqlServerName);

        /// <summary>
        /// Retrieves the identifier of the most recently completed basket from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name or connection string of the SQL Server instance.</param>
        /// <returns>The last completed basket identifier as a string.</returns>
        string GetLastCompletedBasketId(string sqlServerName);

        /// <summary>
        /// Retrieves the identifier of the most recently completed basket layer from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name or connection string of the SQL Server instance.</param>
        /// <returns>The last completed basket layer identifier as a string.</returns>
        string GetLastCompletedBasketLayerId(string sqlServerName);
    }
}