namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for updating profile codes by applying die updates.
    /// Implementations of this interface should provide logic to update or synchronize
    /// profile codes based on the provided die identifiers.
    /// </summary>
    public interface IProfileCodeUpdateService
    {
        /// <summary>
        /// Applies updates to profile codes using the specified die identifiers.
        /// </summary>
        /// <param name="die1">The identifier of the first die to be used in the update process.</param>
        /// <param name="die2">The identifier of the second die to be used in the update process.</param>
        void ApplyDieUpdates(string die1, string die2);
    }
}
