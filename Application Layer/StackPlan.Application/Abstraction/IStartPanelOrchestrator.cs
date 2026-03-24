using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines the contract for orchestrating the creation of a <see cref="StartPanelSnapshot"/>.
    /// Implementations of this interface are responsible for building and returning
    /// a snapshot of the start panel's current state, which may aggregate or compose
    /// data from various sources within the application.
    /// </summary>
    public interface IStartPanelOrchestrator
    {
        /// <summary>
        /// Builds and returns a snapshot representing the current state of the start panel.
        /// </summary>
        /// <returns>
        /// A <see cref="StartPanelSnapshot"/> containing the relevant data for the start panel.
        /// </returns>
        StartPanelSnapshot BuildSnapshot();
    }
}
