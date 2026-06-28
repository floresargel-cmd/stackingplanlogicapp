using StackPlan.Common.Infrasctructure.Configuration;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan_LoadTest;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StackPlan.WindowsService
{
    internal sealed class StackPlanServiceHost : IDisposable
    {
        private readonly ManualResetEventSlim _started = new ManualResetEventSlim(false);
        private readonly object _syncRoot = new object();

        private Thread _thread;
        private ServiceApplicationContext _context;
        private Exception _startupException;
        private bool _disposed;

        public void Start() {
            ThrowIfDisposed();

            _thread = new Thread(RunMessageLoop)
            {
                IsBackground = true,
                Name = "StackPlan service workflow host"
            };

            _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();

            if (!_started.Wait(TimeSpan.FromSeconds(60)))
            {
                throw new TimeoutException("Timed out while starting the StackPlan service workflow host.");
            }

            if (_startupException != null)
            {
                throw new InvalidOperationException("The StackPlan service workflow host failed to start.", _startupException);
            }
        }

        public void Stop() {
            lock (_syncRoot)
            {
                if (_context != null)
                {
                    _context.RequestStop();
                }
            }

            if (_thread != null && _thread.IsAlive)
            {
                _thread.Join(TimeSpan.FromSeconds(30));
            }
        }

        public void Dispose() {
            if (_disposed)
            {
                return;
            }

            Stop();
            _started.Dispose();
            _disposed = true;
        }

        private void RunMessageLoop() {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                ServiceApplicationContext context = new ServiceApplicationContext(_started);

                lock (_syncRoot)
                {
                    _context = context;
                }

                Application.Run(context);
            }
            catch (Exception ex)
            {
                _startupException = ex;
                _started.Set();
            }
        }

        private void ThrowIfDisposed() {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(StackPlanServiceHost));
            }
        }

        private sealed class ServiceApplicationContext : ApplicationContext
        {
            private readonly ManualResetEventSlim _started;
            private readonly ILogger _logger;

            private Form1 _form;
            private System.Windows.Forms.Timer _timer;
            private CancellationTokenSource _runCts;
            private bool _isRunning;

            public ServiceApplicationContext(ManualResetEventSlim started) {
                _started = started ?? throw new ArgumentNullException(nameof(started));
                _logger = LoggerFactory.Create();

                _form = new Form1();
                _form.ShowInTaskbar = false;
                _ = _form.Handle;

                _form.BeginInvoke(new Action(async () => await InitializeAsync()));
            }

            public void RequestStop() {
                if (_form == null || _form.IsDisposed)
                {
                    ExitThread();
                    return;
                }

                _form.BeginInvoke(new Action(() =>
                {
                    _timer?.Stop();
                    _runCts?.Cancel();
                    _form.StopServiceWorkflow();
                    _form.Close();
                    ExitThread();
                }));
            }

            protected override void Dispose(bool disposing) {
                if (disposing)
                {
                    _timer?.Dispose();
                    _runCts?.Dispose();
                    _form?.Dispose();
                }

                base.Dispose(disposing);
            }

            private async Task InitializeAsync() {
                try
                {
                    _logger.Info("StackPlan Windows Service host starting.", true);

                    await _form.InitializeApplicationAsync(
                        startAutoRunTimer: false,
                        showStartupErrors: false);

                    ConfigureTimer();
                    _started.Set();

                    await RunWorkflowAsync();
                }
                catch (Exception ex)
                {
                    _logger.Error("StackPlan Windows Service host failed to initialize.", ex);
                    _started.Set();
                    ExitThread();
                }
            }

            private void ConfigureTimer() {
                int intervalMinutes = Math.Max(1, AppDbSettings.GetInt("AutoRunIntervalMinutes", 1));

                _timer = new System.Windows.Forms.Timer
                {
                    Interval = intervalMinutes * 60 * 1000
                };

                _timer.Tick += async (sender, args) => await RunWorkflowAsync();

                if (AppDbSettings.GetBool("EnableAutoRunTimer", true))
                {
                    _timer.Start();
                    _logger.Info($"StackPlan Windows Service timer started. Interval: {intervalMinutes} minute(s).", true);
                }
                else
                {
                    _logger.Info("StackPlan Windows Service timer is disabled by configuration.", true);
                }
            }

            private async Task RunWorkflowAsync() {
                if (_isRunning)
                {
                    _logger.Info("StackPlan Windows Service workflow skipped because a previous run is still active.", true);
                    return;
                }

                try
                {
                    _isRunning = true;

                    _runCts?.Cancel();
                    _runCts?.Dispose();
                    _runCts = new CancellationTokenSource();

                    _logger.Info("StackPlan Windows Service workflow starting.", true);
                    await _form.RunAutoWorkflowAsync(_runCts.Token);
                    _logger.Info("StackPlan Windows Service workflow completed.", true);
                }
                catch (OperationCanceledException)
                {
                    _logger.Info("StackPlan Windows Service workflow was cancelled.", true);
                }
                catch (Exception ex)
                {
                    _logger.Error("StackPlan Windows Service workflow failed.", ex);
                }
                finally
                {
                    _isRunning = false;
                }
            }
        }
    }
}
