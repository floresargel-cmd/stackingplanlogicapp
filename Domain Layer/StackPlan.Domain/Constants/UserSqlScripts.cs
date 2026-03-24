// -------------------------------------------------------------------------------------------------
// <copyright file="UserSqlScripts.cs" company="Lorval Capital Management">
//   Copyright (c) Lorval Capital Management. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------------------------
// <summary>
//   Contains constant SQL scripts related to user operations in the StackPlan domain.
// </summary>

namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides constant SQL scripts for user-related database operations.
    /// </summary>
    public static class UserSqlScripts
    {
        /// <summary>
        /// SQL script to mark a user as needing an update by setting the <c>needsupdate</c> flag to 1
        /// for the user with the specified login in the <c>users</c> table.
        /// </summary>
        public const string MarkUserForUpdate = @"
            UPDATE [StackPlan].[dbo].[users]
            SET needsupdate = 1
            WHERE login = @login;";
    }
}
