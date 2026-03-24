namespace StackPlan.Domain.Constants
{
    public static class UserSqlScripts
    {
        public const string MarkUserForUpdate = @"
            UPDATE [StackPlan].[dbo].[users]
            SET needsupdate = 1
            WHERE login = @login;";
    }
}
