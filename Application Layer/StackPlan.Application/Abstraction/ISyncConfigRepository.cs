using System;
using System.Data.SqlClient;

namespace StackPlan.Application.Abstraction
{
    public interface ISyncConfigRepository
    {
        void AcquireExclusiveAppLock(SqlConnection conn, SqlTransaction tx, string resourceKey, int lockTimeoutMs);
        DateTime? GetLastRunDate(SqlConnection conn, SqlTransaction tx, string syncKey);
        void UpsertLastRun(SqlConnection conn, SqlTransaction tx, string syncKey, DateTime lastRun);
    }
}
