namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for updating profile code information in the database.
    /// This service handles die-related updates with transactional integrity.
    /// </summary>
    public interface IProfileCodeUpdateService
    {
        /// <summary>
        /// Applies die updates to the database using the provided die values.
        /// Empty or whitespace die values are replaced with a sentinel value (-999999).
        /// The operation is executed within a database transaction with ReadCommitted isolation level.
        /// </summary>
        /// <param name="die1">The first die value to update. Can be null or whitespace.</param>
        /// <param name="die2">The second die value to update. Can be null or whitespace.</param>
        /// <remarks>
        /// If both <paramref name="die1"/> and <paramref name="die2"/> are null or whitespace, 
        /// the method will skip the update operation and log an informational message.
        /// Empty die values are automatically converted to "-999999" before database execution.
        /// </remarks>
        void ApplyDieUpdates(string die1, string die2);
    }
}
