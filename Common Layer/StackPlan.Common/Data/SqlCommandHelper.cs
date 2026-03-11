using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Infrasctructure.Data
{
    /// <summary>
    /// Provides helper methods for executing SQL commands and retrieving data from SQL Server databases.
    /// </summary>
    public static class SqlCommandHelper
    {
        /// <summary>
        /// Executes a SQL command and returns the results as a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not using a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>A <see cref="DataTable"/> containing the results of the SQL command.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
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
        /// Executes a SQL command and returns the first column of the first row as a scalar value.
        /// </summary>
        /// <typeparam name="T">The type to convert the scalar result to.</typeparam>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not using a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameters">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>The scalar value converted to type <typeparamref name="T"/>, or the default value if the result is null or <see cref="DBNull"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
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
        /// Creates a new SQL connection using the provided connection string, executes a SQL command, and returns the results as a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <returns>A <see cref="DataTable"/> containing the results of the SQL command.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> or <paramref name="sql"/> is null or whitespace.</exception>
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
        /// Asynchronously creates a new SQL connection using the provided connection string, executes a SQL command, and returns the results as a <see cref="DataTable"/>.
        /// </summary>
        /// <param name="connectionString">The connection string to use for creating the SQL connection.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the asynchronous operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="DataTable"/> with the results of the SQL command.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> or <paramref name="sql"/> is null or whitespace.</exception>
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
        /// Asynchronously executes a SQL command and returns the first column of the first row as a scalar value.
        /// </summary>
        /// <typeparam name="T">The type to convert the scalar result to.</typeparam>
        /// <param name="connection">The SQL connection to use for executing the command.</param>
        /// <param name="transaction">The SQL transaction to associate with the command, or null if not using a transaction.</param>
        /// <param name="sql">The SQL command text to execute.</param>
        /// <param name="commandTimeoutSeconds">The timeout in seconds for the command execution.</param>
        /// <param name="parameterize">An optional action to add parameters to the command.</param>
        /// <param name="commandType">The type of command to execute. Defaults to <see cref="CommandType.Text"/>.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the asynchronous operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the scalar value converted to type <typeparamref name="T"/>, or the default value if the result is null or <see cref="DBNull"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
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
