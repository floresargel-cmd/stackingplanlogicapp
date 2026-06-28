using System.ComponentModel;
using System.Configuration.Install;
using System.ServiceProcess;

namespace StackPlan.WindowsService
{
    [RunInstaller(true)]
    public sealed class ProjectInstaller : Installer
    {
        private readonly ServiceProcessInstaller _processInstaller;
        private readonly ServiceInstaller _serviceInstaller;

        public ProjectInstaller() {
            _processInstaller = new ServiceProcessInstaller
            {
                Account = ServiceAccount.LocalSystem
            };

            _serviceInstaller = new ServiceInstaller
            {
                ServiceName = "StackPlanWindowsService",
                DisplayName = "StackPlan Windows Service",
                Description = "Runs the StackPlan automated data processing workflow on a configured schedule.",
                StartType = ServiceStartMode.Automatic
            };

            Installers.Add(_processInstaller);
            Installers.Add(_serviceInstaller);
        }
    }
}
