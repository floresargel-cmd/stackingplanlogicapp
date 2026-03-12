using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Entities;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides validation services for comparing database configurations.
    /// </summary>
    /// <remarks>
    /// This service validates that two database configurations have matching server instances and user credentials.
    /// Validation results are logged using the configured logger.
    /// </remarks>
    public sealed class DatabaseValidationService
    {
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="DatabaseValidationService"/> class.
        /// </summary>
        /// <param name="logger">The logger instance used to log validation results.</param>
        public DatabaseValidationService(ILogger logger) {
            _logger = logger;
        }

        /// <summary>
        /// Validates that two database configurations have matching server and user credentials.
        /// </summary>
        /// <param name="db1">The first database configuration to compare.</param>
        /// <param name="db2">The second database configuration to compare.</param>
        /// <remarks>
        /// This method compares the Server and UserId properties of both configurations.
        /// Errors are logged if the values differ, and informational messages are logged if they match.
        /// </remarks>
        public void Validate(DatabaseConfig db1, DatabaseConfig db2) {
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
