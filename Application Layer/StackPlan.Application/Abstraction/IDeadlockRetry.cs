using System;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for executing actions or functions with automatic retry logic
    /// in the event of a database deadlock or similar transient failure.
    /// </summary>
    public interface IDeadlockRetry
    {
        /// <summary>
        /// Executes the specified <paramref name="action"/> with retry logic.
        /// If a deadlock or transient failure occurs, the action is retried up to <paramref name="maxRetries"/> times.
        /// </summary>
        /// <param name="action">The action to execute.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Default is 3.</param>
        void Execute(Action action, int maxRetries = 3);
    }
}
