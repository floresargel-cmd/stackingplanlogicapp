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
    /// Provides functionality to synchronize the temper name for the current job between source and target databases.
    /// </summary>
    public sealed class TemperSyncService : ITemperSyncService
    {
        private readonly string _sourceConnectionString;

        private readonly string _targetConnectionString;

        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="TemperSyncService"/> class.
        /// </summary>
        /// <param name="sourceConnectionString">The connection string for the source database.</param>
        /// <param name="targetConnectionString">The connection string for the target database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy to use for database operations.</param>
        /// <param name="logger">The logger instance for logging information and errors.</param>
        /// <exception cref="ArgumentException">Thrown if any connection string is null or whitespace.</exception>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="sqlExecutionStrategy"/> or <paramref name="logger"/> is null.</exception>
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
        /// Updates the temper name for the current job in the target database by retrieving it from the source database.
        /// </summary>
        /// <param name="request">The request containing job and press information.</param>
        /// <returns>
        /// A <see cref="CurrentJobTemperUpdateResult"/> indicating the temper name and whether the update was successful.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="request"/> is null.</exception>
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
        /// Sanitizes a SQL identifier by escaping closing brackets.
        /// </summary>
        /// <param name="value">The identifier value to sanitize.</param>
        /// <returns>The sanitized SQL identifier.</returns>
        /// <exception cref="ArgumentException">Thrown if <paramref name="value"/> is null or whitespace.</exception>
        private static string SanitizeSqlIdentifier(string value) {
            return string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("Press server name is required.", nameof(value))
                : value.Replace("]", "]]");
        }
    }
}
