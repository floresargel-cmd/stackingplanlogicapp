using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Entities;

namespace StackPlan.Application.Services
{
    public sealed class DatabaseValidationService
    {
        private readonly ILogger _logger;

        public DatabaseValidationService(ILogger logger) {
            _logger = logger;
        }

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
