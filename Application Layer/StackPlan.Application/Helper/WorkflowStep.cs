using System;
using System.Threading;
using System.Threading.Tasks;

namespace StackPlan.Application.Helper
{
    public sealed class WorkflowStep
    {
        public WorkflowStep(string name, int index, Func<CancellationToken, Task> action) {
            Name = name;
            Index = index;
            Action = action ?? throw new ArgumentNullException(nameof(action));
        }

        public string Name { get; }
        public int Index { get; }
        public Func<CancellationToken, Task> Action { get; }
    }
}
