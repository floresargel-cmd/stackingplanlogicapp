using System.Data.SqlClient;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for performing maintenance operations on database tables.
    /// </summary>
    public interface ITableMaintenanceService
    {
        /// <summary>
        /// Truncates all data from the specified table within the context of an existing SQL connection and transaction.
        /// </summary>
        /// <param name="conn">The open <see cref="SqlConnection"/> to the database.</param>
        /// <param name="tx">The <see cref="SqlTransaction"/> under which the truncate operation should be executed.</param>
        /// <param name="tableName">The name of the table to truncate.</param>
        void TruncateTable(SqlConnection conn, SqlTransaction tx, string tableName);
    }
}
