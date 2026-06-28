using System.ServiceProcess;

namespace StackPlan.WindowsService
{
    internal static class Program
    {
        private static void Main() {
            ServiceBase.Run(new StackPlanWindowsService());
        }
    }
}
