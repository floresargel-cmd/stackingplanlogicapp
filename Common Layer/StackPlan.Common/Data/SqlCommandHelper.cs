using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Common.Data
{
    /// <summary>
    /// Provides static helper methods for executing SQL commands and retrieving results using <see cref="SqlConnection"/>, <see cref="SqlCommand"/>, and related ADO.NET types.
    /// Supports both synchronous and asynchronous operations for executing queries and commands.
    /// </summary>
    public static class SqlCommandHelper
    {
        /// <summary>
        /// Executes a SQL query and returns the results as a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="connection">The open <see cref="SqlConnection"/> to use.</param>
        /// <param name="transaction">The <see cref="SqlTransaction"/> to enlist the command in, or null.</param>
        /// <param name="sql">The SQL query or command to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">An optional delegate to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text, StoredProcedure, etc.).</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="connection"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown if <paramref name="sql"/> is null or whitespace.</exception>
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

        /// <summary>
        /// Executes a SQL command and returns the first column of the first row in the result set as the specified type.
        /// </summary>
        /// <typeparam name="T">The expected type of the result.</typeparam>
        /// <param name="connection">The open <see cref="SqlConnection"/> to use.</param>
        /// <param name="transaction">The <see cref="SqlTransaction"/> to enlist the command in, or null.</param>
        /// <param name="sql">The SQL query or command to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameters">An optional delegate to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text, StoredProcedure, etc.).</param>
        /// <returns>The value of the first column of the first row in the result set, or default if no result.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="connection"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown if <paramref name="sql"/> is null or whitespace.</exception>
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

        /// <summary>
        /// Executes a SQL query using a connection string and returns the results as a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="connectionString">The connection string to use for the database connection.</param>
        /// <param name="sql">The SQL query or command to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">An optional delegate to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text, StoredProcedure, etc.).</param>
        /// <returns>A <see cref="DataTable"/> containing the query results.</returns>
        /// <exception cref="ArgumentException">Thrown if <paramref name="connectionString"/> or <paramref name="sql"/> is null or whitespace.</exception>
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

        /// <summary>
        /// Asynchronously executes a SQL query using a connection string and returns the results as a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="connectionString">The connection string to use for the database connection.</param>
        /// <param name="sql">The SQL query or command to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">An optional delegate to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text, StoredProcedure, etc.).</param>
        /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous operation, with a <see cref="DataTable"/> result containing the query results.</returns>
        /// <exception cref="ArgumentException">Thrown if <paramref name="connectionString"/> or <paramref name="sql"/> is null or whitespace.</exception>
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

        /// <summary>
        /// Asynchronously executes a SQL command and returns the first column of the first row in the result set as the specified type.
        /// </summary>
        /// <typeparam name="T">The expected type of the result.</typeparam>
        /// <param name="connection">The open <see cref="SqlConnection"/> to use.</param>
        /// <param name="transaction">The <see cref="SqlTransaction"/> to enlist the command in, or null.</param>
        /// <param name="sql">The SQL query or command to execute.</param>
        /// <param name="commandTimeoutSeconds">The command timeout in seconds.</param>
        /// <param name="parameterize">An optional delegate to add parameters to the command.</param>
        /// <param name="commandType">The type of the command (Text, StoredProcedure, etc.).</param>
        /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous operation, with the result of the first column of the first row, or default if no result.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="connection"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown if <paramref name="sql"/> is null or whitespace.</exception>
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
