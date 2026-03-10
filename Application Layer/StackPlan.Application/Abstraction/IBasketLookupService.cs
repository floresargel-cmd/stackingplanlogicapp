namespace StackPlan.Application.Abstractions
{
    /// <summary>
    /// Provides methods to retrieve basket and basket layer identifiers from a SQL Server database.
    /// </summary>
    public interface IBasketLookupService
    {
        /// <summary>
        /// Retrieves the identifier of the last basket from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server to query.</param>
        /// <returns>The last basket identifier as a string, or an empty string if not found.</returns>
        string GetLastBasketId(string sqlServerName);

        /// <summary>
        /// Retrieves the identifier of the last basket layer from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server to query.</param>
        /// <returns>The last basket layer identifier as a string, or an empty string if not found.</returns>
        string GetLastBasketLayerId(string sqlServerName);

        /// <summary>
        /// Retrieves the identifier of the last completed basket from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server to query.</param>
        /// <returns>The last completed basket identifier as a string, or an empty string if not found.</returns>
        string GetLastCompletedBasketId(string sqlServerName);

        /// <summary>
        /// Retrieves the identifier of the last completed basket layer from the specified SQL Server.
        /// </summary>
        /// <param name="sqlServerName">The name of the SQL Server to query.</param>
        /// <returns>The last completed basket layer identifier as a string, or an empty string if not found.</returns>
        string GetLastCompletedBasketLayerId(string sqlServerName);
    }
}