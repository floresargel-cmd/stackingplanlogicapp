using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    public interface IStartPanelOrchestrator
    {
        StartPanelSnapshot BuildSnapshot();
    }
}
