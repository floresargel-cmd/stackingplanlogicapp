namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for updating length information associated with a specific sales order number (soNum)
    /// on a given linked server.
    /// </summary>
    public interface ILengthUpdateService
    {
        /// <summary>
        /// Updates the length data for the specified sales order number (<paramref name="soNum"/>) 
        /// on the provided linked server (<paramref name="linkedServerName"/>).
        /// </summary>
        /// <param name="linkedServerName">The name of the linked server where the update should be performed.</param>
        /// <param name="soNum">The sales order number for which the length information will be updated.</param>
        void UpdateLengthForSoNum(string linkedServerName, string soNum);
    }
}
