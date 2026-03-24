using System;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Provides an abstraction for retrieving the current date and time.
    /// This interface is useful for decoupling time-dependent logic from system time,
    /// enabling easier testing and improved maintainability.
    /// </summary>
    public interface IClock
    {
        /// <summary>
        /// Gets the current date with the time component set to midnight (00:00:00).
        /// </summary>
        DateTime Today { get; }

        /// <summary>
        /// Gets the current date and time.
        /// </summary>
        DateTime Now { get; }
    }
}
