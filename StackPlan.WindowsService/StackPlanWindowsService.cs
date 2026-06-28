using System.ServiceProcess;

namespace StackPlan.WindowsService
{
    public sealed class StackPlanWindowsService : ServiceBase
    {
        private StackPlanServiceHost _host;

        public StackPlanWindowsService() {
            ServiceName = "StackPlanWindowsService";
            CanStop = true;
            CanPauseAndContinue = false;
            AutoLog = true;
        }

        protected override void OnStart(string[] args) {
            _host = new StackPlanServiceHost();
            _host.Start();
        }

        protected override void OnStop() {
            _host?.Stop();
            _host = null;
        }
    }
}
