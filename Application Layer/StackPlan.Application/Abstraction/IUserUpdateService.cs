namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for managing user update operations.
    /// </summary>
    public interface IUserUpdateService
    {
        /// <summary>
        /// Marks a user for update based on their login identifier.
        /// </summary>
        /// <param name="login">The login identifier of the user to mark for update.</param>
        void MarkUserForUpdate(string login);
    }
}
