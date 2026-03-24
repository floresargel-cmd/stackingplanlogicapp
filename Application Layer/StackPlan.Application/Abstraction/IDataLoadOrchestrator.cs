namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for orchestrating data load operations with execution control.
    /// </summary>
    public interface IDataLoadOrchestrator
    {
        /// <summary>
        /// Executes a data load operation using the specified stored procedure and source connection string,
        /// but only if the operation identified by <paramref name="syncKey"/> has not already been executed today.
        /// </summary>
        /// <param name="syncKey">
        /// A unique key representing the synchronization or data load operation to track daily execution.
        /// </param>
        /// <param name="storedProcedureName">
        /// The name of the stored procedure to execute for the data load.
        /// </param>
        /// <param name="sourceConnectionString">
        /// The connection string to the source database from which data will be loaded.
        /// </param>
        void RunIfNotExecutedToday(string syncKey, string storedProcedureName, string sourceConnectionString);
    }
}
