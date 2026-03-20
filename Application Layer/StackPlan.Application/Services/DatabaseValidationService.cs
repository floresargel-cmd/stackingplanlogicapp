using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Entities;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides validation logic for comparing two database configurations.
    /// Logs warnings or informational messages based on differences or similarities
    /// between the provided <see cref="DatabaseConfig"/> instances.
    /// </summary>
    public sealed class DatabaseValidationService
    {
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="DatabaseValidationService"/> class.
        /// </summary>
        /// <param name="logger">The logger used for recording validation results.</param>
        public DatabaseValidationService(ILogger logger) {
            _logger = logger;
        }

        /// <summary>
        /// Validates two database configurations by comparing their server and user login values.
        /// Logs a warning if the values differ, or an informational message if they are the same.
        /// </summary>
        /// <param name="db1">The first database configuration to compare.</param>
        /// <param name="db2">The second database configuration to compare.</param>
        public void Validate(DatabaseConfig db1, DatabaseConfig db2) {
            if (db1.Server != db2.Server)
            {
                _logger.Warn($"Servers differ: {db1.Server} vs {db2.Server}");
            }
            else
            {
                _logger.Info($"Same SQL instance: {db1.Server}");
            }

            if (db1.UserId != db2.UserId)
            {
                _logger.Warn($"User login differs: {db1.UserId} vs {db2.UserId}");
            }
            else
            {
                _logger.Info($"Same login: {db1.UserId}");
            }
        }
    }
}
