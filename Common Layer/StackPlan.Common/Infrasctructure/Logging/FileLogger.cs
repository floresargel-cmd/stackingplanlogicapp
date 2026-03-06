using System;
using System.IO;
using System.Text;

namespace StackPlan.Infrasctructure.Logging
{
    public sealed class FileLogger : ILogger, IDisposable
    {
        private readonly object _lock = new object();
        private readonly bool _errorOnly;
        private readonly string _dir;
        private bool _disposed;

        public FileLogger(bool errorOnly, string logDirectory)
        {
            _errorOnly = errorOnly;

            _dir = string.IsNullOrWhiteSpace(logDirectory) ? "Logs" : logDirectory;

            if (!Directory.Exists(_dir))
            {
                _ = Directory.CreateDirectory(_dir);
            }
        }

        private string GetLogFilePath()
        {
            string date = DateTime.Now.ToString("yyyy-MM-dd");
            return Path.Combine(_dir, $"log_{date}.txt");
        }

        public void Info(string message)
        {
            if (_errorOnly)
            {
                return;
            }

            WriteLog("INFO", message);
        }

        public void Error(string message, Exception ex = null)
        {
            if (ex != null)
            {
                message = $"{message} | {ex}";
            }

            WriteLog("ERROR", message);
        }

        private void WriteLog(string level, string message)
        {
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

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            // nothing to release currently
            _disposed = true;
        }
    }
}
