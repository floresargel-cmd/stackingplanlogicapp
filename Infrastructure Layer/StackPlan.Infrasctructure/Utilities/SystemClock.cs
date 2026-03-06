using StackPlan.Application.Abstraction;
using System;

namespace StackPlan.Infrasctructure.Utilities
{
    public sealed class SystemClock : IClock
    {
        public DateTime Today => DateTime.Today;
        public DateTime Now => DateTime.Now;
    }
}
