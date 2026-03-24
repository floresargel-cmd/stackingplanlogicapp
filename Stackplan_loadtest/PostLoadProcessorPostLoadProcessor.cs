using StackPlan.Application.Abstraction;
using System;
using System.Threading.Tasks;

namespace StackPlan_LoadTest
{
    /// <summary>
    /// Provides a mechanism to execute a sequence of post-load processing actions and asynchronous tasks.
    /// </summary>
    /// <remarks>
    /// The <see cref="PostLoadProcessor"/> class is designed to run a series of four operations in a specific order:
    /// two synchronous <see cref="Action"/> delegates and two asynchronous <see cref="Func{Task}"/> delegates.
    /// This allows for flexible injection of custom logic to be executed after a load operation, such as cleanup,
    /// logging, or additional processing steps.
    /// </remarks>
    public sealed class PostLoadProcessor : IPostLoadProcessor
    {
        private readonly Action _process1;
        private readonly Func<Task> _process2;
        private readonly Action _process3;
        private readonly Func<Task> _process4;

        /// <summary>
        /// Initializes a new instance of the <see cref="PostLoadProcessor"/> class with the specified processing delegates.
        /// </summary>
        /// <param name="process1">The first synchronous action to execute.</param>
        /// <param name="process2">The second asynchronous task to execute.</param>
        /// <param name="process3">The third synchronous action to execute.</param>
        /// <param name="process4">The fourth asynchronous task to execute.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if any of the provided delegates are <c>null</c>.
        /// </exception>
        public PostLoadProcessor(
            Action process1,
            Func<Task> process2,
            Action process3,
            Func<Task> process4) {
            _process1 = process1 ?? throw new ArgumentNullException(nameof(process1));
            _process2 = process2 ?? throw new ArgumentNullException(nameof(process2));
            _process3 = process3 ?? throw new ArgumentNullException(nameof(process3));
            _process4 = process4 ?? throw new ArgumentNullException(nameof(process4));
        }

        /// <summary>
        /// Executes the configured post-load processing steps in order.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        /// <remarks>
        /// The execution order is:
        /// <list type="number">
        /// <item><description>Invoke <c>process1</c> (synchronous).</description></item>
        /// <item><description>Await <c>process2</c> (asynchronous).</description></item>
        /// <item><description>Invoke <c>process3</c> (synchronous).</description></item>
        /// <item><description>Await <c>process4</c> (asynchronous).</description></item>
        /// </list>
        /// </remarks>
        public async Task RunAsync() {
            _process1();
            await _process2();
            _process3();
            await _process4();
        }
    }
}
