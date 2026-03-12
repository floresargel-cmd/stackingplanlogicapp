using System;
using System.IO;
using System.Text;

namespace StackPlan.Common.Infrasctructure.Logging
{
    /// <summary>
    /// Provides file-based logging functionality with thread-safe write operations.
    /// Logs are written to daily rotating text files in a specified directory.
    /// </summary>
    public sealed class FileLogger : ILogger, IDisposable
    {
        /// <summary>
        /// Object used for thread synchronization during log write operations.
        /// </summary>
        private readonly object _lock = new object();

        /// <summary>
        /// Indicates whether only error messages should be logged, ignoring informational messages.
        /// </summary>
        private readonly bool _errorOnly;

        /// <summary>
        /// The directory path where log files will be stored.
        /// </summary>
        private readonly string _dir;

        /// <summary>
        /// Indicates whether the logger has been disposed.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="FileLogger"/> class.
        /// Creates the log directory if it does not exist.
        /// </summary>
        /// <param name="errorOnly">If true, only error messages will be logged; informational messages will be ignored.</param>
        /// <param name="logDirectory">The directory where log files will be stored. Defaults to "Logs" if null or whitespace.</param>
        public FileLogger(bool errorOnly, string logDirectory) {
            _errorOnly = errorOnly;

            _dir = string.IsNullOrWhiteSpace(logDirectory) ? "Logs" : logDirectory;

            if (!Directory.Exists(_dir))
            {
                _ = Directory.CreateDirectory(_dir);
            }
        }

        /// <summary>
        /// Generates the log file path based on the current date.
        /// Log files are named in the format "log_yyyy-MM-dd.txt".
        /// </summary>
        /// <returns>The full path to the current day's log file.</returns>
        private string GetLogFilePath() {
            string date = DateTime.Now.ToString("yyyy-MM-dd");
            return Path.Combine(_dir, $"log_{date}.txt");
        }

        /// <summary>
        /// Logs an informational message to the log file.
        /// This message is ignored if the logger is configured for error-only mode.
        /// </summary>
        /// <param name="message">The informational message to log.</param>
        public void Info(string message) {
            if (_errorOnly)
            {
                return;
            }

            WriteLog("INFO", message);
        }

        /// <summary>
        /// Logs an error message to the log file, optionally including exception details.
        /// </summary>
        /// <param name="message">The error message to log.</param>
        /// <param name="ex">Optional exception to include in the log entry. If provided, exception details will be appended to the message.</param>
        public void Error(string message, Exception ex = null) {
            if (ex != null)
            {
                message = $"{message} | {ex}";
            }

            WriteLog("ERROR", message);
        }

        /// <summary>
        /// Writes a log entry to the file with the specified level and message.
        /// Thread-safe operation using file locking to support concurrent writes.
        /// Log entries are formatted as "yyyy-MM-dd HH:mm:ss.fff [LEVEL] message".
        /// </summary>
        /// <param name="level">The log level (e.g., "INFO", "ERROR").</param>
        /// <param name="message">The message to log.</param>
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
        /// Releases all resources used by the <see cref="FileLogger"/>.
        /// Implements the IDisposable pattern.
        /// </summary>
        public void Dispose() {
            if (_disposed)
            {
                return;
            }

            // nothing to release currently
            _disposed = true;
        }
    }
}
