using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Common.Data
{
    public static class SqlCommandHelper
    {
        public static DataTable ExecuteDataTable(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameterize = null,
           CommandType commandType = CommandType.Text) {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new ArgumentException("SQL is required.", nameof(sql));
            }

            DataTable table = new DataTable();

            using (SqlCommand command = new SqlCommand(sql, connection, transaction))
            using (SqlDataAdapter adapter = new SqlDataAdapter(command))
            {
                command.CommandType = commandType;
                command.CommandTimeout = commandTimeoutSeconds;

                parameterize?.Invoke(command.Parameters);

                _ = adapter.Fill(table);
            }

            return table;
        }

        public static T ExecuteScalar<T>(
           SqlConnection connection,
           SqlTransaction transaction,
           string sql,
           int commandTimeoutSeconds,
           Action<SqlParameterCollection> parameters = null,
           CommandType commandType = CommandType.Text) {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new ArgumentException("SQL cannot be null or empty.", nameof(sql));
            }

            using (SqlCommand cmd = new SqlCommand(sql, connection, transaction))
            {
                cmd.CommandType = commandType;
                cmd.CommandTimeout = commandTimeoutSeconds;

                parameters?.Invoke(cmd.Parameters);

                object result = cmd.ExecuteScalar();

                return result == null || result == DBNull.Value ? default : (T)Convert.ChangeType(result, typeof(T));
            }
        }

        public static DataTable FillDataTable(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text) {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string cannot be null or empty.", nameof(connectionString));
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new ArgumentException("SQL cannot be null or empty.", nameof(sql));
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.CommandType = commandType;
                cmd.CommandTimeout = commandTimeoutSeconds;

                parameterize?.Invoke(cmd.Parameters);

                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    DataTable table = new DataTable();

                    conn.Open();
                    _ = adapter.Fill(table);

                    return table;
                }
            }
        }

        public static async Task<DataTable> FillDataTableAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default) {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new ArgumentException("SQL is required.", nameof(sql));
            }

            DataTable table = new DataTable();

            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.CommandType = commandType;
                command.CommandTimeout = commandTimeoutSeconds;

                parameterize?.Invoke(command.Parameters);

                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    table.Load(reader);
                }
            }

            return table;
        }

        public static async Task<T> ExecuteScalarAsync<T>(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            int commandTimeoutSeconds,
            Action<SqlParameterCollection> parameterize = null,
            CommandType commandType = CommandType.Text,
            CancellationToken cancellationToken = default) {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new ArgumentException("SQL is required.", nameof(sql));
            }

            using (SqlCommand command = new SqlCommand(sql, connection, transaction))
            {
                command.CommandType = commandType;
                command.CommandTimeout = commandTimeoutSeconds;

                parameterize?.Invoke(command.Parameters);

                object result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);

                return result == null || result == DBNull.Value ? default : (T)Convert.ChangeType(result, typeof(T));
            }
        }
    }
}
