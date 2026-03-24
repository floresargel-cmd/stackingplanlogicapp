namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for services that handle marking users for update operations.
    /// </summary>
    public interface IUserUpdateService
    {
        /// <summary>
        /// Marks the specified user, identified by their login, as requiring an update.
        /// </summary>
        /// <param name="login">The login identifier of the user to be marked for update.</param>
        void MarkUserForUpdate(string login);
    }
}
