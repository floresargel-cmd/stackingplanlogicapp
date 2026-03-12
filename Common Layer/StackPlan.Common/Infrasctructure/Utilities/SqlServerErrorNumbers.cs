namespace StackPlan.Common.Infrasctructure.Utilities
{
    /// <summary>
    /// Contains constants for SQL Server error numbers used throughout the application
    /// for exception handling and retry logic.
    /// </summary>
    public static class SqlServerErrorNumbers
    {
        /// <summary>
        /// SQL Server error number 1205 - Transaction was chosen as the deadlock victim.
        /// This error occurs when a transaction is terminated because it was selected as the deadlock victim
        /// during a deadlock situation with another transaction.
        /// </summary>
        public const int DeadlockVictim = 1205;
    }
}
