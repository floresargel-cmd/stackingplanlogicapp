using System;

namespace StackPlan.Application.Abstraction
{
    public interface IDeadlockRetry
    {
        void Execute(Action action, int maxRetries = 3);
        T Execute<T>(Func<T> action, int maxRetries = 3);
    }
}
