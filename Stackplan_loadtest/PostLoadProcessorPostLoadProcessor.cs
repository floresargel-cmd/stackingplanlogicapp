using StackPlan.Application.Abstraction;
using System;
using System.Threading.Tasks;

namespace StackPlan_LoadTest
{
    /// <summary>
    /// Executes a sequence of post-load processing operations in a defined order.
    /// </summary>
    /// <remarks>
    /// This processor orchestrates four distinct processing steps, executing them sequentially.
    /// Synchronous and asynchronous operations are properly awaited to ensure correct execution order.
    /// </remarks>
    public sealed class PostLoadProcessor : IPostLoadProcessor
    {
        private readonly Action _process1;
        private readonly Func<Task> _process2;
        private readonly Action _process3;
        private readonly Func<Task> _process4;

        /// <summary>
        /// Initializes a new instance of the <see cref="PostLoadProcessor"/> class.
        /// </summary>
        /// <param name="process1">The first synchronous processing operation to execute.</param>
        /// <param name="process2">The second asynchronous processing operation to execute.</param>
        /// <param name="process3">The third synchronous processing operation to execute.</param>
        /// <param name="process4">The fourth asynchronous processing operation to execute.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the parameters is <c>null</c>.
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
        /// Executes all configured post-load processing operations sequentially.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        /// <remarks>
        /// The processing steps are executed in the following order:
        /// <list type="number">
        /// <item><description>First synchronous process</description></item>
        /// <item><description>Second asynchronous process (awaited)</description></item>
        /// <item><description>Third synchronous process</description></item>
        /// <item><description>Fourth asynchronous process (awaited)</description></item>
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
