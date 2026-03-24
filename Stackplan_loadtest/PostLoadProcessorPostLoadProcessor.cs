using StackPlan.Application.Abstraction;
using System;
using System.Threading.Tasks;

namespace StackPlan_LoadTest
{
    public sealed class PostLoadProcessor : IPostLoadProcessor
    {
        private readonly Action _process1;
        private readonly Func<Task> _process2;
        private readonly Action _process3;
        private readonly Func<Task> _process4;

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



        public async Task RunAsync() {
            _process1();
            await _process2();
            _process3();
            await _process4();
        }
    }
}
