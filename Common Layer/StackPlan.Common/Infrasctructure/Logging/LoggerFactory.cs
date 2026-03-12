using StackPlan.Common.Infrasctructure.Configuration;

namespace StackPlan.Common.Infrasctructure.Logging
{
    /// <summary>
    /// Factory class for creating logger instances with configuration from application settings.
    /// </summary>
    public static class LoggerFactory
    {
        /// <summary>
        /// Creates and configures a new file logger instance.
        /// </summary>
        /// <returns>
        /// An <see cref="ILogger"/> implementation configured with settings from the application database.
        /// </returns>
        /// <remarks>
        /// This method retrieves the following configuration settings:
        /// <list type="bullet">
        /// <item><description><c>toLogErrorOnly</c>: Determines if only errors should be logged (default: false)</description></item>
        /// <item><description><c>LogDirectory</c>: The directory path where log files will be stored (default: "Logs")</description></item>
        /// </list>
        /// </remarks>
        public static ILogger Create() {
            bool errorOnly = AppDbSettings.GetBool("toLogErrorOnly", defaultValue: false);
            string dir = AppDbSettings.GetString("LogDirectory", "Logs");
            return new FileLogger(errorOnly, dir);
        }
    }
}
