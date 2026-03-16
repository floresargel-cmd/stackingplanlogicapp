using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for synchronizing temper information for the current job
    /// from a source database to a target database.
    /// </summary>
    public sealed class TemperSyncService : ITemperSyncService
    {
        /// <summary>
        /// Connection string for the source database (where temper names are read from).
        /// </summary>
        private readonly string _sourceConnectionString;

        /// <summary>
        /// Connection string for the target database (where current job records are updated).
        /// </summary>
        private readonly string _targetConnectionString;

        /// <summary>
        /// Strategy used to execute SQL commands and queries against the databases.
        /// </summary>
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Logger instance used to record informational messages and errors.
        /// </summary>
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="TemperSyncService"/> class.
        /// </summary>
        /// <param name="sourceConnectionString">Connection string to the source database. Required.</param>
        /// <param name="targetConnectionString">Connection string to the target database. Required.</param>
        /// <param name="sqlExecutionStrategy">SQL execution strategy used for queries and transactions. Required.</param>
        /// <param name="logger">Logger used to record messages. Required.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sourceConnectionString"/> or <paramref name="targetConnectionString"/> is null or whitespace.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="sqlExecutionStrategy"/> or <paramref name="logger"/> is null.</exception>
        public TemperSyncService(
            string sourceConnectionString,
            string targetConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            if (string.IsNullOrWhiteSpace(sourceConnectionString))
            {
                throw new ArgumentException("Source connection string is required.", nameof(sourceConnectionString));
            }

            if (string.IsNullOrWhiteSpace(targetConnectionString))
            {
                throw new ArgumentException("Target connection string is required.", nameof(targetConnectionString));
            }

            _sourceConnectionString = sourceConnectionString;
            _targetConnectionString = targetConnectionString;
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Attempts to update the temper name for the current job on the target system.
        /// The method:
        /// - Validates the request and the SONum/die values.
        /// - Parses the WO item and lot from SONum.
        /// - Queries the source database for the matching temper name.
        /// - If a valid temper is found, updates the current job record on the target database within a transaction.
        /// </summary>
        /// <param name="request">Request containing SONum, die, press information and other metadata. Must not be null.</param>
        /// <returns>
        /// A <see cref="CurrentJobTemperUpdateResult"/> containing the temper name that was read from the source
        /// and a flag indicating whether the target update was performed.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        public CurrentJobTemperUpdateResult UpdateTemperForCurrentJob(CurrentJobTemperUpdateRequest request) {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            CurrentJobTemperUpdateResult result = new CurrentJobTemperUpdateResult
            {
                TemperName = string.Empty,
                WasUpdated = false
            };

            string soNum = (request.SoNum ?? string.Empty).Trim();
            string die = (request.Die ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(soNum) || string.IsNullOrWhiteSpace(die))
            {
                _logger.Info("Skipped temper update because SONum or die is empty.");
                return result;
            }

            string[] parts = soNum.Split('-');
            if (parts.Length < 3)
            {
                _logger.Info("Skipped temper update because SONum format is invalid.");
                return result;
            }

            string woItem = parts[0] + "-" + parts[1];
            if (!int.TryParse(parts[2], out int woLot))
            {
                _logger.Info("Skipped temper update because WO lot is invalid.");
                return result;
            }

            string sql = string.Format(
                TemperSyncSqlScripts.SelectTemperNameTemplate,
                SanitizeSqlIdentifier(request.PressServerName));

            DataTable temperTable = _sqlExecutionStrategy.FillDataTable(
                _sourceConnectionString,
                sql,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@woItem", SqlDbType.VarChar, woItem, 50);
                    SqlParameterMapper.Add(parameters, "@woLot", SqlDbType.Int, woLot);
                });

            if (temperTable.Rows.Count == 0)
            {
                _logger.Info("No temper name was found in source.");
                return result;
            }

            object value = temperTable.Rows[0]["TemperName"];
            string temperName = value == null || value == DBNull.Value
                ? string.Empty
                : Convert.ToString(value);

            if (string.IsNullOrWhiteSpace(temperName))
            {
                _logger.Info("Source returned an empty temper name.");
                return result;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _targetConnectionString,
                (connection, transaction) =>
                {
                    int updatedRows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        TemperSyncSqlScripts.UpsertTemperForCurrentJob,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@temper", SqlDbType.VarChar, temperName, 50);
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum, 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, die, 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                        });

                    result.TemperName = temperName;
                    result.WasUpdated = updatedRows > 0;
                });

            _logger.Info(
                "Temper sync completed for SONum " +
                soNum +
                " on press " +
                request.PressNum +
                ". Updated: " +
                result.WasUpdated);

            return result;
        }

        /// <summary>
        /// Escapes a SQL identifier fragment by doubling closing bracket characters.
        /// Used to safely inject the press server name into templated SQL.
        /// </summary>
        /// <param name="value">Identifier value to sanitize. Must not be null or whitespace.</param>
        /// <returns>The sanitized identifier with ']' characters escaped as ']]'.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is null or whitespace.</exception>
        private static string SanitizeSqlIdentifier(string value) {
            return string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("Press server name is required.", nameof(value))
                : value.Replace("]", "]]");
        }
    }
}
