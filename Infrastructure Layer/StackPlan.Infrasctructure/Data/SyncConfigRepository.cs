using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    public sealed class SyncConfigRepository : ISyncConfigRepository
    {
        public void AcquireExclusiveAppLock(SqlConnection conn, SqlTransaction tx, string resourceKey, int lockTimeoutMs)
        {
            if (conn == null)
            {
                throw new ArgumentNullException(nameof(conn));
            }

            if (tx == null)
            {
                throw new ArgumentNullException(nameof(tx));
            }

            if (string.IsNullOrWhiteSpace(resourceKey))
            {
                throw new ArgumentException("Resource key is required.", nameof(resourceKey));
            }

            using (SqlCommand cmd = new SqlCommand(SqlScripts.AcquireExclusiveAppLock, conn, tx))
            {
                cmd.CommandType = CommandType.Text;
                _ = cmd.Parameters.Add("@Resource", SqlDbType.NVarChar, 255).Value = resourceKey;
                _ = cmd.Parameters.Add("@LockTimeout", SqlDbType.Int).Value = lockTimeoutMs;

                object result = cmd.ExecuteScalar();

                if (result == null || Convert.ToInt32(result) < 0)
                {
                    throw new InvalidOperationException($"Unable to acquire application lock for resource '{resourceKey}'.");
                }
            }
        }

        public DateTime? GetLastRunDate(SqlConnection conn, SqlTransaction tx, string syncKey)
        {
            if (conn == null)
            {
                throw new ArgumentNullException(nameof(conn));
            }

            if (tx == null)
            {
                throw new ArgumentNullException(nameof(tx));
            }

            if (string.IsNullOrWhiteSpace(syncKey))
            {
                throw new ArgumentException("Sync key is required.", nameof(syncKey));
            }

            using (SqlCommand cmd = new SqlCommand(SqlScripts.GetLastRunDate, conn, tx))
            {
                cmd.CommandType = CommandType.Text;
                _ = cmd.Parameters.Add("@sync_key", SqlDbType.NVarChar, 100).Value = syncKey;

                object result = cmd.ExecuteScalar();

                return result == null || result == DBNull.Value ? null : (DateTime?)Convert.ToDateTime(result);
            }
        }

        public void UpsertLastRun(SqlConnection conn, SqlTransaction tx, string syncKey, DateTime lastRun)
        {
            if (conn == null)
            {
                throw new ArgumentNullException(nameof(conn));
            }

            if (tx == null)
            {
                throw new ArgumentNullException(nameof(tx));
            }

            if (string.IsNullOrWhiteSpace(syncKey))
            {
                throw new ArgumentException("Sync key is required.", nameof(syncKey));
            }

            using (SqlCommand cmd = new SqlCommand(SqlScripts.UpsertLastRun, conn, tx))
            {
                cmd.CommandType = CommandType.Text;
                _ = cmd.Parameters.Add("@sync_key", SqlDbType.NVarChar, 100).Value = syncKey;
                _ = cmd.Parameters.Add("@last_run", SqlDbType.DateTime).Value = lastRun;

                _ = cmd.ExecuteNonQuery();
            }
        }
    }
}
