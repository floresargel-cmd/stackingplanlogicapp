using StackPlan.Application.Abstraction;
using StackPlan.Application.Helper;
using StackPlan.Application.Models;
using StackPlan.Application.Services;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Configuration;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Utilities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using SysTimer = System.Windows.Forms;


namespace StackPlan_LoadTest
{
    public partial class Form1 : Form
    {
        #region variables
        private SysTimer.Timer _autoRunTimer;
        private AppDbSettings _settings;
        private FileLogger _logger;
        private DatabaseValidationService _validationService;
        private IDataLoadOrchestrator _dataLoadOrchestrator;
        private IProductionSyncService _productionSyncService;
        private IProductionOrderService _productionOrderService;
        private IProfileCodeSyncService _profileCodeSyncService;
        private ILinkedServerLengthSyncService _linkedServerLengthSyncService;
        private IGridDataLoaderService _gridDataLoaderService;
        private CancellationTokenSource _gridLoadCancellationTokenSource;
        private IGridUtilityService _gridUtilityService;
        private ICompletedJobSyncService _completedJobSyncService;
        private IGridStyleService _gridStyleService;
        private IEpicsProductionUpsertService _epicsProductionUpsertService;
        private ISawJobStatusService _sawJobStatusService;
        private IWorkOrderLookupService _workOrderLookupService;
        private IStackPlanLookupService _stackPlanLookupService;
        private IStartPanelOrchestrator _startPanelOrchestrator;
        private IBasketLookupService _basketLookupService;
        private IProductionOrderAdjustmentService _productionOrderAdjustmentService;
        private bool _isAutoRunInProgress;
        private CancellationTokenSource _autoRunCts;
        private ISawJobLookupService _sawJobLookupService;
        private IPressWorkorderSyncService _pressWorkOrderSyncService;
        private IBasketStatusService _basketStatusService;
        private IUserUpdateService _userUpdateService;
        private IExtrusionLookupService _extrusionLookupService;
        private IProfileCodeUpdateService _profileCodeUpdateService;
        private IProductionMaintenanceService _productionMaintenanceService;
        private IStatusUpdateService _statusUpdateService;
        private ILayerLookupService _layerLookupService;
        private ILayerSummarySyncService _layerSummarySyncService;
        private ILengthUpdateService _lengthUpdateService;
        #endregion

        private Task RunOnUiThreadAsync(Action action) {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (IsDisposed || Disposing)
            {
                return Task.CompletedTask;
            }

            if (!InvokeRequired)
            {
                action();
                return Task.CompletedTask;
            }

            TaskCompletionSource<bool> tcs = new();

            _ = BeginInvoke(new Action(() =>
            {
                try
                {
                    if (!IsDisposed && !Disposing)
                    {
                        action();
                    }

                    tcs.SetResult(true);
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            }));

            return tcs.Task;
        }

        private Task RunMasterLoadAsync() {
            _ = RunBtnLoadDataAsync();
            return Task.CompletedTask;
        }


        private Task SetWorkflowStatusAsync(string status, int min, int max, int value) {
            return RunOnUiThreadAsync(() =>
            {
                label50.Text = status;
                progressBar1.Minimum = min;
                progressBar1.Maximum = max;
                progressBar1.Value = value;
                progressBar1.ForeColor = Color.Pink;
            });
        }

        private async Task RunAutoWorkflowAsync(CancellationToken cancellationToken = default) {
            _logger.Info("****************************** Starting auto-run workflow ******************************");
            if (_isAutoRunInProgress)
            {
                _logger.Info("Auto-run skipped because a run is already in progress.");
                return;
            }

            try
            {
                _isAutoRunInProgress = true;

                if (!await AreAllDatabasesAvailableAsync())
                {
                    await SetWorkflowStatusAsync("Database available.", 0, 34, 0);
                    return;
                }

                await RunOnUiThreadAsync(async () =>
                {
                    await SetWorkflowStatusAsync("Database available.", 0, 34, 0);
                });

                await ExecuteUiStepAsync(RunMasterLoadAsync, 0, cancellationToken);

                List<Func<Task>> steps =
                [
                    () => ExecuteUiStepAsync(RunLoadButton17Async, 1, cancellationToken),
                    () => ExecuteUiStepAsync(BtnStartP2Async, 2, cancellationToken),
                    () => ExecuteUiStepAsync(Button18Async, 3, cancellationToken),
                    () => ExecuteUiStepAsync(Button40Async, 4, cancellationToken),
                    () => ExecuteUiStepAsync(Button6Async, 5, cancellationToken),
                    () => ExecuteUiStepAsync(Button7Async, 6, cancellationToken),
                    () => ExecuteUiStepAsync(Button8Async, 7, cancellationToken),
                    () => ExecuteUiStepAsync(Button9Async, 8, cancellationToken),
                    () => ExecuteUiStepAsync(Button10Async, 9, cancellationToken),
                    () => ExecuteUiStepAsync(Button11Async, 10, cancellationToken),
                    () => ExecuteUiStepAsync(Button12Async, 11, cancellationToken),
                    () => ExecuteUiStepAsync(Button15Async, 12, cancellationToken),
                    () => ExecuteUiStepAsync(Button16Async, 13, cancellationToken),
                    () => ExecuteUiStepAsync(Button21Async, 14, cancellationToken),
                    () => ExecuteUiStepAsync(Button24Async, 15, cancellationToken),
                    () => ExecuteUiStepAsync(Button25Async, 16, cancellationToken),
                    () => ExecuteUiStepAsync(Button26Async, 17, cancellationToken),
                    () => ExecuteUiStepAsync(Button28Async, 18, cancellationToken),
                    () => ExecuteUiStepAsync(Button31Async, 19, cancellationToken),
                    () => ExecuteUiStepAsync(Button33Async, 20, cancellationToken),
                    () => ExecuteUiStepAsync(Button36Async, 21, cancellationToken),
                    () => ExecuteUiStepAsync(Button29Async, 22, cancellationToken),
                    () => ExecuteUiStepAsync(Button34Async, 23, cancellationToken),
                    () => ExecuteUiStepAsync(Button35Async, 24, cancellationToken),
                    () => ExecuteUiStepAsync(RunLoadStepButton32, 25, cancellationToken),
                    () => ExecuteUiStepAsync(Button37Async, 26, cancellationToken),
                    () => ExecuteUiStepAsync(Button38Async, 27, cancellationToken),
                    () => ExecuteUiStepAsync(Button39Async, 28, cancellationToken),
                    () => ExecuteUiStepAsync(Button14Async, 29, cancellationToken),
                    () => ExecuteUiStepAsync(Button23Async, 30, cancellationToken)
                ];

                foreach (Func<Task> step in steps)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await step();
                    await Task.Delay(100, cancellationToken);
                }
                await RunOnUiThreadAsync(() =>
                {
                    progressBar1.Value = 0;
                });
            }
            finally
            {
                _isAutoRunInProgress = false;
            }
            _logger.Info("****************************** Auto-run workflow completed ******************************");
        }

        private async Task ExecuteUiStepAsync(Func<Task> action, int stepNumber, CancellationToken cancellationToken) {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            cancellationToken.ThrowIfCancellationRequested();

            await RunOnUiThreadAsync(() =>
            {
                label43.Text = stepNumber.ToString();
            });

            await action();

            await RunOnUiThreadAsync(() =>
            {
                progressBar1.Value = Math.Min(stepNumber, progressBar1.Maximum);
            });
        }

        public Form1() {
            InitializeComponent();
            FormBorderStyle = FormBorderStyle.FixedDialog;

        }

        private async Task ClearStartPanelFieldsAsync() {
            try
            {
                _logger.Info("Clearing start panel fields.");

                await RunOnUiThreadAsync(() =>
                {
                    txtTemperC1.Text = string.Empty;
                    txtTemperE1.Text = string.Empty;
                    txtTemperP1.Text = string.Empty;
                    txtTemperC2.Text = string.Empty;
                    txtTemperE2.Text = string.Empty;
                    txtTemperP2.Text = string.Empty;

                    txtCurrJ1.Text = string.Empty;
                    txtCurrJ2.Text = string.Empty;
                    txtExtJ1.Text = string.Empty;
                    txtExtJ2.Text = string.Empty;
                    txtPrevJ1.Text = string.Empty;
                    txtPrevJ2.Text = string.Empty;

                    txtDie1.Text = string.Empty;
                    txtDie2.Text = string.Empty;
                    txtdieP1.Text = string.Empty;
                    txtdieP2.Text = string.Empty;
                    txtdieE1.Text = string.Empty;
                    txtdieE2.Text = string.Empty;

                    txtCpos1.Text = string.Empty;
                    txtCpos2.Text = string.Empty;
                    txtPpos1.Text = string.Empty;
                    txtPpos2.Text = string.Empty;
                    txtEpos1.Text = string.Empty;
                    txtEpos2.Text = string.Empty;

                    chkboxCStackplan1.Checked = false;
                    chkboxCStackplan2.Checked = false;
                    chkboxPStackplan1.Checked = false;
                    chkboxPStackplan2.Checked = false;
                    chkboxEStackplan1.Checked = false;
                    chkboxEStackplan2.Checked = false;

                    txtTqtyC1.Text = string.Empty;
                    txtTqtyC2.Text = string.Empty;
                    txtTqtyP1.Text = string.Empty;
                    txtTqtyP2.Text = string.Empty;
                    txtTqtyE1.Text = string.Empty;
                    txtTqtyE2.Text = string.Empty;

                    txtIBC1.Text = string.Empty;
                    txtIBC2.Text = string.Empty;
                    txtIBP1.Text = string.Empty;
                    txtIBP2.Text = string.Empty;
                    txtIBE1.Text = string.Empty;
                    txtIBE2.Text = string.Empty;

                    txtCsawQTY1.Text = string.Empty;
                    txtCsawQTY2.Text = string.Empty;
                    txtPsawQTY1.Text = string.Empty;
                    txtPsawQTY2.Text = string.Empty;
                    txtEsawQTY1.Text = string.Empty;
                    txtEsawQTY2.Text = string.Empty;

                    txtLbasketC1.Text = string.Empty;
                    txtLbasketC2.Text = string.Empty;
                    txtLbasketP1.Text = string.Empty;
                    txtLbasketP2.Text = string.Empty;
                    txtLbasketE1.Text = string.Empty;
                    txtLbasketE2.Text = string.Empty;

                    txtLayerIDC1.Text = string.Empty;
                    txtLayerIDC2.Text = string.Empty;
                    txtLayerIDP1.Text = string.Empty;
                    txtLayerIDP2.Text = string.Empty;
                    txtLayerIDE1.Text = string.Empty;
                    txtLayerIDE2.Text = string.Empty;
                });

                _logger.Info("Start panel fields cleared successfully.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while clearing start panel fields", ex);
            }
            finally
            {
                _logger.Info("Clear start panel fields process ended.");
            }
        }

