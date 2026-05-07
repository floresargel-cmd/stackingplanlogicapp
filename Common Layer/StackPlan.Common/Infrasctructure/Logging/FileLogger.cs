using System;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Net.Mail;
using System.Text;

namespace StackPlan.Common.Infrasctructure.Logging
{
    /// <summary>
    /// Provides file-based logging functionality with optional error-only logging and email notifications.
    /// </summary>
    /// <remarks>
    /// The <see cref="FileLogger"/> class writes log entries to daily log files in a specified directory.
    /// It supports logging informational, warning, and error messages. When configured, it can send error
    /// notifications via email using SMTP settings from application configuration.
    /// </remarks>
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
        private static DateTime _lastEmailSentTime = DateTime.MinValue;
        private readonly int _emailIntervalMinutes;

        /// <summary>
        /// Initializes a new instance of the <see cref="FileLogger"/> class.
        /// </summary>
        /// <param name="errorOnly">If true, only error and warning messages are logged unless explicitly overridden.</param>
        /// <param name="logDirectory">Optional. The directory where log files will be stored. If null, uses configuration or defaults to "Logs".</param>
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
            _emailIntervalMinutes = GetIntAppSetting("ErrorEmailIntervalMinutes", 30);
        }

        /// <summary>
        /// Logs an informational message.
        /// </summary>
        /// <param name="message">The message to log.</param>
        /// <param name="needToLog">If true, logs the message even if error-only mode is enabled.</param>
        public void Info(string message, bool needToLog = false) {
            ThrowIfDisposed();

            if (_errorOnly && !needToLog)
            {
                return;
            }

            WriteLog("INFO", message);
        }

        /// <summary>
        /// Logs a warning message, optionally including exception details.
        /// </summary>
        /// <param name="message">The warning message.</param>
        /// <param name="ex">Optional. The exception to include in the log.</param>
        public void Warn(string message, Exception ex = null) {
            ThrowIfDisposed();
            string fullMessage = BuildErrorMessage(message, ex);
            WriteLog("WARNING", fullMessage);
        }

        /// <summary>
        /// Logs an error message, optionally including exception details, and sends an email notification if enabled.
        /// </summary>
        /// <param name="message">The error message.</param>
        /// <param name="ex">Optional. The exception to include in the log and email.</param>
        public void Error(string message, Exception ex = null) {
            ThrowIfDisposed();

            string fullMessage = BuildErrorMessage(message, ex);

            WriteLog("ERROR", fullMessage);
            TrySendErrorEmail(fullMessage);
        }

        /// <summary>
        /// Releases resources used by the <see cref="FileLogger"/>.
        /// </summary>
        public void Dispose() {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
        }

        /// <summary>
        /// Writes a log entry to the log file with the specified level and message.
        /// </summary>
        /// <param name="level">The log level (e.g., INFO, WARNING, ERROR).</param>
        /// <param name="message">The message to log.</param>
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
                // Suppress all exceptions to avoid breaking application flow during logging.
            }
        }

        /// <summary>
        /// Attempts to send an error notification email if email notifications are enabled and SMTP settings are valid.
        /// </summary>
        /// <param name="errorMessage">The error message to include in the email body.</param>
        private void TrySendErrorEmail(string errorMessage) {
            if (!_emailNotificationEnabled)
            {
                return;
            }

            // Prevent spam emails within configured interval
            TimeSpan elapsed = DateTime.Now - _lastEmailSentTime;

            if (elapsed.TotalMinutes < _emailIntervalMinutes)
            {
                WriteLog(
                    "INFO",
                    $"Skipped sending error email. Interval not yet reached. " +
                    $"Elapsed: {elapsed.TotalMinutes:F1} minutes / Configured: {_emailIntervalMinutes} minutes.");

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

                // Update last sent timestamp only after successful send
                _lastEmailSentTime = DateTime.Now;

                WriteLog("INFO",
                    $"Error email sent successfully. Next email allowed after {_emailIntervalMinutes} minutes.");
            }
            catch (Exception ex)
            {
                WriteLog("WARNING", $"Failed to send error notification email. {ex}");
            }
        }

        /// <summary>
        /// Adds recipient email addresses to the <see cref="MailMessage"/> from a delimited string.
        /// </summary>
        /// <param name="mail">The mail message to add recipients to.</param>
        /// <param name="recipients">A string containing one or more email addresses separated by ';' or ','.</param>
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

        /// <summary>
        /// Gets the full path to the current day's log file.
        /// </summary>
        /// <returns>The log file path.</returns>
        private string GetLogFilePath() {
            string date = DateTime.Now.ToString("yyyy-MM-dd");
            return Path.Combine(_logDirectory, $"log_{date}.txt");
        }

        /// <summary>
        /// Resolves the log directory from the provided parameter, configuration, or defaults to "Logs".
        /// </summary>
        /// <param name="logDirectory">The log directory parameter.</param>
        /// <returns>The resolved log directory path.</returns>
        private static string ResolveLogDirectory(string logDirectory) {
            if (!string.IsNullOrWhiteSpace(logDirectory))
            {
                return logDirectory;
            }

            string configValue = GetAppSetting("LogDirectory");
            return string.IsNullOrWhiteSpace(configValue) ? "Logs" : configValue;
        }

        /// <summary>
        /// Ensures that the specified directory exists, creating it if necessary.
        /// </summary>
        /// <param name="path">The directory path.</param>
        private static void EnsureDirectoryExists(string path) {
            if (!Directory.Exists(path))
            {
                _ = Directory.CreateDirectory(path);
            }
        }

        /// <summary>
        /// Builds a detailed error message including exception information if provided.
        /// </summary>
        /// <param name="message">The base error message.</param>
        /// <param name="ex">Optional. The exception to include.</param>
        /// <returns>The formatted error message.</returns>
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

        /// <summary>
        /// Builds the body of the error notification email.
        /// </summary>
        /// <param name="errorMessage">The error message to include.</param>
        /// <returns>The formatted email body.</returns>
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

        /// <summary>
        /// Retrieves an application setting value by key.
        /// </summary>
        /// <param name="key">The configuration key.</param>
        /// <returns>The setting value, or null if not found.</returns>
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

        /// <summary>
        /// Retrieves an integer application setting value by key, or returns a default value if not found or invalid.
        /// </summary>
        /// <param name="key">The configuration key.</param>
        /// <param name="defaultValue">The default value to return if the setting is not found or invalid.</param>
        /// <returns>The integer setting value.</returns>
        private static int GetIntAppSetting(string key, int defaultValue) {
            string value = GetAppSetting(key);

            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : defaultValue;
        }

        /// <summary>
        /// Retrieves a boolean application setting value by key, or returns a default value if not found or invalid.
        /// </summary>
        /// <param name="key">The configuration key.</param>
        /// <param name="defaultValue">The default value to return if the setting is not found or invalid.</param>
        /// <returns>The boolean setting value.</returns>
        private static bool GetBoolAppSetting(string key, bool defaultValue) {
            string value = GetAppSetting(key);

            return bool.TryParse(value, out bool result) ? result : defaultValue;
        }

        /// <summary>
        /// Throws an <see cref="ObjectDisposedException"/> if the logger has been disposed.
        /// </summary>
        private void ThrowIfDisposed() {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(FileLogger));
            }
        }
    }
}