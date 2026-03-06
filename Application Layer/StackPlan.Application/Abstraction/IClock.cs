using System;

namespace StackPlan.Application.Abstraction
{
    public interface IClock
    {
        DateTime Today { get; }
        DateTime Now { get; }
    }
}
