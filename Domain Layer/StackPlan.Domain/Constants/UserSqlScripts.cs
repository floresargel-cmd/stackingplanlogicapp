namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for user-related database operations.
    /// </summary>
    public static class UserSqlScripts
    {
        /// <summary>
        /// SQL script to mark a user for update by setting the needsupdate flag to 1.
        /// </summary>
        /// <remarks>
        /// This script updates the users table in the StackPlan database.
        /// The script requires a parameter:
        /// <list type="bullet">
        /// <item><description>@login - The login identifier of the user to be marked for update</description></item>
        /// </list>
        /// </remarks>
        public const string MarkUserForUpdate = @"
            UPDATE [StackPlan].[dbo].[users]
            SET needsupdate = 1
            WHERE login = @login;";
    }
}
