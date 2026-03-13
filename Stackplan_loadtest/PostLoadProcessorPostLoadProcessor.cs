using StackPlan.Application.Abstraction;
using System;
using System.Threading.Tasks;

namespace StackPlan_LoadTest
{
    /// <summary>
    /// Executes a sequence of post-load processing operations in a specific order.
    /// </summary>
    public sealed class PostLoadProcessor : IPostLoadProcessor
    {
        private readonly Action _process1;
        private readonly Func<Task> _process2;
        private readonly Action _process3;
        private readonly Func<Task> _process4;

        /// <summary>
        /// Initializes a new instance of the <see cref="PostLoadProcessor"/> class.
        /// </summary>
        /// <param name="process1">The first synchronous process to execute.</param>
        /// <param name="process2">The second asynchronous process to execute.</param>
        /// <param name="process3">The third synchronous process to execute.</param>
        /// <param name="process4">The fourth asynchronous process to execute.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the process parameters is null.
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
        /// Runs all configured processes sequentially in the order they were provided.
        /// </summary>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task RunAsync() {
            _process1();
            await _process2();
            _process3();
            await _process4();
        }
    }
}
