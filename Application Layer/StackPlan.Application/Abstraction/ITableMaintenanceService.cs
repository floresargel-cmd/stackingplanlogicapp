using System.Data.SqlClient;

namespace StackPlan.Application.Abstraction
{
    public interface ITableMaintenanceService
    {
        void TruncateTable(SqlConnection conn, SqlTransaction tx, string tableName);
    }
}
