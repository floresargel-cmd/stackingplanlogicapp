using StackPlan.Application.Abstraction;
using StackPlan.Infrasctructure.Logging;
using StackPlan.Infrasctructure.Utilities;
using System;
using System.Data.SqlClient;
using System.Threading;

namespace StackPlan.Application.Services
{
    public sealed class DeadlockRetryService : IDeadlockRetry
    {
        private readonly ILogger _logger;

        public DeadlockRetryService(ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Execute(Action action, int maxRetries = 3)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            _ = Execute<object>(() =>
            {
                action();
                return null;
            }, maxRetries);
        }

        public T Execute<T>(Func<T> action, int maxRetries = 3)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (maxRetries < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRetries));
            }

            int attempt = 0;

            while (true)
            {
                try
                {
                    attempt++;
                    return action();
                }
                catch (SqlException ex) when (IsRetriable(ex) && attempt < maxRetries)
                {
                    int delayMilliseconds = Math.Min(1000 * attempt, 5000);
                    _logger.Error($"Retriable SQL error detected. Retry attempt {attempt} after {delayMilliseconds} ms.", ex);
                    Thread.Sleep(delayMilliseconds);
                }
            }
        }

        private static bool IsRetriable(SqlException ex)
        {
            return ex.Number == SqlServerErrorNumbers.DeadlockVictim;
        }
    }
}
