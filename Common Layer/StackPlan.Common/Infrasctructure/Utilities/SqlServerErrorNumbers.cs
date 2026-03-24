namespace StackPlan.Common.Infrasctructure.Utilities
{
    /// <summary>
    /// Provides constant values for well-known SQL Server error numbers.
    /// </summary>
    public static class SqlServerErrorNumbers
    {
        /// <summary>
        /// The SQL Server error number for a deadlock victim (1205).
        /// This error occurs when a transaction is chosen as a deadlock victim by SQL Server.
        /// </summary>
        public const int DeadlockVictim = 1205;
    }
}
