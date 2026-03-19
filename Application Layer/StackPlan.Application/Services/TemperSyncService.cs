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
    /// Synchronizes temper information for the currently running job on a press by
    /// reading the temper name from a source database and upserting it into a target database.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This service implements <see cref="ITemperSyncService"/> and follows a two-phase approach:
    /// <list type="number">
    ///   <item>
    ///     <description>
    ///       Query the source (press server) database using the work-order item and lot
    ///       parsed from the sales order number to resolve the temper name.
    ///     </description>
    ///   </item>
    ///   <item>
    ///     <description>
    ///       Upsert the resolved temper name into the target database within a transaction,
    ///       keyed by sales order number, die, and press number.
    ///     </description>
    ///   </item>
    /// </list>
    /// </para>
    /// <para>
    /// All database operations are delegated to an <see cref="ISqlExecutionStrategy"/>
    /// instance, making the class testable and decoupled from concrete ADO.NET logic.
    /// </para>
    /// </remarks>
    public sealed class TemperSyncService : ITemperSyncService
    {
        private readonly string _sourceConnectionString;

        private readonly string _targetConnectionString;

        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="TemperSyncService"/> class.
        /// </summary>
        /// <param name="sourceConnectionString">
        /// The connection string for the source database (press server) from which the
        /// temper name is read. Must not be <c>null</c>, empty, or whitespace.
        /// </param>
        /// <param name="targetConnectionString">
        /// The connection string for the target database where the temper information
        /// is upserted. Must not be <c>null</c>, empty, or whitespace.
        /// </param>
        /// <param name="sqlExecutionStrategy">
        /// An <see cref="ISqlExecutionStrategy"/> used to execute all SQL commands and queries.
        /// Must not be <c>null</c>.
        /// </param>
        /// <param name="logger">
        /// An <see cref="ILogger"/> instance used to record informational messages
        /// during the sync process. Must not be <c>null</c>.
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="sourceConnectionString"/> or
        /// <paramref name="targetConnectionString"/> is <c>null</c>, empty, or whitespace.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="sqlExecutionStrategy"/> or <paramref name="logger"/> is <c>null</c>.
        /// </exception>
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
        /// Looks up the temper name from the source press-server database and upserts it
        /// into the target database for the current job identified by the given request.
        /// </summary>
        /// <param name="request">
        /// A <see cref="CurrentJobTemperUpdateRequest"/> that contains the press server name,
        /// press number, sales order number (<c>SoNum</c>), and die identifier needed to
        /// resolve and apply the temper.
        /// </param>
        /// <returns>
        /// A <see cref="CurrentJobTemperUpdateResult"/> where
        /// <see cref="CurrentJobTemperUpdateResult.TemperName"/> is the resolved temper name
        /// (or <see cref="string.Empty"/> if the temper could not be determined) and
        /// <see cref="CurrentJobTemperUpdateResult.WasUpdated"/> indicates whether the target
        /// database was modified.
        /// </returns>
        /// <remarks>
        /// <para>The method performs the following steps:</para>
        /// <list type="number">
        ///   <item>
        ///     <description>
        ///       Validates the request; returns an empty result early if <c>SoNum</c> or
        ///       <c>Die</c> is blank.
        ///     </description>
        ///   </item>
        ///   <item>
        ///     <description>
        ///       Parses <c>SoNum</c> into a work-order item (<c>parts[0]-parts[1]</c>) and
        ///       a numeric work-order lot (<c>parts[2]</c>). Returns early if the format is
        ///       invalid or the lot is not an integer.
        ///     </description>
        ///   </item>
        ///   <item>
        ///     <description>
        ///       Queries the source database for the temper name using
        ///       <see cref="TemperSyncSqlScripts.SelectTemperNameTemplate"/>.
        ///     </description>
        ///   </item>
        ///   <item>
        ///     <description>
        ///       If a non-empty temper name is found, upserts it into the target database
        ///       within a transaction using
        ///       <see cref="TemperSyncSqlScripts.UpsertTemperForCurrentJob"/>.
        ///     </description>
        ///   </item>
        /// </list>
        /// <para>
        /// All SQL commands use a 120-second timeout. The press server name is sanitized
        /// before being interpolated into the SQL statement to mitigate SQL-injection risk.
        /// </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="request"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <see cref="CurrentJobTemperUpdateRequest.PressServerName"/> is
        /// <c>null</c>, empty, or whitespace (via <see cref="SanitizeSqlIdentifier"/>).
        /// </exception>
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
        /// Escapes closing square-bracket characters in a SQL identifier to help prevent
        /// SQL-injection when the value is interpolated into a dynamic SQL statement.
        /// </summary>
        /// <param name="value">The raw identifier value to sanitize (e.g., a press server name).</param>
        /// <returns>The sanitized identifier with <c>]</c> characters doubled as <c>]]</c>.</returns>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="value"/> is <c>null</c>, empty, or whitespace.
        /// </exception>
        private static string SanitizeSqlIdentifier(string value) {
            return string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("Press server name is required.", nameof(value))
                : value.Replace("]", "]]");
        }
    }
}
