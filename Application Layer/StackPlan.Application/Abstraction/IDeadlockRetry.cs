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

        /// <summary>
        /// Executes the specified <paramref name="action"/> function with retry logic and returns its result.
        /// If a deadlock or transient failure occurs, the function is retried up to <paramref name="maxRetries"/> times.
        /// </summary>
        /// <typeparam name="T">The return type of the function.</typeparam>
        /// <param name="action">The function to execute.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Default is 3.</param>
        /// <returns>The result of the executed function.</returns>
        T Execute<T>(Func<T> action, int maxRetries = 3);
    }
}
