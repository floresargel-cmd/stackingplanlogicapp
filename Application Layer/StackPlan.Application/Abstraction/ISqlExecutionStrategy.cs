using System;
using System.Data;
using System.Data.SqlClient;
using System.Transactions;
using SqlIsolationLevel = System.Data.IsolationLevel;


namespace StackPlan.Application.Abstraction
{
    public interface ISqlExecutionStrategy
    {
        int ExecuteNonQuery(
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
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text);

        DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text);

        void ExecuteInTransaction(
            string connectionString,
            SqlIsolationLevel isolationLevel,
            Action<SqlConnection, SqlTransaction> action);

        void ExecuteInTransactionScope(
            TransactionScopeOption scopeOption,
            System.Transactions.IsolationLevel isolationLevel,
            TimeSpan timeout,
            Action action);
    }
}
