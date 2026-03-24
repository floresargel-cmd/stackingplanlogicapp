using System.Threading.Tasks;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for executing post-load processing logic within the application layer.
    /// Implementations of this interface should encapsulate any operations that need to be performed
    /// after the main data load or processing workflow has completed.
    /// </summary>
    public interface IPostLoadProcessor
    {
        /// <summary>
        /// Executes the post-load processing logic asynchronously.
        /// This method should be implemented to perform any required actions after the primary load process,
        /// such as cleanup, notifications, or additional data transformations.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        Task RunAsync();
    }
}
