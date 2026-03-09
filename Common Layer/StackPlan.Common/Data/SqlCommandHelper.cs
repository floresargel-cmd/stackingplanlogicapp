using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides helper methods for executing SQL commands and queries against SQL Server databases.
    /// </summary>
    public static class SqlCommandHelper
    {
        /// <summary>
        /// Executes a SQL query and returns the results as a DataTable using an existing connection and optional transaction.
        /// </summary>
        /// <param name="connection">The SQL connection to use for the query execution.</param>
        /// <param name="transaction">The SQL transaction to use, or null if not using a transaction.</param>
        /// <param name="sql">The SQL query or stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>A DataTable containing the query results.</returns>
        /// <exception cref="ArgumentNullException">Thrown when connection is null.</exception>
        /// <exception cref="ArgumentException">Thrown when sql is null or whitespace.</exception>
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
        /// Executes a SQL query and returns a single scalar value of the specified type using an existing connection and optional transaction.
        /// </summary>
        /// <typeparam name="T">The type to convert the result to.</typeparam>
        /// <param name="connection">The SQL connection to use for the query execution.</param>
        /// <param name="transaction">The SQL transaction to use, or null if not using a transaction.</param>
        /// <param name="sql">The SQL query or stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameters">An optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>The scalar result converted to type T, or the default value of T if the result is null or DBNull.</returns>
        /// <exception cref="ArgumentNullException">Thrown when connection is null.</exception>
        /// <exception cref="ArgumentException">Thrown when sql is null or whitespace.</exception>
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
        /// Executes a SQL query and returns the results as a DataTable by creating a new connection from the connection string.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL query or stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <returns>A DataTable containing the query results.</returns>
        /// <exception cref="ArgumentException">Thrown when connectionString or sql is null or whitespace.</exception>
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
        /// Asynchronously executes a SQL query and returns the results as a DataTable by creating a new connection from the connection string.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL query or stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a DataTable with the query results.</returns>
        /// <exception cref="ArgumentException">Thrown when connectionString or sql is null or whitespace.</exception>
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
        /// Asynchronously executes a SQL query and returns a single scalar value of the specified type using an existing connection and optional transaction.
        /// </summary>
        /// <typeparam name="T">The type to convert the result to.</typeparam>
        /// <param name="connection">The SQL connection to use for the query execution.</param>
        /// <param name="transaction">The SQL transaction to use, or null if not using a transaction.</param>
        /// <param name="sql">The SQL query or stored procedure to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the SQL command.</param>
        /// <param name="commandType">The type of command (Text or StoredProcedure). Defaults to Text.</param>
        /// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the scalar result converted to type T, or the default value of T if the result is null or DBNull.</returns>
        /// <exception cref="ArgumentNullException">Thrown when connection is null.</exception>
        /// <exception cref="ArgumentException">Thrown when sql is null or whitespace.</exception>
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
