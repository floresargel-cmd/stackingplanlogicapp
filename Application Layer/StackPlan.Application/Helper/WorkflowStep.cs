using System;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Application.Helper
{
    /// <summary>
    /// Represents a single step in a workflow, encapsulating its name, order, and asynchronous action.
    /// </summary>
    public sealed class WorkflowStep
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WorkflowStep"/> class.
        /// </summary>
        /// <param name="name">The name of the workflow step.</param>
        /// <param name="index">The zero-based index indicating the order of the step in the workflow.</param>
        /// <param name="action">
        /// The asynchronous action to execute for this step. 
        /// The action receives a <see cref="CancellationToken"/> to support cancellation.
        /// </param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="action"/> is null.</exception>
        public WorkflowStep(string name, int index, Func<CancellationToken, Task> action) {
            Name = name;
            Index = index;
            Action = action ?? throw new ArgumentNullException(nameof(action));
        }

        /// <summary>
        /// Gets the name of the workflow step.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the zero-based index of the workflow step.
        /// </summary>
        public int Index { get; }

        /// <summary>
        /// Gets the asynchronous action associated with this workflow step.
        /// </summary>
        public Func<CancellationToken, Task> Action { get; }
    }
}
