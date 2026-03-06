using StackPlan.Infrasctructure.Configuration;
using StackPlan.Infrasctructure.Logging;

namespace StackPlan.Common.Infrasctructure.Logging
{
    public static class LoggerFactory
    {
        public static ILogger Create()
        {
            bool errorOnly = AppDbSettings.GetBool("toLogErrorOnly", defaultValue: false);
            string dir = AppDbSettings.GetString("LogDirectory", "Logs");
            return new FileLogger(errorOnly, dir);
        }
    }
}
