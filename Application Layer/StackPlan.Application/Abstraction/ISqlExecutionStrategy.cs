using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;


namespace StackPlan.Application.Abstraction
{
    public interface ISqlExecutionStrategy
    {
        DataTable ExecuteDataTable(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameterize = null,
           CommandType commandType = CommandType.Text);

        T ExecuteScalar<T>(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text);

        void ExecuteInTransaction(
           string connectionString,
           Action<SqlConnection, SqlTransaction> action,
           IsolationLevel isolationLevel = IsolationLevel.ReadCommitted);

        T ExecuteInTransaction<T>(
           string connectionString,
           Func<SqlConnection, SqlTransaction, T> action,
           IsolationLevel isolationLevel = IsolationLevel.ReadCommitted);

        int ExecuteNonQuery(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text);

        DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text);

        Task<DataTable> FillDataTableAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default);

        void ExecuteInTransaction(
            SqlConnection connection,
            Action<SqlConnection, SqlTransaction> action,
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted);
    }
}
