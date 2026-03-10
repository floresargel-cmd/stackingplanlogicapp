using System.Threading.Tasks;

namespace StackPlan.Application.Abstraction
{
    public interface IPostLoadProcessor
    {

        Task RunAsync();
    }
}
