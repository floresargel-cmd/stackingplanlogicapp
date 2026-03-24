namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for executing a stored procedure against a database.
    /// </summary>
    public interface IStoredProcedureExecutor
    {
        /// <summary>
        /// Executes the specified stored procedure using the provided connection string.
        /// </summary>
        /// <param name="connectionString">The connection string to the target database.</param>
        /// <param name="storedProcedureName">The name of the stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">
        /// The command timeout in seconds. Defaults to 300 seconds if not specified.
        /// </param>
        void Execute(string connectionString, string storedProcedureName, int commandTimeoutSeconds = 300);
    }
}
