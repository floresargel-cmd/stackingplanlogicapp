using StackPlan.Application.Abstraction;
using System;

namespace StackPlan.Infrasctructure.Utilities
{
    /// <summary>
    /// Provides the current system date and time.
    /// Implements the <see cref="IClock"/> interface to allow for abstraction of time retrieval,
    /// which is useful for testing and decoupling from direct system calls.
    /// </summary>
    public sealed class SystemClock : IClock
    {
        /// <summary>
        /// Gets the current date with the time component set to 00:00:00.
        /// </summary>
        public DateTime Today => DateTime.Today;

        /// <summary>
        /// Gets the current local date and time.
        /// </summary>
        public DateTime Now => DateTime.Now;
    }
}
