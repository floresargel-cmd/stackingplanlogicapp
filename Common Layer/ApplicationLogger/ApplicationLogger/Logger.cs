using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ApplicationLogger
{
    public  class Logger : IDisposable
    {
        private bool Disposed = false;
        private readonly string _logDirectory;
        private readonly string _appName;
        DateTime now;

        public Logger(string logDirectory, string appName)
        {
            if (string.IsNullOrWhiteSpace(logDirectory))
                throw new ArgumentException("logDirectory is required.");

            _logDirectory = logDirectory;
            _appName = appName;

            Directory.CreateDirectory(_logDirectory);
        }

        public void LogInfo(string message)
        {
            now = GetNow();
            string filePath = GetDailyLogFile(now);
            string logLine = $"{now:yyyy-MM-dd HH:mm:ss} : {message}{Environment.NewLine}";


            // Allow multiple writers
            using (var stream = new FileStream(
                filePath,
                FileMode.Append,
                FileAccess.Write,
                FileShare.ReadWrite))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(logLine);
                stream.Write(bytes, 0, bytes.Length);

                stream.Flush();
            }
        }

        public void LogError(Exception message)
        {
            now = GetNow();
            string filePath = GetDailyLogFile(now);
            StringBuilder errorMessage = GetFullExceptionMessage(message);

           

            // Allow multiple writers
            using (var stream = new FileStream(
                filePath,
                FileMode.Append,
                FileAccess.Write,
                FileShare.ReadWrite))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(errorMessage.ToString());
                stream.Write(bytes, 0, bytes.Length);
               
                stream.Flush();
            }
        }

        private  string GetDailyLogFile(DateTime date)
        {
            return Path.Combine(_logDirectory,
                $"{_appName}_{date:yyyy-MM-dd}.log");
        }

        private  string Sanitize(string message)
        {
            if (string.IsNullOrEmpty(message)) return "";
            return message.Replace("\r", " ").Replace("\n", " ");
        }

        private  StringBuilder GetFullExceptionMessage(Exception ex)
        {
            if (ex == null) return new StringBuilder();
            now = GetNow();
            var sb = new System.Text.StringBuilder();

            int level = 0;
            while (ex != null)
            {
                sb.Append($"{now:yyyy-MM-dd HH:mm:ss} : ");
                sb.Append($"Level {level}: {ex.GetType().Name} - {ex.Message}");

                if (!string.IsNullOrEmpty(ex.StackTrace))
                    sb.Append($" | StackTrace: {ex.StackTrace}");

                sb.AppendLine();

                ex = ex.InnerException;
                level++;
            }

            return sb;
        }

        private static DateTime GetNow(bool useUtc = false)
        {
            return useUtc ? DateTime.UtcNow : DateTime.Now;
        }

        ~Logger()
        {
            Dispose(false);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        public void Dispose(bool disposing)
        {
            if (!Disposed)
            {
                if (disposing)
                {
                    //Console.WriteLine("Called From Dispose");
                    //Clear all the managed resources here  
                }
                else
                {
                    //Clear all the unmanaged resources here  
                }
                Disposed = true;
            }
        }
    }
}

