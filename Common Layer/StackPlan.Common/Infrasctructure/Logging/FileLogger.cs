using System;
using System.IO;
using System.Text;

namespace StackPlan.Common.Infrasctructure.Logging
{
    /// <summary>
    /// A thread-safe, file-based implementation of <see cref="ILogger"/> that writes
    /// log entries to daily rotating text files.
    /// </summary>
    /// <remarks>
    /// Log files are created in the configured directory with the naming pattern
    /// <c>log_yyyy-MM-dd.txt</c>. Each entry is timestamped to millisecond precision.
    /// When <c>errorOnly</c> mode is enabled, only error-level messages are written.
    /// This class implements <see cref="IDisposable"/> to support deterministic cleanup.
    /// </remarks>
    public sealed class FileLogger : ILogger, IDisposable
    {
        /// <summary>
        /// Synchronization object used to ensure thread-safe writes to the log file.
        /// </summary>
        private readonly object _lock = new object();

        /// <summary>
        /// When <see langword="true"/>, only error-level messages are written; informational messages are suppressed.
        /// </summary>
        private readonly bool _errorOnly;

        /// <summary>
        /// The directory path where log files are stored.
        /// </summary>
        private readonly string _dir;

        /// <summary>
        /// Indicates whether this instance has already been disposed.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="FileLogger"/> class.
        /// </summary>
        /// <param name="errorOnly">
        /// If <see langword="true"/>, only error-level messages are logged;
        /// informational messages are ignored.
        /// </param>
        /// <param name="logDirectory">
        /// The directory in which log files are created.
        /// If <see langword="null"/> or whitespace, defaults to <c>"Logs"</c>.
        /// </param>
        public FileLogger(bool errorOnly, string logDirectory) {
            _errorOnly = errorOnly;

            _dir = string.IsNullOrWhiteSpace(logDirectory) ? "Logs" : logDirectory;

            if (!Directory.Exists(_dir))
            {
                _ = Directory.CreateDirectory(_dir);
            }
        }

        /// <summary>
        /// Builds the full file path for today's log file.
        /// </summary>
        /// <returns>
        /// The absolute or relative path to the log file named <c>log_yyyy-MM-dd.txt</c>
        /// inside the configured log directory.
        /// </returns>
        private string GetLogFilePath() {
            string date = DateTime.Now.ToString("yyyy-MM-dd");
            return Path.Combine(_dir, $"log_{date}.txt");
        }

        /// <inheritdoc />
        /// <remarks>
        /// This method is a no-op when the logger is configured in error-only mode.
        /// </remarks>
        public void Info(string message, bool needToLog = false) {
            if (_errorOnly && !needToLog)
            {
                return;
            }

            WriteLog("INFO", message);
        }

        /// <inheritdoc />
        public void Warn(string message) {


            WriteLog("WARNING", message);
        }

        /// <inheritdoc />
        /// <remarks>
        /// When an <see cref="Exception"/> is provided, its full details (including stack trace)
        /// are appended to the log message separated by a pipe character.
        /// </remarks>
        public void Error(string message, Exception ex = null) {
            if (ex != null)
            {
                message = $"{message} | {ex}";
            }

            WriteLog("ERROR", message);
        }

        /// <summary>
        /// Writes a single formatted log line to the current day's log file.
        /// </summary>
        /// <param name="level">The severity level label (e.g., <c>INFO</c>, <c>WARNING</c>, <c>ERROR</c>).</param>
        /// <param name="message">The message content to write.</param>
        /// <remarks>
        /// The method is thread-safe; concurrent callers are serialized via a lock.
        /// The file is opened in append mode with <see cref="FileShare.ReadWrite"/> so
        /// external tools can read the log while it is being written.
        /// </remarks>
        private void WriteLog(string level, string message) {
            string logLine =
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}";

            string path = GetLogFilePath();

            lock (_lock)
            {
                using (FileStream fs = new FileStream(
                    path,
                    FileMode.Append,
                    FileAccess.Write,
                    FileShare.ReadWrite))
                {
                    using (StreamWriter writer = new StreamWriter(fs, Encoding.UTF8))
                    {
                        writer.WriteLine(logLine);
                    }
                }
            }
        }

        /// <summary>
        /// Releases resources used by this <see cref="FileLogger"/> instance.
        /// </summary>
        /// <remarks>
        /// Subsequent calls after the first invocation are ignored.
        /// </remarks>
        public void Dispose() {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
        }
    }
}
