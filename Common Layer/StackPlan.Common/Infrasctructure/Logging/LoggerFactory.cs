using StackPlan.Common.Infrasctructure.Configuration;

namespace StackPlan.Common.Infrasctructure.Logging
{
    /// <summary>
    /// Provides a factory for creating <see cref="ILogger"/> instances.
    /// </summary>
    public static class LoggerFactory
    {
        /// <summary>
        /// Creates a new <see cref="ILogger"/> instance based on application settings.
        /// </summary>
        /// <remarks>
        /// The logger configuration is determined by the following settings:
        /// <list type="bullet">
        /// <item>
        /// <description>
        /// <c>toLogErrorOnly</c>: If set to <c>true</c>, only error logs will be recorded. Defaults to <c>false</c>.
        /// </description>
        /// </item>
        /// <item>
        /// <description>
        /// <c>LogDirectory</c>: Specifies the directory where log files are stored. Defaults to <c>"Logs"</c>.
        /// </description>
        /// </item>
        /// </list>
        /// </remarks>
        /// <returns>
        /// An <see cref="ILogger"/> implementation configured according to application settings.
        /// </returns>
        public static ILogger Create() {
            bool errorOnly = AppDbSettings.GetBool("toLogErrorOnly", defaultValue: false);
            string dir = AppDbSettings.GetString("LogDirectory", "Logs");
            return new FileLogger(errorOnly, dir);
        }
    }
}
