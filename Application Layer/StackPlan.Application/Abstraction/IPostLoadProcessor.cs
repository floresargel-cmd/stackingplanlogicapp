using System.Threading.Tasks;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for processors that execute operations after data load completion.
    /// </summary>
    public interface IPostLoadProcessor
    {
        /// <summary>
        /// Executes post-load processing operations asynchronously.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        Task RunAsync();
    }
}