        private async Task LoadGridAsync(
            DataGridView targetGridView,
            string connectionString,
            string sql,
            Button triggerButton = null,
            int commandTimeoutSeconds = 120,
            string errorTitle = "Load Error",
            CancellationToken cancellationToken = default) {
            if (targetGridView == null)
            {
                throw new ArgumentNullException(nameof(targetGridView));
            }

            try
            {
                _logger.Info("Starting grid load with SQL: " + sql);
                _ = triggerButton?.Enabled = false;

                Cursor.Current = Cursors.WaitCursor;

                DataTable table = await _gridDataLoaderService.LoadAsync(
                    connectionString,
                    sql,
                    commandTimeoutSeconds,
                    cancellationToken);

                targetGridView.DataSource = table;
                _logger.Info("Grid load completed successfully with " + table.Rows.Count + " rows.");
            }
            catch (OperationCanceledException)
            {
                // optional: ignore cancellation silently
            }
            catch (Exception ex)
            {
                _logger.Error("Error during grid load", ex);
                _ = MessageBox.Show(
                    "Error loading grid: " + ex.Message,
                    errorTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;

                _ = triggerButton?.Enabled = true;
                _logger.Info("Grid load process ended.");
            }
        }

        protected override async void OnLoad(EventArgs e) {
            try
            {
                base.OnLoad(e);

                await InitializeApplicationAsync();
            }
            catch (Exception ex)
            {
                _logger.Error("Unhandled exception during form load", ex);
                _ = MessageBox.Show(
                    "An unexpected error occurred during application startup:\n\n" + ex.Message,
                    "Startup Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                Application.Exit();
            }
        }

        protected async Task InitializeApplicationAsync() {


            try
            {
                _logger = (FileLogger)LoggerFactory.Create();
                _logger.Info("Application started.");
                _settings = new AppDbSettings();
                _validationService = new DatabaseValidationService(_logger);
                _validationService.Validate(_settings.Edw, _settings.StackPlan);
                _logger.Info("Database validation completed.");

                IClock clock = new SystemClock();
                IDeadlockRetry deadlockRetry = new DeadlockRetryService(_logger);
                ISyncConfigRepository syncConfigRepository = new SyncConfigRepository();
                IStoredProcedureExecutor storedProcedureExecutor = new StoredProcedureExecutor();
                ITableMaintenanceService tableMaintenanceService = new TableMaintenanceService();
                ISqlExecutionStrategy sqlExecutionStrategy = new SqlExecutionStrategy(deadlockRetry, _logger);
                _gridUtilityService = new GridUtilityService();
                _gridStyleService = new GridStyleService();

                _basketStatusService = new BasketStatusService(
                _settings.Edw.RawConnectionString,
                _settings.StackPlan.RawConnectionString,
                sqlExecutionStrategy,
                _logger);

                _sawJobStatusService = new SawJobStatusService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy);
                _sawJobLookupService = new SawJobLookupService(
                    _settings.Edw.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);
                _productionOrderAdjustmentService = new ProductionOrderAdjustmentService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _basketLookupService = new BasketLookupService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy, _logger);

                _workOrderLookupService = new WorkOrderLookupService(
                    _settings.StackPlan.RawConnectionString,
                    _settings.Edw.RawConnectionString,
                    sqlExecutionStrategy);

                _stackPlanLookupService = new StackPlanLookupService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy);

                _startPanelOrchestrator = new StartPanelOrchestrator(
                    _sawJobStatusService,
                    _workOrderLookupService);

                _epicsProductionUpsertService = new EpicsProductionUpsertService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _completedJobSyncService = new CompletedJobSyncService(
                   _settings.Edw.RawConnectionString,
                   _settings.StackPlan.RawConnectionString,
                   sqlExecutionStrategy,
                   _logger);

                IPostLoadProcessor postLoadProcessor = new PostLoadProcessor(
                    RunLoadStepButton2,
                    RunLoadButton17Async,
                    RunLoadStepButton27,
                    RunLoadStepButton32);

                _gridDataLoaderService = new GridDataLoaderService(
                     sqlExecutionStrategy,
                     _logger);

                _dataLoadOrchestrator = new DataLoadOrchestrator(
                    _settings.StackPlan.RawConnectionString,
                    clock,
                    _logger,
                    deadlockRetry,
                    syncConfigRepository,
                    storedProcedureExecutor,
                    tableMaintenanceService,
                    postLoadProcessor);

                _pressWorkOrderSyncService = new PressWorkorderSyncService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _productionSyncService = new ProductionSyncService(
                   _settings.StackPlan.RawConnectionString,
                   sqlExecutionStrategy,
                   _logger);

                _productionOrderService = new ProductionOrderService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _profileCodeSyncService = new ProfileCodeSyncService(
                    _settings.Edw.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _linkedServerLengthSyncService = new LinkedServerLengthSyncService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _userUpdateService = new UserUpdateService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _extrusionLookupService = new ExtrusionLookupService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                if (AppDbSettings.GetBool("EnableAutoRunTimer"))
                {
                    _autoRunTimer = new SysTimer.Timer
                    {
                        Interval = AppDbSettings.GetInt("AutoRunIntervalMinutes") * 60 * 1000

                    };

                    _autoRunTimer.Tick += AutoRunTimer_Tick;
                    await RunProcessAsync();
                    _autoRunTimer.Start();
                }

                _profileCodeUpdateService = new ProfileCodeUpdateService(
                    _settings.Edw.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _productionMaintenanceService = new ProductionMaintenanceService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _statusUpdateService = new StatusUpdateService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);
                _layerLookupService = new LayerLookupService(
                    _settings.Edw.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _layerSummarySyncService = new LayerSummarySyncService(
                    _settings.Edw.RawConnectionString,
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _lengthUpdateService = new LengthUpdateService(
                    _settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

            }
            catch (Exception ex)
            {
                _logger?.Error("Startup failure", ex);

                _ = MessageBox.Show(
                    "Startup failed.\n\n" + ex.Message,
                    "Fatal Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                Environment.Exit(1);
            }
            finally
            {
                _logger?.Info("Startup process completed.");
            }
        }


        protected override void OnFormClosing(FormClosingEventArgs e) {
            try
            {
                _logger.Info("Application is closing.");

                _gridLoadCancellationTokenSource?.Cancel();
                _gridLoadCancellationTokenSource?.Dispose();
                base.OnFormClosing(e);
                _logger.Dispose();
            }
            catch (Exception ex)
            {
                _logger?.Error("Error during form closing", ex);
                base.OnFormClosing(e);
            }
            finally
            {
                _logger?.Info("Form closing process ended.");
            }
        }

        private CancellationToken BeginGridLoad() {
            try
            {
                _logger.Info("Beginning grid load, cancelling any existing grid load operations.");
                _gridLoadCancellationTokenSource?.Cancel();
                _gridLoadCancellationTokenSource?.Dispose();
                _gridLoadCancellationTokenSource = new CancellationTokenSource();
                return _gridLoadCancellationTokenSource.Token;
            }
            catch (Exception ex)
            {
                _logger.Error("Error while beginning grid load", ex);
                throw;
            }
            finally
            {
                _logger.Info("Begin grid load process completed.");
            }
        }

        private async void Form1_Load(object sender, EventArgs e) {

            try
            {
                StartPosition = AppDbSettings.MainFormStartPosition;
                Text = AppDbSettings.GetString("MainFormTitle");

            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error during form load: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private async Task RunProcessAsync() {
            await Task.Run(Button19Async);
        }

        private async void RunLoadStepButton1() {
            try
            {
                _logger.Info("Starting load of epicsProduction_Test data into grid.");
                CancellationToken cancellationToken = BeginGridLoad();

                await LoadGridAsync(
                    dataGridView1,
                    _settings.StackPlan.RawConnectionString,
                    ProductionSqlScripts.SelectEpicsProductionTest,
                    button1,
                    120,
                    "Load Error",
                    cancellationToken);
                _logger.Info("Completed load of epicsProduction_Test data into grid.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during load of epicsProduction_Test data", ex);

            }
            finally
            {
                _logger.Info("RunLoadStepButton1 process ended.");
            }
        }
        private void RunLoadStepButton2() {
            try
            {
                _logger.Info("Starting production sync from epicsProduction_Test to epicsProduction2.");
                Cursor.Current = Cursors.WaitCursor;
                _productionSyncService.SyncEpicsProductionTestToEpicsProduction2();
                _logger.Info("Completed production sync from epicsProduction_Test to epicsProduction2.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during production sync", ex);

            }
            finally
            {
                Cursor.Current = Cursors.Default;
                _logger.Info("RunLoadStepButton2 process ended.");
            }
        }
        private async void RunLoadStepButton3() {
            try
            {
                _logger.Info("Starting load of epicsProduction2 data into grid.");
                CancellationToken cancellationToken = BeginGridLoad();

                await LoadGridAsync(
                    dataGridView4,
                    _settings.StackPlan.RawConnectionString,
                    ProductionSqlScripts.SelectEpicsProduction2Ordered,
                    button3,
                    120,
                    "Load Error",
                    cancellationToken);
                _logger.Info("Completed load of epicsProduction2 data into grid.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during load of epicsProduction2 data", ex);
            }
            finally
            {
                _logger.Info("RunLoadStepButton3 process ended.");
            }
        }

        private Task RunLoadButton17Async() {
            try
            {
                _logger.Info("Starting reorder of production orders and reset of baskets.");
                Cursor.Current = Cursors.WaitCursor;
                _productionOrderService.ReorderProductionOrdersAndResetBaskets();
                _logger.Info("Completed reorder of production orders and reset of baskets.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during reorder of production orders", ex);
                _ = MessageBox.Show(
                    "Error during reorder of production orders: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

            }
            finally
            {
                _logger.Info("RunLoadStepButton17 process ended.");
                Cursor.Current = Cursors.Default;

            }
            return Task.CompletedTask;
        }

        private void RunLoadStepButton27() {
            try
            {
                _logger.Info("Starting profile code update from die information.");
                Cursor.Current = Cursors.WaitCursor;
                _profileCodeSyncService.UpdateProfileCodeFromDie();
                _logger.Info("Completed profile code update from die information.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during profile code update", ex);
            }
            finally
            {
                _logger.Info("RunLoadStepButton27 process ended.");
                Cursor.Current = Cursors.Default;
            }
        }

        private Task RunLoadStepButton32() {
            try
            {
                _logger.Info("Starting linked server length update.");
                Cursor.Current = Cursors.WaitCursor;
                _linkedServerLengthSyncService.UpdateLengthsFromAllLinkedServers();
                _logger.Info("Completed linked server length update.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during linked server length update", ex);
                _ = MessageBox.Show(
                    "Error during linked server length update: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

            }
            finally
            {

                _logger.Info("RunLoadStepButton32 process ended.");
                Cursor.Current = Cursors.Default;
            }
            return Task.CompletedTask;
        }

        private Task RunBtnLoadDataAsync() {
            try
            {
                _logger.Info("Starting manual load of stack load plan from work order.");
                Cursor.Current = Cursors.WaitCursor;

                _dataLoadOrchestrator.RunIfNotExecutedToday(
                    "Daily_morning_load",
                    "usp_GetStackLoadPlanFromWorkOrder4B",
                    _settings.Edw.RawConnectionString);
                _logger.Info("Completed manual load of stack load plan from work order.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error during manual load", ex);

            }
            finally
            {

                _logger.Info("Manual load process ended.");
                Cursor.Current = Cursors.Default;
            }
            return Task.CompletedTask;

        }

        private void btnLoadData_Click(object sender, EventArgs e) {

            try
            {
                _logger.Info("Manual load initiated by user.");
                _ = RunBtnLoadDataAsync();
                _logger.Info("Manual load completed successfully.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error during manual load", ex);

            }
            finally
            {

                _logger.Info("Manual load process ended.");
                Cursor.Current = Cursors.Default;
            }
        }

        private void btnExitApp_Click(object sender, EventArgs e) {
            Application.Exit();
        }


        private void button1_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 1 clicked - starting load step 1.");

                RunLoadStepButton1();
                _logger.Info("Button 1 load step process completed successfully.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error during load step 1", ex);
                _ = MessageBox.Show(
                    "Load step 1 failed: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 1 load step process ended.");

            }
        }


        private void button2_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 2 clicked - starting load step 2.");
                RunLoadStepButton2();
                _logger.Info("Button 2 load step process completed successfully.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error during load step 2", ex);
                _ = MessageBox.Show(
                    "Load step 2 failed: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 2 load step process ended.");

            }
        }

        private void button3_Click(object sender, EventArgs e) {

            try
            {
                _logger.Info("Button 3 clicked - starting load step 3.");
                RunLoadStepButton3();
                _logger.Info("Button 3 load step process completed successfully.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error during load step 3", ex);
                _ = MessageBox.Show(
                    "Load step 3 failed: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 3 load step process ended.");

            }
        }


        private void btnClearGrid_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Clearing all data grids as requested by user.");
                Cursor.Current = Cursors.WaitCursor;

                _gridUtilityService.ClearGrids(
                    dataGridView1,
                    dataGridView2,
                    dataGridView3,
                    dataGridView4,
                    dataGridView5,
                    dataGridView6,
                    dataGridView7,
                    dataGridView8,
                    dataGridView9,
                    dataGridView10);
                _logger.Info("All data grids cleared successfully.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while clearing grids", ex);
                _ = MessageBox.Show(
                    "Error clearing grids: " + ex.Message,
                    "Grid Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Clear grids process ended.");
                Cursor.Current = Cursors.Default;
            }
        }

        private void BtnCompleted_Click(object sender, EventArgs e) {

            try
            {
                _logger.Info("Starting completed job sync as requested by user.");
                Cursor.Current = Cursors.WaitCursor;
                btncompleted.Enabled = false;

                _completedJobSyncService.SyncCompletedJobs();
                _logger.Info("Completed job sync completed successfully.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error during completed job sync", ex);
                _ = MessageBox.Show(
                    "Completed job sync failed: " + ex.Message,
                    "Sync Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {

                _logger.Info("Completed job sync process ended.");
                btncompleted.Enabled = true;
                Cursor.Current = Cursors.Default;
            }
        }


        private async void btnLoadSAW1_Click(object sender, EventArgs e) {

            try
            {
                CancellationToken cancellationToken = BeginGridLoad();
                _logger.Info("Loading SAW Job and Stack Plan data from Press01 linked server into grids.");
                await LoadSawAndStackPlanGridAsync(
                    "SAE01PRESS01",
                    SawJobSqlScripts.SelectSawJobFromPress01,
                    dataGridView2,
                    SawJobSqlScripts.SelectSawJobsForStackPlanFromPress01,
                    dataGridView7,
                    btnLoadSAW1,
                    cancellationToken);
                _logger.Info("Finished loading SAW Job and Stack Plan data from Press01 linked server into grids.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while loading SAW Job and Stack Plan data from Press01 linked server." + ex.Message);
                _ = MessageBox.Show(
                    "Error loading SAW Job and Stack Plan data from Press01 linked server.",
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {

                _logger.Info("Load SAW Job and Stack Plan data from Press01 linked server process ended.");

            }
        }


        private async Task LoadSawAndStackPlanGridAsync(
            string linkedServerName,
            string sawJobSql,
            DataGridView sawJobGrid,
            string stackPlanSql,
            DataGridView stackPlanGrid,
            Button triggerButton,
            CancellationToken cancellationToken = default) {
            if (string.IsNullOrWhiteSpace(linkedServerName))
            {
                throw new ArgumentException("Linked server name is required.", nameof(linkedServerName));
            }

            if (string.IsNullOrWhiteSpace(sawJobSql))
            {
                throw new ArgumentException("SAW job SQL is required.", nameof(sawJobSql));
            }

            if (string.IsNullOrWhiteSpace(stackPlanSql))
            {
                throw new ArgumentException("StackPlan SQL is required.", nameof(stackPlanSql));
            }

            if (sawJobGrid == null)
            {
                throw new ArgumentNullException(nameof(sawJobGrid));
            }

            if (stackPlanGrid == null)
            {
                throw new ArgumentNullException(nameof(stackPlanGrid));
            }

            try
            {
                _logger.Info($"Loading SAW Job and Stack Plan data from linked server '{linkedServerName}' with SAW job SQL: {sawJobSql} and Stack Plan SQL: {stackPlanSql}");
                _ = triggerButton?.Enabled = false;

                Cursor.Current = Cursors.WaitCursor;

                DataTable sawJobTable = await _gridDataLoaderService.LoadFromLinkedServerAsync(
                    _settings.Edw.RawConnectionString,
                    linkedServerName,
                    sawJobSql,
                    120,
                    cancellationToken);

                sawJobGrid.DataSource = sawJobTable;
                _gridStyleService.ApplyDefaultStyle(sawJobGrid);

                DataTable stackPlanTable = await _gridDataLoaderService.LoadFromLinkedServerAsync(
                    _settings.Edw.RawConnectionString,
                    linkedServerName,
                    stackPlanSql,
                    120,
                    cancellationToken);

                stackPlanGrid.DataSource = stackPlanTable;
                _gridStyleService.ApplyDefaultStyle(stackPlanGrid);
                _logger.Info($"Successfully loaded SAW Job and Stack Plan data from linked server '{linkedServerName}' with {sawJobTable.Rows.Count} SAW job rows and {stackPlanTable.Rows.Count} stack plan rows.");
            }
            catch (OperationCanceledException)
            {
                // ignore cancellation silently
            }
            catch (Exception ex)
            {
                _logger.Error($"Error while loading SAW Job and Stack Plan data from linked server '{linkedServerName}'", ex);
                _ = MessageBox.Show(
                    "Error loading SAW Job and Stack Plan data from linked server: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info($"Load SAW Job and Stack Plan data from linked server '{linkedServerName}' process ended.");
                Cursor.Current = Cursors.Default;

                _ = triggerButton?.Enabled = true;
            }
        }


        private async void btnLoadSAW2_Click(object sender, EventArgs e) {


            try
            {
                CancellationToken cancellationToken = BeginGridLoad();
                _logger.Info("Loading SAW Job and Stack Plan data from Press02 linked server into grids.");
                await LoadSawAndStackPlanGridAsync(
                    "SAE01PRESS02",
                    SawJobSqlScripts.SelectSawJobFromPress02,
                    dataGridView3,
                    SawJobSqlScripts.SelectSawJobsForStackPlanFromPress02,
                    dataGridView8,
                    btnLoadSAW2,
                    cancellationToken);

            }
            catch (Exception ex)
            {
                _logger.Error("Error while loading SAW Job and Stack Plan data from Press02 linked server.", ex);
                _ = MessageBox.Show(
                    "Error loading SAW Job and Stack Plan data from Press02 linked server: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Load SAW Job and Stack Plan data from Press02 linked server process ended.");
            }
        }

        private async Task LoadRelatedWorkOrderGridAsync(
            string linkedServerName,
            string sql,
            DataGridView targetGrid,
            string woItem,
            int woLot,
            CancellationToken cancellationToken = default) {
            try
            {
                _logger.Info($"Loading related work order data from linked server '{linkedServerName}' for WO item '{woItem}' and lot '{woLot}' with SQL: {sql}");
                if (string.IsNullOrWhiteSpace(linkedServerName))
                {
                    throw new ArgumentException("Linked server name is required.", nameof(linkedServerName));
                }

                if (string.IsNullOrWhiteSpace(sql))
                {
                    throw new ArgumentException("SQL is required.", nameof(sql));
                }

                if (targetGrid == null)
                {
                    throw new ArgumentNullException(nameof(targetGrid));
                }

                if (string.IsNullOrWhiteSpace(woItem))
                {
                    throw new ArgumentException("Work order item is required.", nameof(woItem));
                }

                DataTable table = await _gridDataLoaderService.LoadFromLinkedServerAsync(
                    _settings.Edw.RawConnectionString,
                    linkedServerName,
                    sql,
                    parameters =>
                    {
                        SqlParameterMapper.Add(parameters, "@wo_item", SqlDbType.VarChar, woItem, 100);
                        SqlParameterMapper.Add(parameters, "@wo_lot", SqlDbType.Int, woLot);
                    },
                    120,
                    cancellationToken);

                targetGrid.DataSource = table;
                _gridStyleService.ApplyDefaultStyle(targetGrid);
                _logger.Info($"Successfully loaded related work order data from linked server '{linkedServerName}' for WO item '{woItem}' and lot '{woLot}' with {table.Rows.Count} rows.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while loading related work order data from linked server.", ex);

            }
            finally
            {
                _logger.Info("Load related work order data from linked server process ended.");
            }
        }

        private async void dataGridView2_CellClick(object sender, DataGridViewCellEventArgs e) {
            if (e.RowIndex < 0)
            {
                return;
            }

            try
            {
                _logger.Info("SAW Job grid row clicked, loading related work order data.");
                DataGridViewRow row = dataGridView2.Rows[e.RowIndex];

                string soNum = row.Cells["sonum"].Value?.ToString();
                string soItemNum = row.Cells["soitemnum"].Value?.ToString();

                if (string.IsNullOrWhiteSpace(soNum) || string.IsNullOrWhiteSpace(soItemNum))
                {
                    return;
                }

                if (!int.TryParse(row.Cells["lot"].Value?.ToString(), out int woLot))
                {
                    _ = MessageBox.Show(
                        "Invalid lot value.",
                        "Selection Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                string woItem = $"{soNum}-{soItemNum}";
                CancellationToken cancellationToken = BeginGridLoad();

                await LoadRelatedWorkOrderGridAsync(
                    "SAE01PRESS01",
                    WorkOrderSqlScripts.SelectWorkOrderFromPress01ByItemAndLot,
                    dataGridView5,
                    woItem,
                    woLot,
                    cancellationToken);

            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                _logger.Error("Error while loading related work order data for selected SAW job.", ex);
                _ = MessageBox.Show(
                    "Error loading related work order data: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {

                _logger.Info("Load related work order data for selected SAW job process ended.");
            }
        }

        private async void dataGridView3_CellClick(object sender, DataGridViewCellEventArgs e) {
            if (e.RowIndex < 0)
            {
                return;
            }

            try
            {
                _logger.Info("SAW Job grid (Press02) row clicked, loading related work order data.");
                DataGridViewRow row = dataGridView3.Rows[e.RowIndex];

                string soNum = row.Cells["sonum"].Value?.ToString();
                string soItemNum = row.Cells["soitemnum"].Value?.ToString();

                if (string.IsNullOrWhiteSpace(soNum) || string.IsNullOrWhiteSpace(soItemNum))
                {
                    return;
                }

                if (!int.TryParse(row.Cells["lot"].Value?.ToString(), out int woLot))
                {
                    _ = MessageBox.Show(
                        "Invalid lot value.",
                        "Selection Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                string woItem = $"{soNum}-{soItemNum}";
                CancellationToken cancellationToken = BeginGridLoad();

                await LoadRelatedWorkOrderGridAsync(
                    "SAE01PRESS02",
                    WorkOrderSqlScripts.SelectWorkOrderFromPress02ByItemAndLot,
                    dataGridView6,
                    woItem,
                    woLot,
                    cancellationToken);

            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                _logger.Error("Error while loading related work order data for selected SAW job (Press02).", ex);
                _ = MessageBox.Show(
                    "Error loading related work order data: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {

                _logger.Info("Load related work order data for selected SAW job (Press02) process ended.");
            }
        }

        private void dataGridView7_CellClick(object sender, DataGridViewCellEventArgs e) {
            try
            {
                _logger.Info("epicsProduction grid cell clicked, attempting to upsert production data based on selected row.");
                HandleEpicsProductionGridCellClick(dataGridView7, e.RowIndex, 1);

            }
            catch (Exception ex)
            {
                _logger.Error("Error while handling cell click in epicsProduction grid (Press01).", ex);
                _ = MessageBox.Show(
                    "Error processing cell click: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {

                _logger.Info("Handle cell click for epicsProduction grid (Press01) process ended.");

            }
        }

        private void HandleEpicsProductionGridCellClick(DataGridView sourceGrid, int rowIndex, int pressNum) {


            if (sourceGrid == null)
            {
                throw new ArgumentNullException(nameof(sourceGrid));
            }

            if (rowIndex < 0 || rowIndex >= sourceGrid.Rows.Count)
            {
                return;
            }

            DataGridViewRow clickedRow = sourceGrid.Rows[rowIndex];

            if (clickedRow.IsNewRow)
            {
                return;
            }

            try
            {
                _logger.Info($"Handling cell click for epicsProduction grid (Press{pressNum}) at row index {rowIndex}.");
                _ = int.TryParse(clickedRow.Cells["die_num"].Value?.ToString(), out int dieNum);
                _ = int.TryParse(clickedRow.Cells["pcs_num"].Value?.ToString(), out int pcsNum);

                string soNum = clickedRow.Cells["sonum"].Value?.ToString();
                string soItemNum = clickedRow.Cells["soitemnum"].Value?.ToString();
                string lot = clickedRow.Cells["lot"].Value?.ToString();
                string temper = clickedRow.Cells["temper"].Value?.ToString();

                if (string.IsNullOrWhiteSpace(soNum) ||
                    string.IsNullOrWhiteSpace(soItemNum) ||
                    string.IsNullOrWhiteSpace(lot))
                {
                    return;
                }

                _ = _epicsProductionUpsertService.UpsertFromGridRow(
                    pressNum,
                    dieNum,
                    soNum,
                    soItemNum,
                    lot,
                    pcsNum,
                    temper);
                _logger.Info($"Successfully upserted production data for die {dieNum}, job {soNum}-{soItemNum}, lot {lot} from epicsProduction grid (Press{pressNum}).");
            }
            catch (Exception ex)
            {
                _logger.Error($"Error while upserting production data from epicsProduction grid (Press{pressNum})", ex);

            }
            finally
            {
                _logger.Info($"Handle cell click for epicsProduction grid (Press{pressNum}) process ended.");
            }
        }

        private void dataGridView8_CellClick(object sender, DataGridViewCellEventArgs e) {
            try
            {
                _logger.Info("epicsProduction grid (Press02) cell clicked, attempting to upsert production data based on selected row.");
                HandleEpicsProductionGridCellClick(dataGridView8, e.RowIndex, 2);

            }
            catch (Exception ex)
            {
                _logger.Error("Error while handling cell click in epicsProduction grid (Press02).", ex);
                _ = MessageBox.Show(
                    "Error processing cell click: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Handle cell click for epicsProduction grid (Press02) process ended.");
            }
        }

        private Task BtnStartP2Async() {
            try
            {
                _logger.Info("Starting load of current and previous job information into start panel fields as requested by user.");
                _ = RefreshStartPanelAsync();
                _logger.Info("Finished loading current and previous job information into start panel fields successfully.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while loading current and previous job information into start panel fields", ex);
                _ = MessageBox.Show(
                    "Error loading press status: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Load current and previous job information into start panel fields process ended.");
            }

            return Task.CompletedTask;
        }
        private void btnStartP2_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Start button clicked to load current and previous job information into start panel fields.");
                _ = BtnStartP2Async();
                _logger.Info("Start button process completed successfully.");
                _ = MessageBox.Show(
                    "Start panel fields loaded successfully.",
                    "Load Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("User notified of successful load of start panel fields.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error during start button process to load current and previous job information into start panel fields", ex);
                _ = MessageBox.Show(
                    "Error loading start panel fields: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Start button process to load current and previous job information into start panel fields ended.");
            }
        }

        private void button4_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Clearing start panel fields as requested by user.");
                _ = ClearStartPanelFieldsAsync();
                _logger.Info("Start panel fields cleared successfully.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while clearing start panel fields", ex);
                _ = MessageBox.Show(
                    "Error clearing fields: " + ex.Message,
                    "Clear Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Clear start panel fields process ended.");
            }
        }

        private async Task UpdateProductionOrder(TextBox txtDie, TextBox txtCurrJ, int pressNum, TextBox txtCpos, CheckBox chkBox) {
            try
            {
                _logger.Info($"Updating production order for die {txtDie.Text} and job {txtCurrJ.Text} on press {pressNum}.");
                string dieText = txtDie.Text.Trim();
                string soNum = txtCurrJ.Text.Trim();

                if (!int.TryParse(dieText, out int die))
                {
                    chkBox.Checked = false;
                    txtCpos.Text = string.Empty;
                    return;
                }

                string productionOrder = _stackPlanLookupService.GetProductionOrder(die.ToString(), soNum, pressNum);

                if (!string.IsNullOrWhiteSpace(productionOrder))
                {
                    await RunOnUiThreadAsync(() =>
                    {
                        txtCpos.Text = productionOrder;
                        chkBox.Checked = true;
                    });
                }
                else
                {
                    await RunOnUiThreadAsync(() =>
                    {
                        txtCpos.Text = string.Empty;
                        chkBox.Checked = false;
                    });
                }
                _logger.Info($"Finished updating production order for die {txtDie.Text} and job {txtCurrJ.Text} on press {pressNum}. Production order: {productionOrder}");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating production order for die " + txtDie.Text, ex);
                _ = MessageBox.Show(
               "Error updating production order: " + ex.Message,
               "Update Error",
               MessageBoxButtons.OK,
               MessageBoxIcon.Error);


            }
            finally
            {
                _logger.Info($"Update production order process ended for die {txtDie.Text} and job {txtCurrJ.Text} on press {pressNum}.");

            }
        }

        private async Task UpdateQuantities(TextBox txtDie, TextBox txtSoNum, int pressNum, TextBox txtIbc, TextBox txtQty) {
            try
            {
                _logger.Info($"Updating quantities for die {txtDie.Text} and job {txtSoNum.Text} on press {pressNum}.");

                string dieText = txtDie.Text.Trim();
                string soNum = txtSoNum.Text.Trim();

                if (!int.TryParse(dieText, out int die))
                {
                    await RunOnUiThreadAsync(() =>
                    {
                        txtIbc.Text = string.Empty;
                        txtQty.Text = string.Empty;
                    });
                    return;
                }

                ProductionQuantities quantities = _stackPlanLookupService.GetProductionQuantities(die, soNum, pressNum);

                await RunOnUiThreadAsync(() =>
                {
                    txtIbc.Text = quantities.QuantityInBaskets.ToString();
                    txtQty.Text = quantities.TotalQuantity.ToString();
                });

                _logger.Info($"Finished updating quantities for die {txtDie.Text} and job {txtSoNum.Text} on press {pressNum}. Quantity in baskets: {quantities.QuantityInBaskets}, Total quantity: {quantities.TotalQuantity}");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating quantities for die " + txtDie.Text, ex);
            }
            finally
            {
                _logger.Info($"Update quantities process ended for die {txtDie.Text} and job {txtSoNum.Text} on press {pressNum}.");
            }
        }

        private Task BtnStartP1Async() {
            try
            {
                _logger.Info("Updating production orders based on current and previous job information from start panel fields.");
                _ = UpdateProductionOrder(txtDie1, txtCurrJ1, 1, txtCpos1, chkboxCStackplan1);
                _ = UpdateProductionOrder(txtDie2, txtCurrJ2, 2, txtCpos2, chkboxCStackplan2);
                _ = UpdateProductionOrder(txtdieP1, txtPrevJ1, 1, txtPpos1, chkboxPStackplan1);
                _ = UpdateProductionOrder(txtdieP2, txtPrevJ2, 2, txtPpos2, chkboxPStackplan2);
                _logger.Info("Finished updating production orders based on current and previous job information from start panel fields.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating production orders based on current and previous job information", ex);
                _ = MessageBox.Show(
                    "Error updating production orders: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to update production orders based on current and previous job information.");

            }

            return Task.CompletedTask;
        }


        private void btnStartP1_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Start button 1 clicked to update production orders based on current and previous job information from start panel fields.");
                _ = BtnStartP1Async();
                _logger.Info("Start button 1 process to update production orders completed successfully.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during start button 1 process to update production orders based on current and previous job information from start panel fields", ex);
                _ = MessageBox.Show(
                    "Error updating production orders: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Start button 1 process to update production orders based on current and previous job information from start panel fields ended.");
            }
        }

        private Task Button5Async() {
            try
            {
                _logger.Info("Updating quantities based on current and previous job information from start panel fields.");

                _ = UpdateQuantities(txtDie1, txtCurrJ1, 1, txtIBC1, txtTqtyC1);
                _ = UpdateQuantities(txtDie2, txtCurrJ2, 2, txtIBC2, txtTqtyC2);
                _ = UpdateQuantities(txtdieP1, txtPrevJ1, 1, txtIBP1, txtTqtyP1);
                _ = UpdateQuantities(txtdieP2, txtPrevJ2, 2, txtIBP2, txtTqtyP2);
                _logger.Info("Finished updating quantities based on current and previous job information from start panel fields.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating quantities based on current and previous job information", ex);
                _ = MessageBox.Show(
                    "Error updating quantities: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {

                _logger.Info("Finished attempt to update quantities based on current and previous job information.");
            }

            return Task.CompletedTask;
        }

        private void button5_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 5 clicked to update quantities based on current and previous job information from start panel fields.");
                _ = Button5Async();
                _ = MessageBox.Show(
                    "Quantities updated successfully.",
                    "Update Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("Button 5 process to update quantities completed successfully.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 5 process to update quantities based on current and previous job information from start panel fields", ex);
                _ = MessageBox.Show(
                    "Error updating quantities: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 5 process to update quantities based on current and previous job information from start panel fields ended.");

            }

        }
        private void AdjustProductionOrder(
            TextBox txtPrevPos,
            TextBox txtCurrPos,
            TextBox txtPrevSoNum,
            TextBox txtPrevDie,
            TextBox txtCurrSoNum,
            TextBox txtCurrDie,
            int pressNum) {
            try
            {
                _logger.Info($"Adjusting production order based on previous position {txtPrevPos.Text} and current position {txtCurrPos.Text} for press {pressNum}.");
                if (!int.TryParse(txtPrevPos.Text.Trim(), out int previousPosition) ||
                    !int.TryParse(txtCurrPos.Text.Trim(), out int currentPosition))
                {
                    return;
                }

                _productionOrderAdjustmentService.AdjustProductionOrder(
                    previousPosition,
                    currentPosition,
                    txtPrevSoNum.Text.Trim(),
                    txtPrevDie.Text.Trim(),
                    txtCurrSoNum.Text.Trim(),
                    txtCurrDie.Text.Trim(),
                    pressNum);
                _logger.Info($"Finished adjusting production order based on previous position {txtPrevPos.Text} and current position {txtCurrPos.Text} for press {pressNum}.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while adjusting production order based on previous and current positions", ex);
            }
            finally
            {
                _logger.Info($"Adjust production order process ended for press {pressNum} based on previous position {txtPrevPos.Text} and current position {txtCurrPos.Text}.");
            }
        }

        private Task Button6Async() {
            try
            {
                _logger.Info("Adjusting production orders based on current and previous job positions from start panel fields.");
                AdjustProductionOrder(txtPpos1, txtCpos1, txtPrevJ1, txtdieP1, txtCurrJ1, txtDie1, 1);
                AdjustProductionOrder(txtPpos2, txtCpos2, txtPrevJ2, txtdieP2, txtCurrJ2, txtDie2, 2);
                _logger.Info("Finished attempt to adjust production orders based on current and previous job positions.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while adjusting production orders based on current and previous job positions", ex);
                _ = MessageBox.Show(
                    "Error adjusting production orders: " + ex.Message,
                    "Adjustment Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to adjust production orders based on current and previous job positions.");
            }

            return Task.CompletedTask;
        }

        private void button6_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 6 clicked to adjust production orders based on current and previous job positions from start panel fields.");
                _ = Button6Async();
                _ = MessageBox.Show(
                    "Production orders adjusted successfully if needed.",
                    "Adjustment Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 6 process to adjust production orders based on current and previous job positions from start panel fields", ex);
                _ = MessageBox.Show(
                    "Error adjusting production orders: " + ex.Message,
                    "Adjustment Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 6 process to adjust production orders based on current and previous job positions from start panel fields ended.");
            }
        }

        private void AdjustPreviousJobIfNeeded(
          TextBox txtCurrPos,
          TextBox txtPrevPos,
          TextBox txtPrevSoNum,
          TextBox txtPrevDie,
          int pressNum) {
            try
            {
                _logger.Info($"Adjusting previous job production order if needed based on current position {txtCurrPos.Text} and previous position {txtPrevPos.Text} for press {pressNum}.");
                if (!int.TryParse(txtCurrPos.Text.Trim(), out int currentPosition) ||
                    !int.TryParse(txtPrevPos.Text.Trim(), out int previousPosition))
                {
                    return;
                }

                _productionOrderAdjustmentService.AdjustPreviousJobIfNeeded(
                    currentPosition,
                    previousPosition,
                    txtPrevSoNum.Text.Trim(),
                    txtPrevDie.Text.Trim(),
                    pressNum);
                _logger.Info($"Finished adjusting previous job production order if needed based on current position {txtCurrPos.Text} and previous position {txtPrevPos.Text} for press {pressNum}.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while adjusting previous job production order based on current and previous positions", ex);
            }
            finally
            {
                _logger.Info($"Adjust previous job production order if needed process ended for press {pressNum} based on current position {txtCurrPos.Text} and previous position {txtPrevPos.Text}.");
            }
        }

        private void AdjustPreviousJobIfNeededNeg(
           TextBox txtCurrPos,
           TextBox txtPrevPos,
           TextBox txtPrevSoNum,
           TextBox txtPrevDie,
           int pressNum) {
            try
            {
                _logger.Info($"Negatively adjusting previous job production order if needed based on current position {txtCurrPos.Text} and previous position {txtPrevPos.Text} for press {pressNum}.");
                if (!int.TryParse(txtCurrPos.Text.Trim(), out int currentPosition) ||
                    !int.TryParse(txtPrevPos.Text.Trim(), out int previousPosition))
                {
                    return;
                }

                _productionOrderAdjustmentService.AdjustPreviousJobIfNeededNegative(
                    currentPosition,
                    previousPosition,
                    txtPrevSoNum.Text.Trim(),
                    txtPrevDie.Text.Trim(),
                    pressNum);

                _logger.Info($"Finished negatively adjusting previous job production order if needed based on current position {txtCurrPos.Text} and previous position {txtPrevPos.Text} for press {pressNum}.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while negatively adjusting previous job production order based on current and previous positions", ex);
                _ = MessageBox.Show(
                    "Error while negatively adjusting previous job: " + ex.Message,
                    "Adjustment Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally { _logger.Info($"Negatively adjust previous job production order if needed process ended for press {pressNum} based on current position {txtCurrPos.Text} and previous position {txtPrevPos.Text}."); }
        }

        private Task Button7Async() {
            try
            {
                _logger.Info("Adjusting previous job production orders if needed based on current and previous job positions from start panel fields.");
                AdjustPreviousJobIfNeeded(txtCpos1, txtPpos1, txtPrevJ1, txtdieP1, 1);
                AdjustPreviousJobIfNeeded(txtCpos2, txtPpos2, txtPrevJ2, txtdieP2, 2);
                _logger.Info("Finished attempt to adjust previous job production orders if needed based on current and previous job positions.");
            }
            catch (Exception)
            {
                _logger.Error("Error while adjusting previous job production orders based on current and previous job positions");
                _ = MessageBox.Show(
                    "Error adjusting previous job production orders.",
                    "Adjustment Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to adjust previous job production orders based on current and previous job positions.");
            }

            return Task.CompletedTask;
        }

        private void button7_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 7 clicked to adjust previous job production orders if needed based on current and previous job positions from start panel fields.");
                _ = Button7Async();
                _ = MessageBox.Show(
                    "Previous job production orders adjusted successfully if needed.",
                    "Adjustment Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("Button 7 process to adjust previous job production orders based on current and previous job positions from start panel fields completed successfully.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 7 process to adjust previous job production orders based on current and previous job positions from start panel fields", ex);
                _ = MessageBox.Show(
                    "Error adjusting previous job production orders: " + ex.Message,
                    "Adjustment Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 7 process to adjust previous job production orders based on current and previous job positions from start panel fields ended.");
            }

        }

        private void LoadSawPanelData() {
            if (Helper.ShouldLoadSawJob(txtLayerIDC2, txtLbasketC2, txtDie2))
            {
                Helper.PopulateSawJobFields(
                    _sawJobLookupService.GetCurrentSawJob("SAE01PRESS02"),
                    txtDie2,
                    txtCurrJ2,
                    txtCsawQTY2,
                    txtTemperC2);
            }

            if (Helper.ShouldLoadSawJob(txtLayerIDP2, txtLbasketP2, txtdieP2))
            {
                Helper.PopulateSawJobFields(
                    _sawJobLookupService.GetPreviousSawJob("SAE01PRESS02"),
                    txtdieP2,
                    txtPrevJ2,
                    txtPsawQTY2,
                    txtTemperP2);
            }

            if (Helper.ShouldLoadSawJob(txtLayerIDC1, txtLbasketC1, txtDie1))
            {
                Helper.PopulateSawJobFields(
                    _sawJobLookupService.GetCurrentSawJob("SAE01PRESS01"),
                    txtDie1,
                    txtCurrJ1,
                    txtCsawQTY1,
                    txtTemperC1);
            }

            if (Helper.ShouldLoadSawJob(txtLayerIDP1, txtLbasketP1, txtdieP1))
            {
                Helper.PopulateSawJobFields(
                    _sawJobLookupService.GetPreviousSawJob("SAE01PRESS01"),
                    txtdieP1,
                    txtPrevJ1,
                    txtPsawQTY1,
                    txtTemperP1);
            }

            _ = BtnStartP1Async();
            _ = Button5Async();
            _ = Button13Async();
        }
        private Task Button8Async() {
            try
            {
                _logger.Info("Adjusting previous job production orders (negative adjustment) if needed based on current and previous job positions from start panel fields.");

                AdjustPreviousJobIfNeededNeg(txtCpos1, txtPpos1, txtPrevJ1, txtdieP1, 1);
                AdjustPreviousJobIfNeededNeg(txtCpos2, txtPpos2, txtPrevJ2, txtdieP2, 2);

                _logger.Info("Finished attempt to adjust previous job production orders (negative adjustment) if needed based on current and previous job positions.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while adjusting previous job production orders based on current and previous job positions (negative adjustment)", ex);

                _ = MessageBox.Show(
                    "Error adjusting previous job production orders: " + ex.Message,
                    "Adjustment Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally { _logger.Info("Finished attempt to adjust previous job production orders (negative adjustment) based on current and previous job positions."); }
            return Task.CompletedTask;
        }

        private void button8_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 8 clicked to adjust previous job production orders (negative adjustment) if needed based on current and previous job positions from start panel fields.");
                _ = Button8Async();
                _logger.Info("Button 8 process to adjust previous job production orders (negative adjustment) based on current and previous job positions from start panel fields completed successfully.");
                _ = MessageBox.Show(
                    "Previous job production orders negatively adjusted successfully if needed.",
                    "Adjustment Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 8 process to adjust previous job production orders (negative adjustment) based on current and previous job positions from start panel fields", ex);
                _ = MessageBox.Show(
                    "Error adjusting previous job production orders: " + ex.Message,
                    "Adjustment Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 8 process to adjust previous job production orders (negative adjustment) based on current and previous job positions from start panel fields ended.");
            }
        }

        private void UpdateTotalQuantityIfSingleGeneric(
            TextBox txtQty,
            TextBox txtSawQty,
            TextBox txtSoNum,
            TextBox txtDie,
            int pressNum) {
            if (txtQty == null)
            {
                throw new ArgumentNullException(nameof(txtQty));
            }

            if (txtSawQty == null)
            {
                throw new ArgumentNullException(nameof(txtSawQty));
            }

            if (txtSoNum == null)
            {
                throw new ArgumentNullException(nameof(txtSoNum));
            }

            if (txtDie == null)
            {
                throw new ArgumentNullException(nameof(txtDie));
            }

            try
            {
                _stackPlanLookupService.UpdateTotalQuantityIfSingle(
                    txtQty.Text,
                    txtSawQty.Text,
                    txtSoNum.Text,
                    txtDie.Text,
                    pressNum);
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error updating total quantity: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private Task Button9Async() {
            try
            {
                _logger.Info("Updating total quantity to match SAW quantity for any job where total quantity is currently 1, based on start panel fields.");

                UpdateTotalQuantityIfSingleGeneric(txtTqtyC1, txtCsawQTY1, txtCurrJ1, txtDie1, 1);
                UpdateTotalQuantityIfSingleGeneric(txtTqtyC2, txtCsawQTY2, txtCurrJ2, txtDie2, 2);
                UpdateTotalQuantityIfSingleGeneric(txtTqtyP1, txtPsawQTY1, txtPrevJ1, txtdieP1, 1);
                UpdateTotalQuantityIfSingleGeneric(txtTqtyP2, txtPsawQTY2, txtPrevJ2, txtdieP2, 2);

                _logger.Info("Finished updating total quantity to match SAW quantity for any job where total quantity is currently 1, based on start panel fields.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating total quantity to match SAW quantity for any job where total quantity is currently 1, based on start panel fields", ex);

                _ = MessageBox.Show(
                    "Error updating total quantities: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to update total quantity to match SAW quantity for any job where total quantity is currently 1, based on start panel fields.");
            }

            return Task.CompletedTask;
        }

        private void button9_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 9 clicked to update total quantity to match SAW quantity for any job where total quantity is currently 1, based on start panel fields.");
                _ = Button9Async();
                _ = MessageBox.Show(
                    "Total quantities updated successfully where applicable.",
                    "Update Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("Button 9 process to update total quantity to match SAW quantity for any job where total quantity is currently 1, based on start panel fields completed successfully.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 9 process to update total quantity to match SAW quantity for any job where total quantity is currently 1, based on start panel fields", ex);
                _ = MessageBox.Show(
                    "Error updating total quantities: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 9 process to update total quantity to match SAW quantity for any job where total quantity is currently 1, based on start panel fields ended.");
            }
        }

        private void InsertPreviousJobIfMissing(
        CheckBox chkBoxCurrent,
        CheckBox chkBoxPrevious,
        TextBox txtCurrPos,
        TextBox txtPrevSoNum,
        TextBox txtPrevDie,
        TextBox txtPrevSawQty,
        int pressNum) {
            try
            {
                _logger.Info($"Inserting previous job if missing based on current job existence {chkBoxCurrent.Checked} and previous job existence {chkBoxPrevious.Checked} for press {pressNum}.");
                bool inserted = _stackPlanLookupService.InsertPreviousJobIfMissing(
                    chkBoxCurrent.Checked,
                    chkBoxPrevious.Checked,
                    txtCurrPos.Text,
                    txtPrevSoNum.Text,
                    txtPrevDie.Text,
                    txtPrevSawQty.Text,
                    pressNum);

                if (inserted)
                {
                    chkBoxPrevious.Checked = true;
                }
                _logger.Info($"Finished inserting previous job if missing based on current job existence {chkBoxCurrent.Checked} and previous job existence {chkBoxPrevious.Checked} for press {pressNum}. Inserted: {inserted}");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while inserting previous job if missing based on current and previous job information", ex);
                _ = MessageBox.Show(
                    "Error inserting previous job: " + ex.Message,
                    "Insert Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info($"Insert previous job if missing process ended for press {pressNum} based on current job existence {chkBoxCurrent.Checked} and previous job existence {chkBoxPrevious.Checked}.");
            }
        }

        private async Task RefreshStartPanelAsync() {
            _logger.Info("Loading current and previous job information into start panel fields.");

            _ = ClearStartPanelFieldsAsync();

            StartPanelSnapshot snapshot = _startPanelOrchestrator.BuildSnapshot();

            await RunOnUiThreadAsync(() =>
            {
                _ = ClearStartPanelFieldsAsync();

                txtCurrJ1.Text = snapshot.CurrentJob1 ?? string.Empty;
                txtPrevJ1.Text = snapshot.PreviousJob1 ?? string.Empty;
                txtCurrJ2.Text = snapshot.CurrentJob2 ?? string.Empty;
                txtPrevJ2.Text = snapshot.PreviousJob2 ?? string.Empty;

                txtDie1.Text = snapshot.CurrentDie1 ?? string.Empty;
                txtdieP1.Text = snapshot.PreviousDie1 ?? string.Empty;
                txtDie2.Text = snapshot.CurrentDie2 ?? string.Empty;
                txtdieP2.Text = snapshot.PreviousDie2 ?? string.Empty;

                txtCsawQTY1.Text = snapshot.CurrentQty1 ?? string.Empty;
                txtPsawQTY1.Text = snapshot.PreviousQty1 ?? string.Empty;
                txtCsawQTY2.Text = snapshot.CurrentQty2 ?? string.Empty;
                txtPsawQTY2.Text = snapshot.PreviousQty2 ?? string.Empty;
            });

            await BtnStartP1Async();
            await Button5Async();
            await Button20Async();
            await Button22Async();
            await Button13Async();

            _logger.Info("Successfully loaded current and previous job information into start panel fields.");

        }

        private Task Button10Async() {
            try
            {
                try
                {
                    _logger.Info("Inserting previous jobs if missing based on current start panel state.");

                    InsertPreviousJobIfMissing(
                        chkboxCStackplan1,
                        chkboxPStackplan1,
                        txtCpos1,
                        txtPrevJ1,
                        txtdieP1,
                        txtPsawQTY1,
                        1);

                    InsertPreviousJobIfMissing(
                        chkboxCStackplan2,
                        chkboxPStackplan2,
                        txtCpos2,
                        txtPrevJ2,
                        txtdieP2,
                        txtPsawQTY2,
                        2);

                    _ = RefreshStartPanelAsync();

                    _logger.Info("Finished inserting previous jobs if missing.");
                }
                catch (Exception ex)
                {
                    _logger.Error("Error while inserting previous jobs if missing.", ex);

                    _ = MessageBox.Show(
                        "Error inserting previous jobs: " + ex.Message,
                        "Insert Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                _logger.Error("Error while inserting previous jobs if missing based on current and previous job information", ex);
                _ = MessageBox.Show(
                    "Error inserting previous jobs: " + ex.Message,
                    "Insert Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to insert previous jobs if missing based on current and previous job information.");
            }
            return Task.CompletedTask;
        }

        private void button10_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 10 clicked to insert previous jobs if missing based on current start panel state.");
                _ = Button10Async();
                _logger.Info("Button 10 process to insert previous jobs if missing based on current start panel state completed successfully.");
                _ = MessageBox.Show(
                    "Previous jobs inserted successfully if they were missing.",
                    "Insert Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 10 process to insert previous jobs if missing based on current start panel state", ex);
                _ = MessageBox.Show(
                    "Error inserting previous jobs: " + ex.Message,
                    "Insert Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 10 process to insert previous jobs if missing based on current start panel state ended.");
            }
        }

        private void InsertMissingCurrentJobIfPreviousExists(
          CheckBox chkBoxPrev,
          CheckBox chkBoxCurr,
          TextBox txtPPos,
          TextBox txtCpos,
          TextBox txtCurrSoNum,
          TextBox txtCurrDie,
          TextBox txtCurrSawQty,
          int pressNum) {
            try
            {
                InsertCurrentJobResult result = _stackPlanLookupService.InsertMissingCurrentJobIfPreviousExists(
                    chkBoxPrev.Checked,
                    chkBoxCurr.Checked,
                    txtPPos.Text,
                    txtCurrSoNum.Text,
                    txtCurrDie.Text,
                    txtCurrSawQty.Text,
                    pressNum);

                if (result.Inserted)
                {
                    txtCpos.Text = result.NewCurrentPosition.ToString();
                    chkBoxCurr.Checked = true;
                }
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error inserting missing current job: " + ex.Message,
                    "Insert Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private Task Button11Async() {
            try
            {
                _logger.Info("Inserting missing current jobs if previous jobs exist based on start panel fields.");

                InsertMissingCurrentJobIfPreviousExists(
                    chkboxPStackplan1,
                    chkboxCStackplan1,
                    txtPpos1,
                    txtCpos1,
                    txtCurrJ1,
                    txtDie1,
                    txtCsawQTY1,
                    1);

                InsertMissingCurrentJobIfPreviousExists(
                    chkboxPStackplan2,
                    chkboxCStackplan2,
                    txtPpos2,
                    txtCpos2,
                    txtCurrJ2,
                    txtDie2,
                    txtCsawQTY2,
                    2);

                _ = RefreshStartPanelAsync();
            }
            catch (Exception ex)
            {
                _logger.Error("Error while inserting missing current jobs if previous jobs exist based on start panel fields", ex);

                _ = MessageBox.Show(
                    "Error inserting missing current jobs: " + ex.Message,
                    "Insert Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to insert missing current jobs if previous jobs exist based on start panel fields.");
            }

            return Task.CompletedTask;
        }


        private void button11_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 11 clicked to insert missing current jobs if previous jobs exist based on start panel fields.");
                _ = Button11Async();
                _logger.Info("Button 11 process to insert missing current jobs if previous jobs exist based on start panel fields completed successfully.");
                _ = MessageBox.Show(
                    "Missing current jobs inserted successfully if previous jobs existed.",
                    "Insert Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 11 process to insert missing current jobs if previous jobs exist based on start panel fields", ex);
                _ = MessageBox.Show(
                    "Error inserting missing current jobs: " + ex.Message,
                    "Insert Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 11 process to insert missing current jobs if previous jobs exist based on start panel fields ended.");
            }
        }

        private void InsertBothJobsIfMissing(
            CheckBox chkBoxCurr,
            CheckBox chkBoxPrev,
            TextBox txtCpos,
            TextBox txtPPos,
            TextBox txtCurrSoNum,
            TextBox txtPrevSOnum,
            TextBox txtCurrDie,
            TextBox txtPrevDie,
            TextBox txtCurrQty,
            TextBox txtPrevQty,
            int pressNum) {
            if (chkBoxCurr.Checked || chkBoxPrev.Checked)
            {
                return;
            }

            txtPPos.Text = "1";
            txtCpos.Text = "2";

            if (!int.TryParse(txtPrevQty.Text.Trim(), out int prevQty) ||
                !int.TryParse(txtCurrQty.Text.Trim(), out int currQty))
            {
                return;
            }

            bool prevInserted = _stackPlanLookupService.InsertJobIfMissing(
                new StackPlanJobInsertRequest
                {
                    SoNum = txtPrevSOnum.Text.Trim(),
                    Die = txtPrevDie.Text.Trim(),
                    Quantity = prevQty,
                    ProductionOrder = 1,
                    PressNum = pressNum
                });

            bool currInserted = _stackPlanLookupService.InsertJobIfMissing(
                new StackPlanJobInsertRequest
                {
                    SoNum = txtCurrSoNum.Text.Trim(),
                    Die = txtCurrDie.Text.Trim(),
                    Quantity = currQty,
                    ProductionOrder = 2,
                    PressNum = pressNum
                });

            if (prevInserted)
            {
                chkBoxPrev.Checked = true;
            }

            if (currInserted)
            {
                chkBoxCurr.Checked = true;
            }
        }

        private async Task Button12Async() {
            try
            {
                _logger.Info("Inserting both current and previous jobs if both are missing based on start panel fields.");


                await RunOnUiThreadAsync(() =>
                {
                    InsertBothJobsIfMissing(
                        chkboxCStackplan1, chkboxPStackplan1,
                        txtCpos1, txtPpos1,
                        txtCurrJ1, txtPrevJ1,
                        txtDie1, txtdieP1,
                        txtCsawQTY1, txtPsawQTY1,
                        1);

                    InsertBothJobsIfMissing(
                        chkboxCStackplan2, chkboxPStackplan2,
                        txtCpos2, txtPpos2,
                        txtCurrJ2, txtPrevJ2,
                        txtDie2, txtdieP2,
                        txtCsawQTY2, txtPsawQTY2,
                        2);
                });

                await BtnStartP2Async();

                _logger.Info("Finished inserting both current and previous jobs if both are missing based on start panel fields.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while inserting both current and previous jobs if both are missing based on start panel fields", ex);
                _ = MessageBox.Show(
                    "Error inserting missing jobs: " + ex.Message,
                    "Insert Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to insert both current and previous jobs if both are missing based on start panel fields.");
            }


        }

        private void button12_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 12 clicked to insert both current and previous jobs if both are missing based on start panel fields.");
                _ = Button12Async();
                _logger.Info("Button 12 process to insert both current and previous jobs if both are missing based on start panel fields completed successfully.");
                _ = MessageBox.Show(
                    "Missing jobs inserted successfully if both were missing.",
                    "Insert Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 12 process to insert both current and previous jobs if both are missing based on start panel fields", ex);
                _ = MessageBox.Show(
                    "Error inserting missing jobs: " + ex.Message,
                    "Insert Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 12 process to insert both current and previous jobs if both are missing based on start panel fields ended.");
            }
        }

        private async Task Button13Async() {
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                _logger.Info("Loading basket and layer identifiers for both presses.");

                await Helper.LoadBasketValueToTextBoxAsync(_basketLookupService.GetLastBasketId, "SAE01PRESS01", txtLbasketC1);
                await Helper.LoadBasketValueToTextBoxAsync(_basketLookupService.GetLastBasketId, "SAE01PRESS02", txtLbasketC2);

                await Helper.LoadBasketValueToTextBoxAsync(_basketLookupService.GetLastCompletedBasketId, "SAE01PRESS01", txtLbasketP1);
                await Helper.LoadBasketValueToTextBoxAsync(_basketLookupService.GetLastCompletedBasketId, "SAE01PRESS02", txtLbasketP2);

                await Helper.LoadBasketValueToTextBoxAsync(_basketLookupService.GetLastCompletedBasketLayerId, "SAE01PRESS01", txtLayerIDP1);
                await Helper.LoadBasketValueToTextBoxAsync(_basketLookupService.GetLastCompletedBasketLayerId, "SAE01PRESS02", txtLayerIDP2);

                await Helper.LoadBasketValueToTextBoxAsync(_basketLookupService.GetLastBasketLayerId, "SAE01PRESS01", txtLayerIDC1);
                await Helper.LoadBasketValueToTextBoxAsync(_basketLookupService.GetLastBasketLayerId, "SAE01PRESS02", txtLayerIDC2);


            }
            catch (Exception ex)
            {
                _logger.Error("Error while loading basket and layer identifiers.", ex);

                _ = MessageBox.Show(
                    "Error loading basket/layer information: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished loading basket and layer identifiers for both presses.");
                Cursor.Current = Cursors.Default;
            }

        }

        private void button13_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 13 clicked to load basket and layer identifiers for both presses.");
                _ = Button13Async();
                _ = MessageBox.Show(
                    "Basket and layer information loaded successfully.",
                    "Load Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("Button 13 process to load basket and layer identifiers for both presses completed successfully.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 13 process to load basket and layer identifiers for both presses", ex);
                _ = MessageBox.Show(
                    "Error loading basket/layer information: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 13 process to load basket and layer identifiers for both presses ended.");
            }
        }

        private void UpdateProductionFromBasket(
            string pressServerName,
            TextBox txtLbasketC,
            TextBox txtLbasketP,
            TextBox txtPrevJ,
            TextBox txtDieP,
            TextBox txtPpos,
            int pressNum,
            TextBox txtLayerId) {
            try
            {
                _basketStatusService.UpdateProductionFromBasket(
                    new ProductionFromBasketRequest
                    {
                        PressServerName = pressServerName,
                        CurrentBasketText = txtLbasketC.Text,
                        PreviousBasketText = txtLbasketP.Text,
                        PreviousSoNum = txtPrevJ.Text,
                        PreviousDieText = txtDieP.Text,
                        PreviousPositionText = txtPpos.Text,
                        LayerIdText = txtLayerId.Text,
                        PressNum = pressNum
                    });
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error updating production from basket: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private Task Button14Async() {
            try
            {
                _logger.Info("Updating previous production rows from basket information.");

                UpdateProductionFromBasket(
                    "SAE01PRESS01",
                    txtLbasketC1,
                    txtLbasketP1,
                    txtPrevJ1,
                    txtdieP1,
                    txtPpos1,
                    1,
                    txtLayerIDP1);

                UpdateProductionFromBasket(
                    "SAE01PRESS02",
                    txtLbasketC2,
                    txtLbasketP2,
                    txtPrevJ2,
                    txtdieP2,
                    txtPpos2,
                    2,
                    txtLayerIDP2);

                _logger.Info("Finished updating previous production rows from basket information.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating previous production rows from basket information.", ex);

                _ = MessageBox.Show(
                    "Error updating production from basket: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            return Task.CompletedTask;
        }

        private void button14_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 14 clicked to update previous production rows from basket information.");
                _ = Button14Async();
                _ = MessageBox.Show(
                    "Previous production rows updated successfully from basket information where applicable.",
                    "Update Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("Button 14 process to update previous production rows from basket information completed successfully.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 14 process to update previous production rows from basket information", ex);
                _ = MessageBox.Show(
                    "Error updating production from basket: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 14 process to update previous production rows from basket information ended.");
            }
        }
        private void UpdateCurrentBasketShiftStatus(
             TextBox txtLbasketC,
             TextBox txtLbasketP,
             TextBox txtCurrJ,
             TextBox txtDie,
             TextBox txtCpos,
             int pressNum,
             TextBox txtLayerId,
             string pressServerName) {
            try
            {
                _basketStatusService.UpdateCurrentBasketShiftStatus(
                    new CurrentBasketShiftStatusRequest
                    {
                        PressServerName = pressServerName,
                        CurrentBasketText = txtLbasketC.Text,
                        PreviousBasketText = txtLbasketP.Text,
                        CurrentSoNum = txtCurrJ.Text,
                        DieText = txtDie.Text,
                        CurrentPositionText = txtCpos.Text,
                        LayerIdText = txtLayerId.Text,
                        PressNum = pressNum
                    });
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error updating basket shift status: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private Task Button15Async() {
            try
            {
                _logger.Info("Updating current job statuses based on current basket information from start panel fields.");
                Cursor.Current = Cursors.WaitCursor;

                UpdateCurrentBasketShiftStatus(
                    txtLbasketC1,
                    txtLbasketP1,
                    txtCurrJ1,
                    txtDie1,
                    txtCpos1,
                    1,
                    txtLayerIDC1,
                    "SAE01PRESS01");

                UpdateCurrentBasketShiftStatus(
                    txtLbasketC2,
                    txtLbasketP2,
                    txtCurrJ2,
                    txtDie2,
                    txtCpos2,
                    2,
                    txtLayerIDC2,
                    "SAE01PRESS02");

                _ = RefreshStartPanelAsync();
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating current job statuses based on current basket information from start panel fields", ex);

                _ = MessageBox.Show(
                    "Error updating current job statuses: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to update current job statuses based on current basket information from start panel fields.");
                Cursor.Current = Cursors.Default;
            }

            return Task.CompletedTask;
        }

        private void button15_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 15 clicked to update current job statuses based on current basket information from start panel fields.");
                _ = Button15Async();
                _logger.Info("Button 15 process to update current job statuses based on current basket information from start panel fields completed successfully.");
                _ = MessageBox.Show(
                    "Current job statuses updated successfully based on current basket information where applicable.",
                    "Update Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 15 process to update current job statuses based on current basket information from start panel fields", ex);
                _ = MessageBox.Show(
                    "Error updating current job statuses: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Button 15 process to update current job statuses based on current basket information from start panel fields ended.");
            }
        }

        private Task Button16Async() {
            try
            {
                _logger.Info("Marking user for update.");
                _userUpdateService.MarkUserForUpdate("admin");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while marking user for update", ex);

                _ = MessageBox.Show(
                    "Error marking user for update: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to mark user for update.");
            }

            return Task.CompletedTask;
        }

        private void button16_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 16 clicked to mark user for update.");
                _ = Button16Async();
                _logger.Info("Button 16 process to mark user for update completed successfully.");
                _ = MessageBox.Show(
                    "User marked for update successfully.",
                    "Update Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error during button 16 process to mark user for update", ex);
            }
            finally
            {
                _logger.Info("Button 16 process to mark user for update ended.");
            }
        }

        private void button17_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Running load button 17 async process.");
                _ = RunLoadButton17Async();
                _logger.Info("Finished starting load button 17 async process.");
                _ = MessageBox.Show(
                    "Load process started. Please wait a few moments and check the log for progress.",
                    "Process Started",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting load button 17 async process", ex);
                _ = MessageBox.Show(
                    "Error starting load process: " + ex.Message,
                    "Process Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start load button 17 async process.");
            }
        }

        private Task Button18Async() {
            try
            {
                _logger.Info("Loading SAW job data for both presses based on start panel fields.");
                LoadSawPanelData();
                _logger.Info("Finished loading SAW job data for both presses based on start panel fields.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while loading SAW job data for both presses based on start panel fields", ex);

                _ = MessageBox.Show(
                    "Error loading SAW job data: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to load SAW job data for both presses based on start panel fields.");
            }

            return Task.CompletedTask;
        }

        private void button18_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 18 clicked to load SAW job data for both presses based on start panel fields.");
                _ = Button18Async();
                _ = MessageBox.Show(
                    "SAW job data load process started. Please wait a few moments and check the log for progress.",
                    "Process Started",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("Button 18 process to load SAW job data for both presses based on start panel fields initiated successfully.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting load button 18 async process", ex);
                _ = MessageBox.Show(
                    "Error starting load process: " + ex.Message,
                    "Process Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start load button 18 async process.");
            }
        }
        private async void AutoRunTimer_Tick(object sender, EventArgs e) {
            try
            {
                _logger.Info("************************");
                _logger.Info("Auto-run timer ticked. Checking database availability before running auto-run workflow.");
                await Task.Run(Button19Async);
                _logger.Info("Finished auto-run workflow triggered by timer tick.");
                _logger.Info("************************");
            }
            catch (Exception ex)
            {
                _logger.Error("Error during auto-run workflow triggered by timer tick", ex);
                _ = MessageBox.Show(
                    "Error during auto-run: " + ex.Message,
                    "Auto-run Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {

                _logger.Info("Finished attempt to run auto-run workflow triggered by timer tick.");
            }
        }


        private static async Task<bool> IsDatabaseAvailableAsync(string connectionString) {
            try
            {
                using SqlConnection conn = new(connectionString);
                conn.ConnectionString += ";Connect Timeout=3;";
                await conn.OpenAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }
        private async Task<bool> AreAllDatabasesAvailableAsync() {
            return await IsDatabaseAvailableAsync(_settings.Edw.RawConnectionString) && await IsDatabaseAvailableAsync(_settings.StackPlan.RawConnectionString) && await IsDatabaseAvailableAsync(_settings.StackPlan.RawConnectionString);
        }

        private async void Button19Async() {
            try
            {
                _autoRunCts?.Cancel();
                _autoRunCts?.Dispose();
                _autoRunCts = new CancellationTokenSource();
                _logger.Info("Checking database availability before starting manual auto-run.");
                await RunAutoWorkflowAsync(_autoRunCts.Token);
                _logger.Info("Finished manual auto-run workflow.");
            }
            catch (OperationCanceledException)
            {
                _logger.Info("Manual auto-run was cancelled.");
            }
            catch (Exception ex)
            {
                _logger.Error("Manual auto-run failed.", ex);
                _ = MessageBox.Show(
                    "Run failed: " + ex.Message,
                    "Run Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _autoRunCts?.Cancel();
                _logger.Info("Finished attempt to run manual auto-run workflow.");
            }
        }



        private async void button19_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting manual auto-run.");
                Button19Async();
                _logger.Info("Finished starting manual auto-run.");
                _ = MessageBox.Show(
                    "Manual auto-run has been started. Please wait for it to complete.",
                    "Auto-run Started",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting manual auto-run", ex);
                _ = MessageBox.Show(
                    "Error starting auto-run: " + ex.Message,
                    "Auto-run Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start manual auto-run.");
            }

        }
        private void LoadTemperFromEpicsProduction(TextBox txtDie, TextBox txtSonum, int pressNum, TextBox txtTemperOut) {
            string die = txtDie.Text.Trim();
            string soNum = txtSonum.Text.Trim();

            if (string.IsNullOrWhiteSpace(die) || string.IsNullOrWhiteSpace(soNum))
            {
                txtTemperOut.Text = string.Empty;
                return;
            }

            txtTemperOut.Text = _stackPlanLookupService.GetTemper(die, soNum, pressNum) ?? string.Empty;
        }

        private async Task Button20Async() {
            try
            {
                await RunOnUiThreadAsync(() =>
                {
                    LoadTemperFromEpicsProduction(txtDie1, txtCurrJ1, 1, txtTemperC1);
                    LoadTemperFromEpicsProduction(txtdieP1, txtPrevJ1, 1, txtTemperP1);
                    LoadTemperFromEpicsProduction(txtDie2, txtCurrJ2, 2, txtTemperC2);
                    LoadTemperFromEpicsProduction(txtdieP2, txtPrevJ2, 2, txtTemperP2);
                });
            }
            catch (Exception ex)
            {
                _logger.Error("Error while loading temper information from epicsProduction", ex);
                _ = MessageBox.Show(
                    "Error loading temper information: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to load temper information from epicsProduction.");
            }

        }

        private void button20_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to load temper information from epicsProduction for current jobs of both presses.");
                _ = Button20Async();
                _ = MessageBox.Show(
                    "Temper information load initiated. Please check the log for progress and results.",
                    "Load Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("Finished starting temper information load from epicsProduction for current jobs of both presses.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to load temper information from epicsProduction for current jobs of both presses", ex);
                _ = MessageBox.Show(
                    "Error starting temper information load: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start loading temper information from epicsProduction for current jobs of both presses.");
            }
        }
        private void UpdateTemperForCurrentJob(
          string pressServerName,
          int pressNum,
          TextBox txtSonum,
          TextBox txtDie,
          TextBox txtTemperOutput) {
            string soNum = txtSonum.Text.Trim();
            string die = txtDie.Text.Trim();

            if (string.IsNullOrWhiteSpace(soNum) || string.IsNullOrWhiteSpace(die))
            {
                txtTemperOutput.Text = string.Empty;
                return;
            }

            string temperName = _workOrderLookupService.GetTemperName(soNum, pressServerName) ?? string.Empty;
            txtTemperOutput.Text = temperName;

            if (!string.IsNullOrWhiteSpace(temperName))
            {
                _stackPlanLookupService.UpdateTemper(temperName, soNum, die, pressNum);
            }
        }

        private async Task Button22Async() {
            try
            {
                await RunOnUiThreadAsync(() =>
                {

                    _logger.Info("Updating temper information for current jobs of both presses based on start panel fields.");
                    if (chkboxCStackplan2.Checked)
                    {
                        UpdateTemperForCurrentJob("SAE01PRESS02", 2, txtCurrJ2, txtDie2, txtTemperC2);
                    }

                    if (chkboxPStackplan2.Checked)
                    {
                        UpdateTemperForCurrentJob("SAE01PRESS02", 2, txtPrevJ2, txtdieP2, txtTemperP2);
                    }

                    if (chkboxCStackplan1.Checked)
                    {
                        UpdateTemperForCurrentJob("SAE01PRESS01", 1, txtCurrJ1, txtDie1, txtTemperC1);
                    }

                    if (chkboxPStackplan1.Checked)
                    {
                        UpdateTemperForCurrentJob("SAE01PRESS01", 1, txtPrevJ1, txtdieP1, txtTemperP1);
                    }

                    _logger.Info("Finished updating temper information for current jobs of both presses based on start panel fields.");
                });
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating temper information for current jobs of both presses based on start panel fields", ex);
                _ = MessageBox.Show(
                    "Error updating temper information: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to update temper information for current jobs of both presses based on start panel fields.");

            }


        }


        private void button22_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update temper information for current jobs of both presses based on start panel fields.");
                _ = Button20Async();
                _ = MessageBox.Show(
                    "Temper information update initiated. Please check the log for progress and results.",
                    "Update Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("Finished starting temper information update for current jobs of both presses based on start panel fields.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update temper information for current jobs of both presses based on start panel fields", ex);
                _ = MessageBox.Show(
                    "Error starting temper information update: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating temper information for current jobs of both presses based on start panel fields.");
            }
        }

        private void UpdateOnNextBasketBasedOnTemperGroup(
             string currentSoNum,
             string previousSoNum,
             string die,
             int pressNum,
             string currentTemper,
             string previousTemper) {
            try
            {
                _stackPlanLookupService.UpdateOnNextBasketBasedOnTemperGroup(
                    currentSoNum,
                    previousSoNum,
                    die,
                    pressNum,
                    currentTemper,
                    previousTemper);
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error updating onNextBasket: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private Task Button21Async() {
            try
            {
                _logger.Info("Updating onNextBasket values based on temper groups for current jobs of both presses.");

                if (chkboxCStackplan2.Checked)
                {
                    UpdateOnNextBasketBasedOnTemperGroup(
                        txtCurrJ2.Text.Trim(),
                        txtPrevJ2.Text.Trim(),
                        txtDie2.Text.Trim(),
                        2,
                        txtTemperC2.Text.Trim(),
                        txtTemperP2.Text.Trim());
                }

                if (chkboxCStackplan1.Checked)
                {
                    UpdateOnNextBasketBasedOnTemperGroup(
                        txtCurrJ1.Text.Trim(),
                        txtPrevJ1.Text.Trim(),
                        txtDie1.Text.Trim(),
                        1,
                        txtTemperC1.Text.Trim(),
                        txtTemperP1.Text.Trim());
                }
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating onNextBasket based on temper groups", ex);

                _ = MessageBox.Show(
                    "Error updating onNextBasket: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to update onNextBasket based on temper groups.");
            }
            return Task.CompletedTask;
        }

        private void button21_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update onNextBasket values based on temper groups for current jobs of both presses.");
                _ = Button21Async();
                _logger.Info("Finished starting update of onNextBasket values based on temper groups for current jobs of both presses.");
                _ = MessageBox.Show(
                    "Update of onNextBasket values based on temper groups initiated. Please check the log for progress and results.",
                    "Update Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update onNextBasket values based on temper groups for current jobs of both presses", ex);
                _ = MessageBox.Show(
                    "Error starting update of onNextBasket: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating onNextBasket values based on temper groups for current jobs of both presses.");
            }
        }

        private Task Button23Async() {
            try
            {
                _logger.Info("Resetting current job statuses if needed.");

                _statusUpdateService.ResetStatusIfNeeded(
                    chkboxCStackplan1.Checked,
                    txtCurrJ1.Text,
                    txtDie1.Text,
                    1);

                _statusUpdateService.ResetStatusIfNeeded(
                    chkboxCStackplan2.Checked,
                    txtCurrJ2.Text,
                    txtDie2.Text,
                    2);

                _logger.Info("Finished resetting current job statuses if needed.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while resetting current job statuses.", ex);

                _ = MessageBox.Show(
                    "Error resetting status: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            return Task.CompletedTask;
        }

        private void button23_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to reset current job statuses if needed based on start panel fields.");
                _ = Button23Async();
                _logger.Info("Finished starting process to reset current job statuses if needed based on start panel fields.");
                _ = MessageBox.Show(
                    "Reset status process initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to reset current job statuses if needed based on start panel fields", ex);
                _ = MessageBox.Show(
                    "Error starting reset status process: " + ex.Message,
                    "Process Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start resetting current job statuses if needed based on start panel fields.");
            }
        }
        private void LoadExtrusionData(
            string serverName,
            TextBox txtSoNum,
            TextBox txtDie,
            TextBox txtQty,
            TextBox txtTemper) {
            try
            {
                ExtrusionJobInfo job = _extrusionLookupService.GetLatestStartedExtrusionJob(serverName);

                if (!job.HasData)
                {
                    txtSoNum.Text = string.Empty;
                    txtDie.Text = string.Empty;
                    txtQty.Text = string.Empty;
                    txtTemper.Text = string.Empty;
                    return;
                }

                txtSoNum.Text = job.SoNum ?? string.Empty;
                txtDie.Text = job.DieName ?? string.Empty;
                txtQty.Text = job.Quantity ?? string.Empty;
                txtTemper.Text = job.TemperName ?? string.Empty;
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error loading extrusion data: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private async Task Button24Async() {
            try
            {
                await RunOnUiThreadAsync(() =>
                {
                    _logger.Info("Loading extrusion data for both presses and updating production orders and EPOS values based on start panel fields.");

                    LoadExtrusionData("SAE01PRESS02", txtExtJ2, txtdieE2, txtTqtyE2, txtTemperE2);
                    LoadExtrusionData("SAE01PRESS01", txtExtJ1, txtdieE1, txtTqtyE1, txtTemperE1);

                    _ = UpdateProductionOrder(txtdieE1, txtExtJ1, 1, txtEpos1, chkboxEStackplan1);
                    _ = UpdateProductionOrder(txtdieE2, txtExtJ2, 2, txtEpos2, chkboxEStackplan2);

                    Helper.UpdateEpos(txtCurrJ2, txtExtJ2, txtDie2, txtdieE2, txtEpos2, txtCpos2);
                    Helper.UpdateEpos(txtCurrJ1, txtExtJ1, txtDie1, txtdieE1, txtEpos1, txtCpos1);
                });
            }
            catch (Exception ex)
            {
                _logger.Error("Error while loading extrusion data and updating production orders", ex);

                _ = MessageBox.Show(
                    "Error loading extrusion data or updating production orders: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to load extrusion data and update production orders.");
            }


        }

        private void button24_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to load extrusion data for both presses and update production orders based on start panel fields.");
                _ = Button24Async();
                _logger.Info("Finished starting process to load extrusion data for both presses and update production orders based on start panel fields.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to load extrusion data and update production orders", ex);
                _ = MessageBox.Show(
                    "Error starting process: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start loading extrusion data and updating production orders.");
            }
        }

        private void UpdateOrInsertEpicsProduction2(
              string sonum,
              string die,
              int totalQty,
              int productionOrder,
              int pressNum,
              string temper) {
            try
            {
                _stackPlanLookupService.UpdateOrInsertExtrusionJob(
                    new ExtrusionUpsertRequest
                    {
                        SoNum = sonum,
                        Die = die,
                        TotalQuantity = totalQty,
                        ProductionOrder = productionOrder,
                        PressNum = pressNum,
                        Temper = temper
                    });
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error updating or inserting extrusion job: " + ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void UpsertExtrusionJobsFromPanel() {
            string soNum2 = txtExtJ2.Text.Trim();
            if (!string.IsNullOrWhiteSpace(soNum2))
            {
                UpdateOrInsertEpicsProduction2(
                    soNum2,
                    txtdieE2.Text.Trim(),
                    int.TryParse(txtTqtyE2.Text.Trim(), out int totalQty2) ? totalQty2 : 0,
                    int.TryParse(txtEpos2.Text.Trim(), out int productionOrder2) ? productionOrder2 : 0,
                    2,
                    txtTemperE2.Text.Trim());
            }

            string soNum1 = txtExtJ1.Text.Trim();
            if (!string.IsNullOrWhiteSpace(soNum1))
            {
                UpdateOrInsertEpicsProduction2(
                    soNum1,
                    txtdieE1.Text.Trim(),
                    int.TryParse(txtTqtyE1.Text.Trim(), out int totalQty1) ? totalQty1 : 0,
                    int.TryParse(txtEpos1.Text.Trim(), out int productionOrder1) ? productionOrder1 : 0,
                    1,
                    txtTemperE1.Text.Trim());
            }
        }

        private Task Button25Async() {
            try
            {
                _logger.Info("Updating or inserting records into epicsProduction2 for both presses based on extrusion data from start panel fields.");
                UpsertExtrusionJobsFromPanel();
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating or inserting into epicsProduction2", ex);

                _ = MessageBox.Show(
                    "Error updating/inserting production data: " + ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to update or insert into epicsProduction2.");
            }
            return Task.CompletedTask;
        }

        private void button25_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update or insert records into epicsProduction2 for both presses based on extrusion data from start panel fields.");
                _ = Button25Async();
                _logger.Info("Finished starting process to update or insert records into epicsProduction2 for both presses based on extrusion data from start panel fields.");
                _ = MessageBox.Show(
                    "Process to update or insert production data has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update or insert into epicsProduction2", ex);
                _ = MessageBox.Show(
                    "Error starting process to update/insert production data: " + ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating or inserting records into epicsProduction2.");

            }
        }


        private void UpdateTotalQuantityIfLess(
            TextBox txtTqtyC,
            TextBox txtCsawQty,
            TextBox txtCurrJ,
            TextBox txtDie,
            int pressNum) {
            try
            {
                bool updated = _stackPlanLookupService.UpdateTotalQuantityIfLessThanSaw(
                    txtTqtyC.Text,
                    txtCsawQty.Text,
                    txtCurrJ.Text,
                    txtDie.Text,
                    pressNum);

                if (updated && int.TryParse(txtCsawQty.Text.Trim(), out int sawQty))
                {
                    txtTqtyC.Text = sawQty.ToString();
                }
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error updating total quantity: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private Task Button26Async() {

            try
            {
                _logger.Info("Updating total quantity in epicsProduction2 if less than SAW quantity for current jobs of both presses based on start panel fields.");

                UpdateTotalQuantityIfLess(txtTqtyC1, txtCsawQTY1, txtCurrJ1, txtDie1, 1);
                UpdateTotalQuantityIfLess(txtTqtyC2, txtCsawQTY2, txtCurrJ2, txtDie2, 2);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating total quantity in epicsProduction2", ex);

                _ = MessageBox.Show(
                    "Error updating total quantity: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to update total quantity in epicsProduction2.");
            }
            return Task.CompletedTask;
        }
        private void button26_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update total quantity in epicsProduction2 if less than SAW quantity for current jobs of both presses based on start panel fields.");
                _ = Button26Async();
                _logger.Info("Finished starting process to update total quantity in epicsProduction2 based on start panel fields.");
                _ = MessageBox.Show(
                    "Process to update total quantity has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update total quantity in epicsProduction2", ex);
                _ = MessageBox.Show(
                    "Error starting process to update total quantity: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating total quantity in epicsProduction2.");
            }
        }

        private void button27_Click(object sender, EventArgs e) {
            RunLoadStepButton27();
        }

        private Task Button28Async() {
            try
            {
                _logger.Info("Applying die updates to profileCode.");

                string die1 = txtDie1.Text.Trim();
                string die2 = txtDie2.Text.Trim();

                if (string.IsNullOrEmpty(die1) && string.IsNullOrEmpty(die2))
                {
                    return Task.CompletedTask;
                }

                _profileCodeUpdateService.ApplyDieUpdates(die1, die2);

                _logger.Info("Finished applying die updates to profileCode.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while applying die updates to profileCode", ex);

                _ = MessageBox.Show(
                    "Error applying die updates: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            return Task.CompletedTask;
        }

        private void button28_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to apply die updates to profileCode based on start panel fields.");
                _ = Button28Async();
                _logger.Info("Finished starting process to apply die updates to profileCode based on start panel fields.");
                _ = MessageBox.Show(
                    "Process to apply die updates has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to apply die updates to profileCode", ex);
                _ = MessageBox.Show(
                    "Error starting process to apply die updates: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start applying die updates to profileCode.");
            }
        }



        private Task Button29Async() {

            try
            {
                _logger.Info("Updating production statuses from start panel values.");

                _statusUpdateService.UpdateStatusIfNeeded(1, txtPpos1.Text);
                _statusUpdateService.UpdateStatusIfNeeded(2, txtPpos2.Text);

                _statusUpdateService.UpdateStatusForProductionOrder(1, txtCpos1.Text);
                _statusUpdateService.UpdateStatusForProductionOrder(2, txtCpos2.Text);

                _statusUpdateService.UpdateStatusIfLastBasketEmpty(1, txtPrevJ1.Text, txtdieP1.Text, txtLbasketP1.Text);
                _statusUpdateService.UpdateStatusIfLastBasketEmpty(2, txtPrevJ2.Text, txtdieP2.Text, txtLbasketP2.Text);

                _logger.Info("Finished updating production statuses from start panel values.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating production statuses from start panel values.", ex);

                _ = MessageBox.Show(
                    "Error updating statuses: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            return Task.CompletedTask;
        }

        private void button29_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update production statuses based on start panel values.");
                _ = Button29Async();
                _logger.Info("Finished starting process to update production statuses based on start panel values.");
                _ = MessageBox.Show(
                    "Process to update production statuses has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update production statuses based on start panel values.", ex);
                _ = MessageBox.Show(
                    "Error starting process to update production statuses: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating production statuses based on start panel values.");
            }
        }

        private void UpdateProductionOrders(int pressNum, string productionOrder, string soNum, string die) {
            try
            {
                _productionOrderAdjustmentService.ShiftMatchingProductionOrdersUp(
                    pressNum,
                    productionOrder,
                    soNum,
                    die);
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error updating production orders: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private Task Button31Async() {
            try
            {
                _logger.Info("Updating production orders for extrusion rows.");

                UpdateProductionOrders(
                    2,
                    txtEpos2.Text,
                    txtExtJ2.Text,
                    txtdieE2.Text);

                UpdateProductionOrders(
                    1,
                    txtEpos1.Text,
                    txtExtJ1.Text,
                    txtdieE1.Text);

                _logger.Info("Finished updating production orders for extrusion rows.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating production orders for extrusion rows.", ex);

                _ = MessageBox.Show(
                    "Error updating production orders: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            return Task.CompletedTask;
        }

        private void button31_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update production orders for extrusion rows based on start panel fields.");
                _ = Button31Async();
                _logger.Info("Finished starting process to update production orders for extrusion rows based on start panel fields.");
                _ = MessageBox.Show(
                    "Process to update production orders for extrusion rows has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update production orders for extrusion rows.", ex);
                _ = MessageBox.Show(
                    "Error starting process to update production orders: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating production orders for extrusion rows.");
            }
        }

        private void button32_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to run load step for current jobs based on start panel fields.");
                _ = RunLoadStepButton32();
                _logger.Info("Finished starting load step for current jobs based on start panel fields.");
                _ = MessageBox.Show(
                    "Load step for current jobs has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting load step for current jobs based on start panel fields.", ex);
                _ = MessageBox.Show(
                    "Error starting load step: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start load step for current jobs based on start panel fields.");
            }
        }
        private void UpdateLengthForSoNum(string linkedServerName, TextBox txtCurrJ) {
            try
            {
                _lengthUpdateService.UpdateLengthForSoNum(
                    linkedServerName,
                    txtCurrJ.Text);
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error updating length: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private Task Button33Async() {
            try
            {
                _logger.Info("Updating lengths for current StackPlan jobs.");

                if (chkboxCStackplan2.Checked)
                {
                    UpdateLengthForSoNum("SAE01PRESS02", txtCurrJ2);
                }

                if (chkboxCStackplan1.Checked)
                {
                    UpdateLengthForSoNum("SAE01PRESS01", txtCurrJ1);
                }

                _logger.Info("Finished updating lengths for current StackPlan jobs.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating lengths for current StackPlan jobs.", ex);

                _ = MessageBox.Show(
                    "Error updating lengths: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            return Task.CompletedTask;
        }

        private void button33_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update lengths for current StackPlan jobs based on start panel fields.");
                _ = Button33Async();
                _ = MessageBox.Show(
                    "Process to update lengths has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("Finished starting process to update lengths for current StackPlan jobs based on start panel fields.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update lengths for current StackPlan jobs based on start panel fields.", ex);
                _ = MessageBox.Show(
                    "Error starting process to update lengths: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating lengths for current StackPlan jobs based on start panel fields.");
            }
        }
        private async Task ClearPressListBoxAsync(int pressNum) {
            await RunOnUiThreadAsync(() =>
            {
                if (pressNum == 1)
                {
                    Lbpress1.Items.Clear();
                }
                else if (pressNum == 2)
                {
                    Lbpress2.Items.Clear();
                }
            });
        }

        private async Task UpdatePressListBoxWithSumPcsByLayerAsync(
            string pressServerName,
            TextBox txtBasketCurrent,
            TextBox txtLayerId,
            ListBox targetListBox) {
            await RunOnUiThreadAsync(() =>
            {
                try
                {
                    IReadOnlyList<LayerPcsSummary> pcsByLayer = _layerLookupService.GetLayerPcsSums(
                        pressServerName,
                        txtBasketCurrent.Text,
                        txtLayerId.Text);

                    targetListBox.Items.Clear();

                    if (pcsByLayer.Count == 0)
                    {
                        _ = targetListBox.Items.Add("No PCS data found.");
                        return;
                    }

                    foreach (LayerPcsSummary item in pcsByLayer)
                    {
                        _ = targetListBox.Items.Add($"L={item.Layer}: T= {item.SumPcs}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error("Error while updating press list box with PCS sums by layer", ex);
                    _ = MessageBox.Show(
                        "Error loading layer PCS data: " + ex.Message,
                        "Load Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            });
        }

        private Task Button34Async() {

            try
            {
                _logger.Info("Refreshing press list boxes with PCS totals by layer.");

                _ = ClearPressListBoxAsync(1);
                _ = ClearPressListBoxAsync(2);

                _ = UpdatePressListBoxWithSumPcsByLayerAsync("SAE01PRESS01", txtLbasketC1, txtLayerIDC1, Lbpress1);
                _ = UpdatePressListBoxWithSumPcsByLayerAsync("SAE01PRESS02", txtLbasketC2, txtLayerIDC2, Lbpress2);

                _logger.Info("Finished refreshing press list boxes with PCS totals by layer.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while refreshing press list boxes with PCS totals by layer.", ex);

                _ = MessageBox.Show(
                    "Error refreshing press lists: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            return Task.CompletedTask;
        }

        private void button34_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update layer PCS summaries in list boxes based on start panel fields.");
                _ = Button34Async();
                _logger.Info("Finished starting process to update layer PCS summaries in list boxes based on start panel fields.");
                _ = MessageBox.Show(
                    "Process to update layer PCS summaries has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update layer PCS summaries in list boxes based on start panel fields.", ex);
                _ = MessageBox.Show(
                    "Error starting process to update layer PCS summaries: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating layer PCS summaries in list boxes based on start panel fields.");
            }
        }

        private Task Button35Async() {
            try
            {
                _logger.Info("Starting layer summary sync for current press rows.");

                if (!string.IsNullOrWhiteSpace(txtLayerIDC1.Text) &&
                    int.TryParse(txtDie1.Text.Trim(), out int dieNumber1) &&
                    int.TryParse(txtLayerIDC1.Text.Trim(), out int sawJobId1))
                {
                    _layerSummarySyncService.SyncPressData(
                        new LayerSummarySyncRequest
                        {
                            PressNum = 1,
                            CurrentSoNum = txtCurrJ1.Text.Trim(),
                            CurrentDieNumber = dieNumber1,
                            SawJobId = sawJobId1
                        });
                }

                if (!string.IsNullOrWhiteSpace(txtLayerIDC2.Text) &&
                    int.TryParse(txtDie2.Text.Trim(), out int dieNumber2) &&
                    int.TryParse(txtLayerIDC2.Text.Trim(), out int sawJobId2))
                {
                    _layerSummarySyncService.SyncPressData(
                        new LayerSummarySyncRequest
                        {
                            PressNum = 2,
                            CurrentSoNum = txtCurrJ2.Text.Trim(),
                            CurrentDieNumber = dieNumber2,
                            SawJobId = sawJobId2
                        });
                }

                _logger.Info("Finished layer summary sync for current press rows.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while syncing layer summary rows.", ex);

                _ = MessageBox.Show(
                    "Error syncing press data: " + ex.Message,
                    "Sync Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            return Task.CompletedTask;
        }

        private void button35_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to sync layer summary for current press rows based on start panel fields.");
                _ = Button35Async();
                _logger.Info("Finished starting process to sync layer summary for current press rows based on start panel fields.");
                _ = MessageBox.Show(
                    "Process to sync layer summary has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to sync layer summary for current press rows based on start panel fields.", ex);
                _ = MessageBox.Show(
                    "Error starting process to sync layer summary: " + ex.Message,
                    "Sync Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start syncing layer summary for current press rows based on start panel fields.");
            }
        }
        private Task Button36Async() {
            try
            {
                _logger.Info("Updating linear density from die weights.");
                _productionMaintenanceService.UpdateLinearDensityFromDieWeights();
                _logger.Info("Finished updating linear density from die weights.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating linear density from die weights.", ex);

                _ = MessageBox.Show(
                    "Error updating linear density: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            return Task.CompletedTask;
        }

        private void button36_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update linear density from die weights.");
                _ = Button36Async();
                _logger.Info("Finished starting process to update linear density from die weights.");
                _ = MessageBox.Show(
                    "Process to update linear density has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update linear density from die weights.", ex);
                _ = MessageBox.Show(
                    "Error starting process to update linear density: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating linear density from die weights.");

            }
        }

        private Task Button37Async() {
            try
            {
                _logger.Info("Updating total quantity from LayerSummary.");
                _productionMaintenanceService.UpdateTotalQuantityFromLayerSummary();
                _logger.Info("Finished updating total quantity from LayerSummary.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating total quantity from LayerSummary.", ex);

                _ = MessageBox.Show(
                    "Error updating total quantity from LayerSummary: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            return Task.CompletedTask;
        }

        private void button37_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update total quantity from LayerSummary.");
                _ = Button37Async();
                _logger.Info("Finished starting process to update total quantity from LayerSummary.");

            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update total quantity from LayerSummary.", ex);
                _ = MessageBox.Show(
                    "Error starting process to update total quantity from LayerSummary: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating total quantity from LayerSummary.");
            }
        }

        private Task Button38Async() {
            try
            {
                _logger.Info("Updating profile code spacers.");
                _productionMaintenanceService.UpdateProfileCodeSpacers();
                _logger.Info("Finished updating profile code spacers.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating profile code spacers.", ex);

                _ = MessageBox.Show(
                    "Error updating profile code spacers: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            return Task.CompletedTask;

        }

        private void button38_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update profile code spacers.");
                _ = Button38Async();
                _logger.Info("Finished starting process to update profile code spacers.");
                _ = MessageBox.Show(
                    "Process to update profile code spacers has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update profile code spacers.", ex);

                _ = MessageBox.Show(
                    "Error updating profile code spacers: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating profile code spacers.");
            }
        }

        private Task Button39Async() {
            try
            {
                _logger.Info("Updating onNextBasket for long-length rows.");
                _productionMaintenanceService.MarkLongLengthRowsAsOnNextBasket();
                _logger.Info("Finished updating onNextBasket for long-length rows.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating onNextBasket for long-length rows.", ex);

                _ = MessageBox.Show(
                    "Error updating onNextBasket for long-length rows: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            return Task.CompletedTask;

        }

        private void button39_Click(object sender, EventArgs e) {

            try
            {
                _logger.Info("Starting to update onNextBasket for long-length rows.");
                _ = MessageBox.Show(
                    "Process to update onNextBasket for long-length rows has been initiated. Please check the log for progress and results.",
                    "Process Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("Finished starting process to update onNextBasket for long-length rows.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while starting to update onNextBasket for long-length rows.", ex);
                _ = MessageBox.Show(
                    "Error starting process to update onNextBasket for long-length rows: " + ex.Message,
                    "Update Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Finished attempt to start updating onNextBasket for long-length rows.");
            }
        }


        private void SyncPressWorkordersForAllConfiguredServers() {
            _pressWorkOrderSyncService.SyncAllConfiguredPressWorkorders();
        }

        private Task Button40Async() {
            try
            {
                _logger.Info("Starting sync of press workorders for all configured press servers.");
                SyncPressWorkordersForAllConfiguredServers();
                _logger.Info("Finished sync of press workorders for all configured press servers.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while syncing press workorders.", ex);

                _ = MessageBox.Show(
                    "Error syncing press workorders: " + ex.Message,
                    "Sync Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            return Task.CompletedTask;
        }

        private void button40_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting async sync of press workorders for all configured press servers.");
                _ = Button40Async();
                _ = MessageBox.Show(
                    "Press workorder sync initiated. Please check logs for completion status.",
                    "Sync Initiated",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _logger.Info("Async sync of press workorders for all configured press servers initiated.");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while initiating async sync of press workorders.", ex);
                _ = MessageBox.Show(
                    "Error initiating async sync of press workorders: " + ex.Message,
                    "Sync Initiation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

            }
            finally
            {
                _logger.Info("Finished attempt to initiate async sync of press workorders for all configured press servers.");
            }
        }
    }
}


