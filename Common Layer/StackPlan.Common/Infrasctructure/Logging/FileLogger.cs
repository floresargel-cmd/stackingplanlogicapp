using System;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Net.Mail;
using System.Text;

namespace StackPlan.Common.Infrasctructure.Logging
{
    public sealed class FileLogger : ILogger, IDisposable
    {
        private readonly object _lock = new object();

        private readonly bool _errorOnly;
        private readonly string _logDirectory;

        private readonly bool _emailNotificationEnabled;
        private readonly string _smtpHost;
        private readonly int _smtpPort;
        private readonly bool _smtpEnableSsl;
        private readonly string _smtpFrom;
        private readonly string _smtpTo;
        private readonly string _smtpSubjectPrefix;

        private bool _disposed;

        public FileLogger(bool errorOnly, string logDirectory = null) {
            _errorOnly = errorOnly;
            _logDirectory = ResolveLogDirectory(logDirectory);

            EnsureDirectoryExists(_logDirectory);

            _emailNotificationEnabled = GetBoolAppSetting("EnableErrorEmailNotification", false);
            _smtpHost = GetAppSetting("SmtpHost");
            _smtpPort = GetIntAppSetting("SmtpPort", 25);
            _smtpEnableSsl = GetBoolAppSetting("SmtpEnableSsl", false);
            _smtpFrom = GetAppSetting("SmtpFrom");
            _smtpTo = GetAppSetting("SmtpTo");
            _smtpSubjectPrefix = GetAppSetting("SmtpSubjectPrefix") ?? "[StackPlan Error]";
        }

        public void Info(string message, bool needToLog = false) {
            ThrowIfDisposed();

            if (_errorOnly && !needToLog)
            {
                return;
            }

            WriteLog("INFO", message);
        }

        public void Warn(string message, Exception ex = null) {
            ThrowIfDisposed();
            string fullMessage = BuildErrorMessage(message, ex);
            WriteLog("WARNING", fullMessage);
        }

        public void Error(string message, Exception ex = null) {
            ThrowIfDisposed();

            string fullMessage = BuildErrorMessage(message, ex);

            WriteLog("ERROR", fullMessage);
            TrySendErrorEmail(fullMessage);
        }

        public void Dispose() {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
        }

        private void WriteLog(string level, string message) {
            string logLine = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}";
            string path = GetLogFilePath();

            try
            {
                lock (_lock)
                {
                    using (FileStream fs = new FileStream(
                        path,
                        FileMode.Append,
                        FileAccess.Write,
                        FileShare.ReadWrite))
                    using (StreamWriter writer = new StreamWriter(fs, Encoding.UTF8))
                    {
                        writer.WriteLine(logLine);
                    }
                }
            }
            catch
            {
            }
        }

        private void TrySendErrorEmail(string errorMessage) {
            if (!_emailNotificationEnabled)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_smtpHost) ||
                string.IsNullOrWhiteSpace(_smtpFrom) ||
                string.IsNullOrWhiteSpace(_smtpTo))
            {
                WriteLog("WARNING", "Error email notification is enabled but SMTP settings are incomplete.");
                return;
            }

            try
            {
                using (MailMessage mail = new MailMessage())
                {
                    mail.From = new MailAddress(_smtpFrom);
                    AddRecipients(mail, _smtpTo);
                    mail.Subject = $"{_smtpSubjectPrefix} {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
                    mail.Body = BuildEmailBody(errorMessage);
                    mail.IsBodyHtml = false;

                    using (SmtpClient client = new SmtpClient(_smtpHost, _smtpPort))
                    {
                        client.EnableSsl = _smtpEnableSsl;

                        client.UseDefaultCredentials = false;
                        client.Credentials = null;
                        client.DeliveryMethod = SmtpDeliveryMethod.Network;

                        client.Send(mail);
                    }
                }
            }
            catch (Exception ex)
            {
                WriteLog("WARNING", $"Failed to send error notification email. {ex}");
            }
        }

        private static void AddRecipients(MailMessage mail, string recipients) {
            string[] addresses = recipients.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string address in addresses)
            {
                string trimmed = address.Trim();
                if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    mail.To.Add(trimmed);
                }
            }
        }

        private string GetLogFilePath() {
            string date = DateTime.Now.ToString("yyyy-MM-dd");
            return Path.Combine(_logDirectory, $"log_{date}.txt");
        }

        private static string ResolveLogDirectory(string logDirectory) {
            if (!string.IsNullOrWhiteSpace(logDirectory))
            {
                return logDirectory;
            }

            string configValue = GetAppSetting("LogDirectory");
            return string.IsNullOrWhiteSpace(configValue) ? "Logs" : configValue;
        }

        private static void EnsureDirectoryExists(string path) {
            if (!Directory.Exists(path))
            {
                _ = Directory.CreateDirectory(path);
            }
        }

        private static string BuildErrorMessage(string message, Exception ex) {
            if (ex == null)
            {
                return message;
            }

            StringBuilder sb = new StringBuilder();
            _ = sb.AppendLine(message);
            _ = sb.AppendLine("Exception:");
            _ = sb.AppendLine(ex.ToString());
            return sb.ToString();
        }

        private static string BuildEmailBody(string errorMessage) {
            StringBuilder sb = new StringBuilder();

            _ = sb.AppendLine("StackPlan application error detected.");
            _ = sb.AppendLine();
            _ = sb.AppendLine($"Machine Name : {Environment.MachineName}");
            _ = sb.AppendLine($"User Name    : {Environment.UserName}");
            _ = sb.AppendLine($"Timestamp    : {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
            _ = sb.AppendLine();
            _ = sb.AppendLine("Error Details:");
            _ = sb.AppendLine(errorMessage);

            return sb.ToString();
        }

        private static string GetAppSetting(string key) {
            try
            {
                return ConfigurationManager.AppSettings[key];
            }
            catch
            {
                return null;
            }
        }

        private static int GetIntAppSetting(string key, int defaultValue) {
            string value = GetAppSetting(key);

            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : defaultValue;
        }

        private static bool GetBoolAppSetting(string key, bool defaultValue) {
            string value = GetAppSetting(key);

            return bool.TryParse(value, out bool result) ? result : defaultValue;
        }

        private void ThrowIfDisposed() {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(FileLogger));
            }
        }
    }
}