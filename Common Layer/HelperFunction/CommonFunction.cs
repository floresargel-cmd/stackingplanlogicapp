using System;
using System.Data;
using System.Data.SqlClient;

namespace HelperFunction
{
    /// <summary>
    /// Utility helpers for reading and writing the <c>last_run</c> timestamp in the <c>dbo.sync_config</c> table.
    /// These helpers centralize the SQL used to read and upsert the last-run date for a given synchronization key
    /// and apply conservative locking to avoid race conditions when multiple processes access the same key.
    /// </summary>
    public static class CommonFunction
    {

        /// <summary>
        /// Retrieves the previously stored <c>last_run</c> date for the provided <paramref name="syncKey"/>.
        /// </summary>
        /// <param name="conn">
        /// An open <see cref="SqlConnection"/> against the database that contains <c>dbo.sync_config</c>.
        /// The connection must be open; this method does not open or close the connection.
        /// </param>
        /// <param name="tx">
        /// An optional <see cref="SqlTransaction"/> to execute the query in. May be <c>null</c>.
        /// If provided, the command will enlist in this transaction.
        /// </param>
        /// <param name="syncKey">The synchronization key used to look up the stored <c>last_run</c> value.</param>
        /// <returns>
        /// The stored <see cref="DateTime"/> (date portion only) if a row exists for <paramref name="syncKey"/>;
        /// otherwise <c>null</c>.
        /// </returns>
        /// <remarks>
        /// The query casts <c>last_run</c> to <c>date</c> (time portion is discarded).
        /// The SQL uses <c>WITH (UPDLOCK, HOLDLOCK)</c> to acquire a lock on the selected row to prevent
        /// concurrency anomalies when callers subsequently update or insert the same key.
        /// Ensure that <c>sync_key</c> is indexed or unique in <c>dbo.sync_config</c> to keep locks tight:
        /// <code>
        /// CREATE UNIQUE INDEX UX_sync_config_sync_key ON dbo.sync_config(sync_key);
        /// </code>
        /// This method can throw <see cref="SqlException"/> for database errors and <see cref="InvalidOperationException"/>
        /// if the connection is not open.
        /// </remarks>
        public static DateTime? GetLastRunDate(SqlConnection conn, SqlTransaction tx, string syncKey)
        {
            // Ensure sync_key is indexed/unique to keep locks tight:
            // CREATE UNIQUE INDEX UX_sync_config_sync_key ON dbo.sync_config(sync_key);

            const string sql = @"
                SELECT CAST(last_run AS date)
                FROM dbo.sync_config WITH (UPDLOCK, HOLDLOCK)
                WHERE sync_key = @sync_key;";
           object result=null;
            using (SqlCommand cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add("@sync_key", SqlDbType.NVarChar, 100).Value = syncKey;
                result = cmd.ExecuteScalar();
            }
            if (result == null || result == DBNull.Value) return null;

            return Convert.ToDateTime(result);
        }

        /// <summary>
        /// Inserts or updates the <c>last_run</c> value for the specified <paramref name="syncKey"/>.
        /// </summary>
        /// <param name="conn">
        /// An open <see cref="SqlConnection"/> against the database that contains <c>dbo.sync_config</c>.
        /// The connection must be open; this method does not open or close the connection.
        /// </param>
        /// <param name="tx">
        /// An optional <see cref="SqlTransaction"/> to execute the command in. May be <c>null</c>.
        /// If provided, the command will enlist in this transaction.
        /// </param>
        /// <param name="syncKey">The synchronization key to insert or update.</param>
        /// <param name="lastRun">The <see cref="DateTime"/> value to store as <c>last_run</c>.</param>
        /// <remarks>
        /// This method uses a T-SQL <c>MERGE</c> statement to perform an "upsert" (update if present, insert otherwise).
        /// Be aware that <c>MERGE</c> has historically had edge cases in SQL Server; if you observe unexpected behavior,
        /// replace the <c>MERGE</c> with an <c>UPDATE</c> followed by an <c>IF @@ROWCOUNT=0 INSERT</c> pattern.
        ///
        /// The SQL is executed through <c>DBWrapper.SQL.ExecuteSqlDBHelper</c> with a 60 second timeout.
        /// This method can throw <see cref="SqlException"/> for database errors and <see cref="InvalidOperationException"/>
        /// if the connection is not open.
        /// </remarks>
        public static void UpsertLastRun(SqlConnection conn, SqlTransaction tx, string syncKey, DateTime lastRun)
        {
            // NOTE: MERGE has a long history of edge cases in SQL Server.
            // If you ever see weirdness, replace MERGE with:
            //   UPDATE ...; IF @@ROWCOUNT=0 INSERT ...
            const string sql = @"
                MERGE dbo.sync_config AS target
                USING (SELECT @sync_key AS sync_key, @last_run AS last_run) AS source
                ON target.sync_key = source.sync_key
                WHEN MATCHED THEN
                    UPDATE SET last_run = source.last_run
                WHEN NOT MATCHED THEN
                    INSERT (sync_key, last_run) VALUES (source.sync_key, source.last_run);";
            DBWrapper.SQL.ExecuteSqlDBHelper(conn, tx, sql, 60, new SqlParameter("@sync_key", SqlDbType.NVarChar, 255) { Value = syncKey },
                new SqlParameter("@last_run", SqlDbType.DateTime) { Value = lastRun });

        }
    }
}
