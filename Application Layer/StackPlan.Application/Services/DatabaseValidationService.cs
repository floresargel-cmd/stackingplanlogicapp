using StackPlan.Domain.Entities;
using StackPlan.Infrasctructure.Logging;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Performs basic validation checks between two <see cref="DatabaseConfig"/> instances
    /// and writes results to the provided <see cref="ILogger"/>.
    /// </summary>
    /// <remarks>
    /// The service compares the <see cref="DatabaseConfig.Server"/> and
    /// <see cref="DatabaseConfig.UserId"/> properties of the two configurations.
    /// Differences are reported using <see cref="ILogger.Error(string)"/>; matches are
    /// reported using <see cref="ILogger.Info(string)"/>.
    /// </remarks>
    public sealed class DatabaseValidationService
    {
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="DatabaseValidationService"/> class.
        /// </summary>
        /// <param name="logger">Logger used to record validation results. Must not be <c>null</c>.</param>
        public DatabaseValidationService(ILogger logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Validates two database configurations by comparing their server instance and user login.
        /// </summary>
        /// <param name="db1">First database configuration to compare. Expected to be non-<c>null</c>.</param>
        /// <param name="db2">Second database configuration to compare. Expected to be non-<c>null</c>.</param>
        /// <remarks>
        /// - If the <see cref="DatabaseConfig.Server"/> values differ, an error message is logged;
        ///   otherwise an informational message is logged indicating the same SQL instance.
        /// - If the <see cref="DatabaseConfig.UserId"/> values differ, an error message is logged;
        ///   otherwise an informational message is logged indicating the same login.
        /// - This method does not return a value and relies on the injected <see cref="ILogger"/>
        ///   to surface validation results.
        /// - Passing <c>null</c> for <paramref name="db1"/> or <paramref name="db2"/> will result
        ///   in a <see cref="System.NullReferenceException"/> at runtime.
        /// </remarks>
        public void Validate(DatabaseConfig db1, DatabaseConfig db2)
        {
            if (db1.Server != db2.Server)
            {
                _logger.Error($"Servers differ: {db1.Server} vs {db2.Server}");
            }
            else
            {
                _logger.Info($"Same SQL instance: {db1.Server}");
            }

            if (db1.UserId != db2.UserId)
            {
                _logger.Error($"User login differs: {db1.UserId} vs {db2.UserId}");
            }
            else
            {
                _logger.Info($"Same login: {db1.UserId}");
            }
        }
    }
}
