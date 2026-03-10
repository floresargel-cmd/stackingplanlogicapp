using StackPlan.Application.Abstraction;
using System;
using System.Threading.Tasks;

namespace Stackplan_loadtest
{
    /// <summary>
    /// Processes a series of post-load operations in a sequential manner.
    /// This sealed class orchestrates the execution of four distinct processes,
    /// with support for both synchronous and asynchronous operations.
    /// </summary>
    public sealed class PostLoadProcessor : IPostLoadProcessor
    {
        private readonly Action _process1;
        private readonly Func<Task> _process2;
        private readonly Action _process3;
        private readonly Action _process4;

        /// <summary>
        /// Initializes a new instance of the <see cref="PostLoadProcessor"/> class.
        /// </summary>
        /// <param name="process1">The first synchronous process to execute.</param>
        /// <param name="process2">The second asynchronous process to execute.</param>
        /// <param name="process3">The third synchronous process to execute.</param>
        /// <param name="process4">The fourth synchronous process to execute.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the parameters (process1, process2, process3, or process4) is null.
        /// </exception>
        public PostLoadProcessor(
            Action process1,
            Func<Task> process2,
            Action process3,
            Action process4) {
            _process1 = process1 ?? throw new ArgumentNullException(nameof(process1));
            _process2 = process2 ?? throw new ArgumentNullException(nameof(process2));
            _process3 = process3 ?? throw new ArgumentNullException(nameof(process3));
            _process4 = process4 ?? throw new ArgumentNullException(nameof(process4));
        }



        /// <summary>
        /// Executes all post-load processes in sequential order.
        /// The processes are executed in the following sequence:
        /// 1. process1 (synchronous)
        /// 2. process2 (asynchronous - awaited)
        /// 3. process3 (synchronous)
        /// 4. process4 (synchronous)
        /// </summary>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task RunAsync() {
            _process1();
            await _process2();
            _process3();
            _process4();
        }
    }
}
