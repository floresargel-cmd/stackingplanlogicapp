using StackPlan.Application.Abstraction;
using StackPlan.Application.Abstractions;
using StackPlan.Application.Helper;
using StackPlan.Application.Interfaces;
using StackPlan.Application.Models;
using StackPlan.Application.Services;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Configuration;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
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


namespace Stackplan_loadtest
{
    public partial class Form1 : Form
    {
        #region variables
        private SysTimer.Timer autoRunTimer;
        private AppDbSettings settings;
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
        private IPressWorkorderSyncService _pressWorkorderSyncService;
        #endregion

        private Task RunMasterLoadAsync() {
            _ = RunbtnLoadDataAsync();
            return Task.CompletedTask;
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
                    label50.Text = "Database unavailable. Waiting for retry...";
                    progressBar1.Value = 0;
                    return;
                }

                label50.Text = "Database available.";
                progressBar1.Minimum = 0;
                progressBar1.Maximum = 34;
                progressBar1.Value = 0;
                progressBar1.ForeColor = Color.Pink;

                await ExecuteUiStepAsync(() => RunMasterLoadAsync(), 0, cancellationToken);

                List<Func<Task>> steps = new List<Func<Task>>
        {
            () => ExecuteUiStepAsync(() => RunLoadButton17Async(), 1, cancellationToken),
            () => ExecuteUiStepAsync(() => btnStartP2Async(), 2, cancellationToken),
            () => ExecuteUiStepAsync(() => button18Async(), 3, cancellationToken),
            () => ExecuteUiStepAsync(() => button40Async(), 4, cancellationToken),
            () => ExecuteUiStepAsync(() => button6Async(), 5, cancellationToken),
            () => ExecuteUiStepAsync(() => button7Async(), 6, cancellationToken),
            () => ExecuteUiStepAsync(() => button8Async(), 7, cancellationToken),
            () => ExecuteUiStepAsync(() => button9Async(), 8, cancellationToken),
            () => ExecuteUiStepAsync(() => button10Async(), 9, cancellationToken),
            () => ExecuteUiStepAsync(() => button11Async(), 10, cancellationToken)//,
            //() => ExecuteUiStepAsync(() => InsertBothJobsIfMissingAsync(), 11, cancellationToken),
            //() => ExecuteUiStepAsync(() => UpdateCurrentBasketShiftStatusesAsync(), 12, cancellationToken),
            //() => ExecuteUiStepAsync(() => MarkAdminForUpdateAsync(), 13, cancellationToken),
            //() => ExecuteUiStepAsync(() => LoadSawPanelAsync(), 14, cancellationToken),
            //() => ExecuteUiStepAsync(() => UpdateOnNextBasketByTemperAsync(), 15, cancellationToken),
            //() => ExecuteUiStepAsync(() => LoadExtrusionPanelAsync(), 16, cancellationToken),
            //() => ExecuteUiStepAsync(() => UpsertExtrusionJobsAsync(), 17, cancellationToken),
            //() => ExecuteUiStepAsync(() => UpdateTotalsIfLessThanSawAsync(), 18, cancellationToken),
            //() => ExecuteUiStepAsync(() => ApplyDieUpdatesAsync(), 19, cancellationToken),
            //() => ExecuteUiStepAsync(() => UpdateExtrusionProductionOrdersAsync(), 20, cancellationToken),
            //() => ExecuteUiStepAsync(() => UpdateCurrentLengthsAsync(), 21, cancellationToken),
            //() => ExecuteUiStepAsync(() => UpdateLinearDensityAsync(), 22, cancellationToken),
            //() => ExecuteUiStepAsync(() => MarkAdminForUpdateAsync(), 23, cancellationToken),
            //() => ExecuteUiStepAsync(() => RunLoadStep17Async(), 24, cancellationToken),
            //() => ExecuteUiStepAsync(() => UpdateStatusesAsync(), 25, cancellationToken),
            //() => ExecuteUiStepAsync(() => RefreshPressListsAsync(), 26, cancellationToken),
            //() => ExecuteUiStepAsync(() => SyncPressDataAsync(), 27, cancellationToken),
            //() => ExecuteUiStepAsync(() => RunLoadStep32AsyncWrapper(), 28, cancellationToken),
            //() => ExecuteUiStepAsync(() => UpdateLayerTotalsAsync(), 29, cancellationToken),
            //() => ExecuteUiStepAsync(() => UpdateProfileCodeSpacersAsync(), 30, cancellationToken),
            //() => ExecuteUiStepAsync(() => MarkLongLengthNextBasketAsync(), 31, cancellationToken),
            //() => ExecuteUiStepAsync(() => UpdateProductionFromBasketAsync(), 32, cancellationToken),
            //() => ExecuteUiStepAsync(() => ResetCurrentStatusesIfNeededAsync(), 33, cancellationToken),
            //() => ExecuteUiStepAsync(() => MarkAdminForUpdateAsync(), 34, cancellationToken)
        };

                foreach (Func<Task> step in steps)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await step();
                    await Task.Delay(100, cancellationToken);
                }

                progressBar1.Value = 0;
            }
            finally
            {
                _isAutoRunInProgress = false;
            }
            _logger.Info("****************************** Auto-run workflow completed ******************************");
        }

        private async Task ExecuteUiStepAsync(Func<Task> action, int stepNumber, CancellationToken cancellationToken) {
            cancellationToken.ThrowIfCancellationRequested();

            await action();

            label43.Text = stepNumber.ToString();
            progressBar1.Value = Math.Min(stepNumber, progressBar1.Maximum);
        }

        public Form1() {
            InitializeComponent();
            FormBorderStyle = FormBorderStyle.FixedDialog;

        }

        private void ClearStartPanelFields() {
            try
            {
                _logger.Info("Clearing start panel fields.");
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
                if (triggerButton != null)
                {
                    triggerButton.Enabled = false;
                }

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

                if (triggerButton != null)
                {
                    triggerButton.Enabled = true;
                }
                _logger.Info("Grid load process ended.");
            }
        }

        protected override void OnLoad(EventArgs e) {
            base.OnLoad(e);

            try
            {
                _logger = (FileLogger)LoggerFactory.Create();
                _logger.Info("Application started.");
                settings = new AppDbSettings();
                _validationService = new DatabaseValidationService(_logger);
                _validationService.Validate(settings.Edw, settings.StackPlan);
                _logger.Info("Database validation completed.");

                IClock clock = new SystemClock();
                IDeadlockRetry deadlockRetry = new DeadlockRetryService(_logger);
                ISyncConfigRepository syncConfigRepository = new SyncConfigRepository();
                IStoredProcedureExecutor storedProcedureExecutor = new StoredProcedureExecutor();
                ITableMaintenanceService tableMaintenanceService = new TableMaintenanceService();
                ISqlExecutionStrategy sqlExecutionStrategy = new SqlExecutionStrategy(deadlockRetry, _logger);
                _gridUtilityService = new GridUtilityService();
                _gridStyleService = new GridStyleService();
                _sawJobStatusService = new SawJobStatusService(
                    settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy);
                _sawJobLookupService = new SawJobLookupService(
                    settings.Edw.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);
                _productionOrderAdjustmentService = new ProductionOrderAdjustmentService(
                    settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _basketLookupService = new BasketLookupService(
                    settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy, _logger);

                _workOrderLookupService = new WorkOrderLookupService(
                    settings.StackPlan.RawConnectionString,
                    settings.Edw.RawConnectionString,
                    sqlExecutionStrategy);

                _stackPlanLookupService = new StackPlanLookupService(
                    settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy);

                _startPanelOrchestrator = new StartPanelOrchestrator(
                    _sawJobStatusService,
                    _workOrderLookupService);

                _epicsProductionUpsertService = new EpicsProductionUpsertService(
                    settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _completedJobSyncService = new CompletedJobSyncService(
                   settings.Edw.RawConnectionString,
                   settings.StackPlan.RawConnectionString,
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
                    settings.StackPlan.RawConnectionString,
                    clock,
                    _logger,
                    deadlockRetry,
                    syncConfigRepository,
                    storedProcedureExecutor,
                    tableMaintenanceService,
                    postLoadProcessor);

                _pressWorkorderSyncService = new PressWorkorderSyncService(
                    settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _productionSyncService = new ProductionSyncService(
                   settings.StackPlan.RawConnectionString,
                   sqlExecutionStrategy,
                   _logger);

                _productionOrderService = new ProductionOrderService(
                    settings.StackPlan.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _profileCodeSyncService = new ProfileCodeSyncService(
                    settings.Edw.RawConnectionString,
                    sqlExecutionStrategy,
                    _logger);

                _linkedServerLengthSyncService = new LinkedServerLengthSyncService(
                    settings.StackPlan.RawConnectionString,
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
                _logger.Info("Startup process completed.");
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

        private void Form1_Load(object sender, EventArgs e) {

            try
            {
                StartPosition = AppDbSettings.MainFormStartPosition;
                Text = AppDbSettings.GetString("MainFormTitle");

                if (AppDbSettings.GetBool("EnableAutoRunTimer"))
                {
                    autoRunTimer = new SysTimer.Timer
                    {
                        Interval = AppDbSettings.GetInt("AutoRunIntervalMinutes") * 60 * 1000

                    };

                    autoRunTimer.Tick += AutoRunTimer_Tick;
                    autoRunTimer.Start();
                }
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

        private async void RunLoadStepButton1() {
            try
            {
                _logger.Info("Starting load of epicsProduction_Test data into grid.");
                CancellationToken cancellationToken = BeginGridLoad();

                await LoadGridAsync(
                    dataGridView1,
                    settings.StackPlan.RawConnectionString,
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
                    settings.StackPlan.RawConnectionString,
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

        private void RunLoadStepButton32() {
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
        }

        private Task RunbtnLoadDataAsync() {
            try
            {
                _logger.Info("Starting manual load of stack load plan from work order.");
                Cursor.Current = Cursors.WaitCursor;

                _dataLoadOrchestrator.RunIfNotExecutedToday(
                    "Daily_morning_load",
                    "usp_GetStackLoadPlanFromWorkOrder4B",
                    settings.Edw.RawConnectionString);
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
                _ = RunbtnLoadDataAsync();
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

        private void btncompleted_Click(object sender, EventArgs e) {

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
            CancellationToken cancellationToken = BeginGridLoad();
            try
            {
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
            catch
            {
                _logger.Error("Error while loading SAW Job and Stack Plan data from Press01 linked server.");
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
                if (triggerButton != null)
                {
                    triggerButton.Enabled = false;
                }

                Cursor.Current = Cursors.WaitCursor;

                DataTable sawJobTable = await _gridDataLoaderService.LoadFromLinkedServerAsync(
                    settings.Edw.RawConnectionString,
                    linkedServerName,
                    sawJobSql,
                    120,
                    cancellationToken);

                sawJobGrid.DataSource = sawJobTable;
                _gridStyleService.ApplyDefaultStyle(sawJobGrid);

                DataTable stackPlanTable = await _gridDataLoaderService.LoadFromLinkedServerAsync(
                    settings.Edw.RawConnectionString,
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

                if (triggerButton != null)
                {
                    triggerButton.Enabled = true;
                }
            }
        }


        private async void btnLoadSAW2_Click(object sender, EventArgs e) {
            CancellationToken cancellationToken = BeginGridLoad();

            try
            {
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
                    settings.Edw.RawConnectionString,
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

        private Task btnStartP2Async() {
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
                _ = btnStartP2Async();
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
                ClearStartPanelFields();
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

        private void UpdateProductionOrder(TextBox txtDie, TextBox txtCurrJ, int pressNum, TextBox txtCpos, CheckBox chkBox) {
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
                    txtCpos.Text = productionOrder;
                    chkBox.Checked = true;
                }
                else
                {
                    txtCpos.Text = string.Empty;
                    chkBox.Checked = false;
                }
                _logger.Info($"Finished updating production order for die {txtDie.Text} and job {txtCurrJ.Text} on press {pressNum}. Production order: {productionOrder}");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating production order for die " + txtDie.Text, ex);


            }
            finally
            {
                _logger.Info($"Update production order process ended for die {txtDie.Text} and job {txtCurrJ.Text} on press {pressNum}.");

            }
        }

        private void UpdateQuantities(TextBox txtDie, TextBox txtSonum, int pressNum, TextBox txtIBC, TextBox txtTqty) {
            try
            {
                _logger.Info($"Updating quantities for die {txtDie.Text} and job {txtSonum.Text} on press {pressNum}.");

                string dieText = txtDie.Text.Trim();
                string soNum = txtSonum.Text.Trim();

                if (!int.TryParse(dieText, out int die))
                {
                    txtIBC.Text = string.Empty;
                    txtTqty.Text = string.Empty;
                    return;
                }

                ProductionQuantities quantities = _stackPlanLookupService.GetProductionQuantities(die, soNum, pressNum);

                txtIBC.Text = quantities.QuantityInBaskets.ToString();
                txtTqty.Text = quantities.TotalQuantity.ToString();
                _logger.Info($"Finished updating quantities for die {txtDie.Text} and job {txtSonum.Text} on press {pressNum}. Quantity in baskets: {quantities.QuantityInBaskets}, Total quantity: {quantities.TotalQuantity}");
            }
            catch (Exception ex)
            {
                _logger.Error("Error while updating quantities for die " + txtDie.Text, ex);
            }
            finally
            {
                _logger.Info($"Update quantities process ended for die {txtDie.Text} and job {txtSonum.Text} on press {pressNum}.");
            }
        }

        private Task btnStartP1Asyn() {
            try
            {
                _logger.Info("Updating production orders based on current and previous job information from start panel fields.");
                UpdateProductionOrder(txtDie1, txtCurrJ1, 1, txtCpos1, chkboxCStackplan1);
                UpdateProductionOrder(txtDie2, txtCurrJ2, 2, txtCpos2, chkboxCStackplan2);
                UpdateProductionOrder(txtdieP1, txtPrevJ1, 1, txtPpos1, chkboxPStackplan1);
                UpdateProductionOrder(txtdieP2, txtPrevJ2, 2, txtPpos2, chkboxPStackplan2);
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
                _ = btnStartP1Asyn();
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

        private Task button5Async() {
            try
            {
                _logger.Info("Updating quantities based on current and previous job information from start panel fields.");

                UpdateQuantities(txtDie1, txtCurrJ1, 1, txtIBC1, txtTqtyC1);
                UpdateQuantities(txtDie2, txtCurrJ2, 2, txtIBC2, txtTqtyC2);
                UpdateQuantities(txtdieP1, txtPrevJ1, 1, txtIBP1, txtTqtyP1);
                UpdateQuantities(txtdieP2, txtPrevJ2, 2, txtIBP2, txtTqtyP2);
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
                _ = button5Async();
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
            TextBox txtPrevSonum,
            TextBox txtPrevDie,
            TextBox txtCurrSonum,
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
                    txtPrevSonum.Text.Trim(),
                    txtPrevDie.Text.Trim(),
                    txtCurrSonum.Text.Trim(),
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

        private Task button6Async() {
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
                _ = button6Async();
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
          TextBox txtPrevSonum,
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
                    txtPrevSonum.Text.Trim(),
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
           TextBox txtPrevSonum,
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
                    txtPrevSonum.Text.Trim(),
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

        private Task button7Async() {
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
                _ = button7Async();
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
        private void MarkUserForUpdate(string login) {
            string updateUserQuery = "UPDATE users SET needsupdate = 1 WHERE login = @login";
            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(updateUserQuery, conn))
            {
                _ = cmd.Parameters.AddWithValue("@login", login);

                try
                {
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                }
                catch (Exception)
                {
                }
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

            _ = btnStartP1Asyn();
            _ = button5Async();
            _ = button13Async();
        }
        private Task button8Async() {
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
                _ = button8Async();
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
            TextBox txtTqty,
            TextBox txtSawQty,
            TextBox txtSonum,
            TextBox txtDie,
            int pressNum) {
            try
            {
                _stackPlanLookupService.UpdateTotalQuantityIfSingle(
                    txtTqty.Text,
                    txtSawQty.Text,
                    txtSonum.Text,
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

        private Task button9Async() {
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
                _ = button9Async();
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
        CheckBox chkboxCurrent,
        CheckBox chkboxPrevious,
        TextBox txtCurrPos,
        TextBox txtPrevSonum,
        TextBox txtPrevDie,
        TextBox txtPrevSawQty,
        int pressNum) {
            try
            {
                _logger.Info($"Inserting previous job if missing based on current job existence {chkboxCurrent.Checked} and previous job existence {chkboxPrevious.Checked} for press {pressNum}.");
                bool inserted = _stackPlanLookupService.InsertPreviousJobIfMissing(
                    chkboxCurrent.Checked,
                    chkboxPrevious.Checked,
                    txtCurrPos.Text,
                    txtPrevSonum.Text,
                    txtPrevDie.Text,
                    txtPrevSawQty.Text,
                    pressNum);

                if (inserted)
                {
                    chkboxPrevious.Checked = true;
                }
                _logger.Info($"Finished inserting previous job if missing based on current job existence {chkboxCurrent.Checked} and previous job existence {chkboxPrevious.Checked} for press {pressNum}. Inserted: {inserted}");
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
                _logger.Info($"Insert previous job if missing process ended for press {pressNum} based on current job existence {chkboxCurrent.Checked} and previous job existence {chkboxPrevious.Checked}.");
            }
        }

        private Task RefreshStartPanelAsync() {
            _logger.Info("Loading current and previous job information into start panel fields.");

            ClearStartPanelFields();

            StartPanelSnapshot snapshot = _startPanelOrchestrator.BuildSnapshot();

            txtCurrJ1.Text = snapshot.CurrentJob1;
            txtPrevJ1.Text = snapshot.PreviousJob1;
            txtCurrJ2.Text = snapshot.CurrentJob2;
            txtPrevJ2.Text = snapshot.PreviousJob2;

            txtDie1.Text = snapshot.CurrentDie1 ?? string.Empty;
            txtdieP1.Text = snapshot.PreviousDie1 ?? string.Empty;
            txtDie2.Text = snapshot.CurrentDie2 ?? string.Empty;
            txtdieP2.Text = snapshot.PreviousDie2 ?? string.Empty;

            txtCsawQTY1.Text = snapshot.CurrentQty1 ?? string.Empty;
            txtPsawQTY1.Text = snapshot.PreviousQty1 ?? string.Empty;
            txtCsawQTY2.Text = snapshot.CurrentQty2 ?? string.Empty;
            txtPsawQTY2.Text = snapshot.PreviousQty2 ?? string.Empty;

            _ = btnStartP1Asyn();
            _ = button5Async();
            _ = button20Async();
            _ = button22Async();
            _ = button13Async();

            _logger.Info("Successfully loaded current and previous job information into start panel fields.");
            return Task.CompletedTask;
        }

        private Task button10Async() {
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
                _ = button10Async();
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
          CheckBox chkboxPrev,
          CheckBox chkboxCurr,
          TextBox txtPpos,
          TextBox txtCpos,
          TextBox txtCurrSonum,
          TextBox txtCurrDie,
          TextBox txtCurrSawQty,
          int pressNum) {
            try
            {
                InsertCurrentJobResult result = _stackPlanLookupService.InsertMissingCurrentJobIfPreviousExists(
                    chkboxPrev.Checked,
                    chkboxCurr.Checked,
                    txtPpos.Text,
                    txtCurrSonum.Text,
                    txtCurrDie.Text,
                    txtCurrSawQty.Text,
                    pressNum);

                if (result.Inserted)
                {
                    txtCpos.Text = result.NewCurrentPosition.ToString();
                    chkboxCurr.Checked = true;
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

        private Task button11Async() {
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
                _ = button11Async();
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
            CheckBox chkboxCurr,
            CheckBox chkboxPrev,
            TextBox txtCpos,
            TextBox txtPpos,
            TextBox txtCurrSonum,
            TextBox txtPrevSonum,
            TextBox txtCurrDie,
            TextBox txtPrevDie,
            TextBox txtCurrQty,
            TextBox txtPrevQty,
            int pressNum) {
            if (chkboxCurr.Checked || chkboxPrev.Checked)
            {
                return;
            }

            txtPpos.Text = "1";
            txtCpos.Text = "2";

            if (!int.TryParse(txtPrevQty.Text.Trim(), out int prevQty) ||
                !int.TryParse(txtCurrQty.Text.Trim(), out int currQty))
            {
                return;
            }

            bool prevInserted = _stackPlanLookupService.InsertJobIfMissing(
                new StackPlanJobInsertRequest
                {
                    SoNum = txtPrevSonum.Text.Trim(),
                    Die = txtPrevDie.Text.Trim(),
                    Quantity = prevQty,
                    ProductionOrder = 1,
                    PressNum = pressNum
                });

            bool currInserted = _stackPlanLookupService.InsertJobIfMissing(
                new StackPlanJobInsertRequest
                {
                    SoNum = txtCurrSonum.Text.Trim(),
                    Die = txtCurrDie.Text.Trim(),
                    Quantity = currQty,
                    ProductionOrder = 2,
                    PressNum = pressNum
                });

            if (prevInserted)
            {
                chkboxPrev.Checked = true;
            }

            if (currInserted)
            {
                chkboxCurr.Checked = true;
            }
        }

        private void button12_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Inserting both current and previous jobs if both are missing based on start panel fields.");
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

                btnStartP2_Click(sender, e);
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

        private Task button13Async() {
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                _logger.Info("Loading basket and layer identifiers for both presses.");

                Helper.LoadBasketValueToTextBox(_basketLookupService.GetLastBasketId, "SAE01PRESS01", txtLbasketC1);
                Helper.LoadBasketValueToTextBox(_basketLookupService.GetLastBasketId, "SAE01PRESS02", txtLbasketC2);

                Helper.LoadBasketValueToTextBox(_basketLookupService.GetLastCompletedBasketId, "SAE01PRESS01", txtLbasketP1);
                Helper.LoadBasketValueToTextBox(_basketLookupService.GetLastCompletedBasketId, "SAE01PRESS02", txtLbasketP2);

                Helper.LoadBasketValueToTextBox(_basketLookupService.GetLastCompletedBasketLayerId, "SAE01PRESS01", txtLayerIDP1);
                Helper.LoadBasketValueToTextBox(_basketLookupService.GetLastCompletedBasketLayerId, "SAE01PRESS02", txtLayerIDP2);

                Helper.LoadBasketValueToTextBox(_basketLookupService.GetLastBasketLayerId, "SAE01PRESS01", txtLayerIDC1);
                Helper.LoadBasketValueToTextBox(_basketLookupService.GetLastBasketLayerId, "SAE01PRESS02", txtLayerIDC2);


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
            return Task.CompletedTask;
        }

        private void button13_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Button 13 clicked to load basket and layer identifiers for both presses.");
                _ = button13Async();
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
    string connectionString_EDW,
    string connectionString_StackPlan,
    TextBox txtLbasketC,
    TextBox txtLbasketP,
    TextBox txtPrevJ,
    TextBox txtDieP,
    TextBox txtPpos,
    int pressNum,
    TextBox txtLayerid) {
            string basketCurrent = txtLbasketC.Text.Trim();
            string basketPrev = txtLbasketP.Text.Trim();
            if (!int.TryParse(txtLayerid.Text, out int layerId))
            {
                return;
            }
            if (basketCurrent != basketPrev)
            {
                return;
            }

            if (!int.TryParse(txtDieP.Text.Trim(), out int die) ||
                !int.TryParse(txtPpos.Text.Trim(), out int ppos))
            {
                return;
            }

            string sonum = txtPrevJ.Text.Trim();
            int sumPCS = 0;

            string sumPcsQuery = $@"
        SELECT SUM(ISNULL(PCS, 0)) 
        FROM [{pressServerName}].[APEX].[dbo].[LAYER]
        WHERE BASKET_ID = @basketId and SAW_JOB_ID = @layerID;
    ";

            using (SqlConnection connEDW = new SqlConnection(settings.Edw.RawConnectionString))
            using (SqlCommand cmdSum = new SqlCommand(sumPcsQuery, connEDW))
            {
                _ = cmdSum.Parameters.AddWithValue("@basketId", basketPrev);
                _ = cmdSum.Parameters.AddWithValue("@layerID", layerId);

                try
                {
                    connEDW.Open();
                    object result = cmdSum.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        sumPCS = Convert.ToInt32(result);
                    }
                    else
                    {
                        return;
                    }
                }
                catch (Exception)
                {
                    return;
                }
            }

            string updateProductionQuery = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET totalQuantity = @sumPCS,
            quantityInBaskets = 0,
            status = 0
        WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
    ";

            string updatePriorStatuses = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET status = 5
        WHERE pressNum = @pressNum AND productionOrder < @ppos;
    ";

            using (SqlConnection connStack = new SqlConnection(connectionString_StackPlan))
            {
                connStack.Open();
                SqlTransaction tran = connStack.BeginTransaction();

                try
                {
                    using (SqlCommand cmdUpdate = new SqlCommand(updateProductionQuery, connStack, tran))
                    {
                        _ = cmdUpdate.Parameters.AddWithValue("@sumPCS", sumPCS);
                        _ = cmdUpdate.Parameters.AddWithValue("@sonum", sonum);
                        _ = cmdUpdate.Parameters.AddWithValue("@die", die);
                        _ = cmdUpdate.Parameters.AddWithValue("@pressNum", pressNum);
                        _ = cmdUpdate.ExecuteNonQuery();
                    }

                    using (SqlCommand cmdStatus = new SqlCommand(updatePriorStatuses, connStack, tran))
                    {
                        _ = cmdStatus.Parameters.AddWithValue("@pressNum", pressNum);
                        _ = cmdStatus.Parameters.AddWithValue("@ppos", ppos);
                        _ = cmdStatus.ExecuteNonQuery();
                    }

                    tran.Commit();
                }
                catch (Exception)
                {
                    tran.Rollback();
                }
            }
        }

        private void button14_Click(object sender, EventArgs e) {
            UpdateProductionFromBasket("SAE01PRESS01", settings.Edw.RawConnectionString, settings.StackPlan.RawConnectionString, txtLbasketC1, txtLbasketP1, txtPrevJ1, txtdieP1, txtPpos1, 1, txtLayerIDP1);
            UpdateProductionFromBasket("SAE01PRESS02", settings.Edw.RawConnectionString, settings.StackPlan.RawConnectionString, txtLbasketC2, txtLbasketP2, txtPrevJ2, txtdieP2, txtPpos2, 2, txtLayerIDP2);
        }
        private void UpdateCurrentBasketShiftStatus(
    string pressServerName,
    string connectionString_EDW,
    string connectionString_StackPlan,
    TextBox txtLbasketC,
    TextBox txtLbasketP,
    TextBox txtCurrJ,
    TextBox txtDie,
    TextBox txtCpos,
    int pressNum,
    TextBox txtLayerid) {
            string currentBasket = txtLbasketC.Text.Trim();
            string previousBasket = txtLbasketP.Text.Trim();
            if (!int.TryParse(txtLayerid.Text, out int layerId))
            {
                return;
            }

            if (string.IsNullOrEmpty(currentBasket) || currentBasket == previousBasket)
            {
                return;
            }

            if (!int.TryParse(txtDie.Text.Trim(), out int die) ||
                !int.TryParse(txtCpos.Text.Trim(), out int cpos))
            {
                return;
            }

            string sonum = txtCurrJ.Text.Trim();
            int sumPCS = 0;

            string sumPCSQuery = $@"
        SELECT SUM(ISNULL(PCS, 0))
        FROM [{pressServerName}].[APEX].[dbo].[LAYER]
         WHERE BASKET_ID != @currentBasket and SAW_JOB_ID = @layerID;
    ";
            using (SqlConnection connEDW = new SqlConnection(connectionString_EDW))
            using (SqlCommand cmdSum = new SqlCommand(sumPCSQuery, connEDW))
            {
                _ = cmdSum.Parameters.AddWithValue("@currentBasket", currentBasket);
                _ = cmdSum.Parameters.AddWithValue("@layerID", layerId);
                try
                {
                    connEDW.Open();
                    object result = cmdSum.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        sumPCS = Convert.ToInt32(result);
                    }
                    else
                    {
                    }
                }
                catch (Exception)
                {
                    return;
                }
            }

            string updateCurrentJobQuery = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET quantityInBaskets = @sumPCS,
            status = 0
        WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
    ";

            string updatePriorStatusQuery = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET status = 5
        WHERE pressNum = @pressNum AND productionOrder < @cpos;
    ";

            using (SqlConnection connStack = new SqlConnection(connectionString_StackPlan))
            {
                connStack.Open();
                SqlTransaction tran = connStack.BeginTransaction();

                try
                {
                    using (SqlCommand cmdUpdateJob = new SqlCommand(updateCurrentJobQuery, connStack, tran))
                    {
                        _ = cmdUpdateJob.Parameters.AddWithValue("@sumPCS", sumPCS);
                        _ = cmdUpdateJob.Parameters.AddWithValue("@sonum", sonum);
                        _ = cmdUpdateJob.Parameters.AddWithValue("@die", die);
                        _ = cmdUpdateJob.Parameters.AddWithValue("@pressNum", pressNum);
                        _ = cmdUpdateJob.ExecuteNonQuery();
                    }

                    using (SqlCommand cmdUpdatePrior = new SqlCommand(updatePriorStatusQuery, connStack, tran))
                    {
                        _ = cmdUpdatePrior.Parameters.AddWithValue("@pressNum", pressNum);
                        _ = cmdUpdatePrior.Parameters.AddWithValue("@cpos", cpos);
                        _ = cmdUpdatePrior.ExecuteNonQuery();
                    }

                    tran.Commit();
                }
                catch (Exception)
                {
                    tran.Rollback();
                }
            }
        }

        private void button15_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Updating current job statuses based on current basket information from start panel fields.");
                Cursor.Current = Cursors.WaitCursor;

                UpdateCurrentBasketShiftStatus("SAE01PRESS01", settings.Edw.RawConnectionString, settings.StackPlan.RawConnectionString, txtLbasketC1, txtLbasketP1, txtCurrJ1, txtDie1, txtCpos1, 1, txtLayerIDC1);
                UpdateCurrentBasketShiftStatus("SAE01PRESS02", settings.Edw.RawConnectionString, settings.StackPlan.RawConnectionString, txtLbasketC2, txtLbasketP2, txtCurrJ2, txtDie2, txtCpos2, 2, txtLayerIDC2);
                btnStartP2_Click(sender, e);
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
                _logger.Dispose();
                Cursor.Current = Cursors.Default;
            }
        }

        private void button16_Click(object sender, EventArgs e) {
            try
            {
                MarkUserForUpdate("admin");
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

        private Task button18Async() {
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
                _ = button18Async();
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

            if (_isAutoRunInProgress)
            {
                return;
            }

            _autoRunCts?.Cancel();
            _autoRunCts?.Dispose();
            _autoRunCts = new CancellationTokenSource();

            try
            {
                _logger.Info("Starting auto-run workflow from timer.");
                await RunAutoWorkflowAsync(_autoRunCts.Token);
                _logger.Info("Finished auto-run workflow from timer.");
            }
            catch (OperationCanceledException)
            {
                _logger.Info("Auto-run was cancelled.");
                _ = MessageBox.Show(
                    "Auto-run was cancelled.",
                    "Auto-run Cancelled",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _logger.Error("Auto-run failed.", ex);
                _ = MessageBox.Show(
                    "Auto-run failed: " + ex.Message,
                    "Auto-run Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _autoRunCts?.Cancel();
                _logger.Info("Finished attempt to run auto-run workflow from timer.");
            }
        }

        private static async Task<bool> IsDatabaseAvailableAsync(string connectionString) {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.ConnectionString += ";Connect Timeout=3;";
                    await conn.OpenAsync();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
        private async Task<bool> AreAllDatabasesAvailableAsync() {
            return await IsDatabaseAvailableAsync(settings.Edw.RawConnectionString) && await IsDatabaseAvailableAsync(settings.StackPlan.RawConnectionString) && await IsDatabaseAvailableAsync(settings.StackPlan.RawConnectionString);
        }

        private async void Button19Async() {
            _autoRunCts?.Cancel();
            _autoRunCts?.Dispose();
            _autoRunCts = new CancellationTokenSource();

            try
            {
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

        private Task button20Async() {
            try
            {
                LoadTemperFromEpicsProduction(txtDie1, txtCurrJ1, 1, txtTemperC1);
                LoadTemperFromEpicsProduction(txtdieP1, txtPrevJ1, 1, txtTemperP1);
                LoadTemperFromEpicsProduction(txtDie2, txtCurrJ2, 2, txtTemperC2);
                LoadTemperFromEpicsProduction(txtdieP2, txtPrevJ2, 2, txtTemperP2);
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
            return Task.CompletedTask;
        }

        private void button20_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to load temper information from epicsProduction for current jobs of both presses.");
                _ = button20Async();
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

        private Task button22Async() {
            try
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

            return Task.CompletedTask;
        }


        private void button22_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Starting to update temper information for current jobs of both presses based on start panel fields.");
                _ = button20Async();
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
    string currSonum,
    string prevSonum,
    string die,
    int pressNum,
    string currTemper,
    string prevTemper) {
            if (string.IsNullOrWhiteSpace(currTemper) || string.IsNullOrWhiteSpace(prevTemper))
            {
                return;
            }

            List<string> group1 = new List<string> { "F", "T1", "T4" };
            List<string> group2 = new List<string> { "T52" };
            List<string> group3 = new List<string> { "T54", "T5", "T6", "T61", "T6511" };

            bool IsSameGroup(string t1, string t2) {
                return (group1.Contains(t1) && group1.Contains(t2)) ||
                       (group2.Contains(t1) && group2.Contains(t2)) ||
                       (group3.Contains(t1) && group3.Contains(t2));
            }

            int onNextBasketValue = IsSameGroup(currTemper, prevTemper) ? 0 : 1;

            string updateQuery = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET onNextBasket = @onNextBasket
        WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
    ";

            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
            {
                _ = cmd.Parameters.AddWithValue("@onNextBasket", onNextBasketValue);
                _ = cmd.Parameters.AddWithValue("@sonum", currSonum);
                _ = cmd.Parameters.AddWithValue("@die", die);
                _ = cmd.Parameters.AddWithValue("@pressNum", pressNum);

                try
                {
                    conn.Open();
                    _ = cmd.ExecuteNonQuery();
                }
                catch (Exception)
                {
                }
            }
        }

        private void button21_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Updating onNextBasket values based on temper groups for current jobs of both presses.");
                if (chkboxCStackplan2.Checked)
                {
                    string currTemper = txtTemperC2.Text.Trim();
                    string prevTemper = txtTemperP2.Text.Trim();
                    string currSonum = txtCurrJ2.Text.Trim();
                    string prevSonum = txtPrevJ2.Text.Trim();  // optional for tracking
                    string die = txtDie2.Text.Trim();

                    UpdateOnNextBasketBasedOnTemperGroup(currSonum, prevSonum, die, 2, currTemper, prevTemper);
                }
                if (chkboxCStackplan1.Checked)
                {
                    string currTemper = txtTemperC1.Text.Trim();
                    string prevTemper = txtTemperP1.Text.Trim();
                    string currSonum = txtCurrJ1.Text.Trim();
                    string prevSonum = txtPrevJ1.Text.Trim();  // optional for tracking
                    string die = txtDie1.Text.Trim();

                    UpdateOnNextBasketBasedOnTemperGroup(currSonum, prevSonum, die, 2, currTemper, prevTemper);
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
        }
        private void ResetStatusIfNeeded(CheckBox chkbox, TextBox txtCurrJ, TextBox txtDie, int pressNum) {
            if (!chkbox.Checked)
            {
                return;
            }

            string sonum = txtCurrJ.Text.Trim();
            string die = txtDie.Text.Trim();

            if (string.IsNullOrEmpty(sonum) || string.IsNullOrEmpty(die))
            {
                return;
            }

            string updateQuery = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET status = 0
        WHERE pressNum = @pressNum AND sonum = @sonum AND DIE = @die ;
    ";

            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
            {
                _ = cmd.Parameters.AddWithValue("@pressNum", pressNum);
                _ = cmd.Parameters.AddWithValue("@sonum", sonum);
                _ = cmd.Parameters.AddWithValue("@die", die);

                try
                {
                    conn.Open();
                    _ = cmd.ExecuteNonQuery();
                }
                catch
                {
                }
            }
        }

        private void button23_Click(object sender, EventArgs e) {
            ResetStatusIfNeeded(chkboxCStackplan1, txtCurrJ1, txtDie1, 1);
            ResetStatusIfNeeded(chkboxCStackplan2, txtCurrJ2, txtDie2, 2);
        }
        private void LoadExtrusionData(string serverName, TextBox txtSoNum, TextBox txtDie, TextBox txtQty, TextBox txtTemper) {
            string query = $@"
        SELECT TOP (1)
            wo.wo_item,
            wo.wo_lot,
            (wo.wo_item + '-' + CAST(wo.wo_lot AS VARCHAR)) AS soNum,
            wo.pcs_num,
            die.name AS die_name,
            temper.name AS temper_name
        FROM {serverName}.[APEX].[dbo].[V_WORKORDER_INFO] info
        JOIN {serverName}.[APEX].[dbo].[V_WORKORDER] wo ON wo.id = info.id
        LEFT JOIN {serverName}.[APEX].[dbo].[DIE] die ON wo.die_id = die.id
        LEFT JOIN {serverName}.[APEX].[dbo].[TEMPER] temper ON wo.temper_id = temper.id
        WHERE info.workorder_status_name = 'STARTED'
        ORDER BY wo.id DESC;
    ";

            try
            {
                using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtSoNum.Text = reader["soNum"].ToString();
                            txtDie.Text = reader["die_name"].ToString();
                            txtQty.Text = reader["pcs_num"].ToString();
                            txtTemper.Text = reader["temper_name"].ToString();
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
        }
        private void UpdateEpos(
    TextBox txtCurrJ,   // e.g. txtCurrJ2
    TextBox txtExtJ,    // e.g. txtExtJ2
    TextBox txtDie,     // e.g. txtDie2
    TextBox txtDieE,    // e.g. txtdieE2
    TextBox txtEpos,    // e.g. txtEpos2
    TextBox txtCpos     // e.g. txtCpos2
) {
            if (!string.IsNullOrWhiteSpace(txtExtJ.Text) &&
     txtCurrJ.Text.Trim() == txtExtJ.Text.Trim() &&
     txtDie.Text.Trim() == txtDieE.Text.Trim())
            {
                txtEpos.Text = txtCpos.Text.Trim();
            }
            else
            {
                if (int.TryParse(txtCpos.Text.Trim(), out int cpos))
                {
                    txtEpos.Text = (cpos + 1).ToString();
                }
                else
                {
                    txtEpos.Text = ""; // or some default
                }
            }
        }

        private void button24_Click(object sender, EventArgs e) {
            try
            {
                _logger.Info("Loading extrusion data for both presses and updating production orders and EPOS values based on start panel fields.");
                string serverName = "SAE01PRESS02";  // Or get dynamically if needed
                LoadExtrusionData(serverName, txtExtJ2, txtdieE2, txtTqtyE2, txtTemperE2);
                serverName = "SAE01PRESS01";
                LoadExtrusionData(serverName, txtExtJ1, txtdieE1, txtTqtyE1, txtTemperE1);

                UpdateProductionOrder(txtdieE1, txtExtJ1, 1, txtEpos1, chkboxEStackplan1);
                UpdateProductionOrder(txtdieE2, txtExtJ2, 2, txtEpos2, chkboxEStackplan2);

                UpdateEpos(txtCurrJ2, txtExtJ2, txtDie2, txtdieE2, txtEpos2, txtCpos2);
                UpdateEpos(txtCurrJ1, txtExtJ1, txtDie1, txtdieE1, txtEpos1, txtCpos1);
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
        private void UpdateOrInsertEpicsProduction2(
    string sonum, string die, int totalQty, int productionOrder, int pressNum, string temper) {

            string checkSql = @"
        SELECT COUNT(*) 
        FROM [StackPlan].[dbo].[epicsProduction2]
        WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
    ";

            string insertSql = @"
        INSERT INTO [StackPlan].[dbo].[epicsProduction2]
            (sonum, DIE, totalQuantity, quantityInBaskets, productionOrder, pressNum, status, onNextLayer, doubleLength, temper)
        VALUES
            (@sonum, @die, @totalQty, 0, @productionOrder, @pressNum, 0, 1, 0, @temper);
    ";

            string updateSql = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET productionOrder = @productionOrder, status = 0
        WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
    ";

            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            {
                conn.Open();

                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    _ = checkCmd.Parameters.AddWithValue("@sonum", sonum);
                    _ = checkCmd.Parameters.AddWithValue("@die", die);
                    _ = checkCmd.Parameters.AddWithValue("@pressNum", pressNum);

                    int count = (int)checkCmd.ExecuteScalar();

                    if (count > 0)
                    {
                        using (SqlCommand updateCmd = new SqlCommand(updateSql, conn))
                        {
                            _ = updateCmd.Parameters.AddWithValue("@productionOrder", productionOrder);
                            _ = updateCmd.Parameters.AddWithValue("@sonum", sonum);
                            _ = updateCmd.Parameters.AddWithValue("@die", die);
                            _ = updateCmd.Parameters.AddWithValue("@pressNum", pressNum);

                            _ = updateCmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        using (SqlCommand insertCmd = new SqlCommand(insertSql, conn))
                        {
                            _ = insertCmd.Parameters.AddWithValue("@sonum", sonum);
                            _ = insertCmd.Parameters.AddWithValue("@die", die);
                            _ = insertCmd.Parameters.AddWithValue("@totalQty", totalQty);
                            _ = insertCmd.Parameters.AddWithValue("@productionOrder", productionOrder);
                            _ = insertCmd.Parameters.AddWithValue("@pressNum", pressNum);
                            _ = insertCmd.Parameters.AddWithValue("@temper", temper);

                            _ = insertCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        private void button25_Click(object sender, EventArgs e) {

            try
            {
                _logger.Info("Updating or inserting records into epicsProduction2 for both presses based on extrusion data from start panel fields.");
                string sonum2 = txtExtJ2.Text.Trim();
                string die2 = txtdieE2.Text.Trim();
                int totalQty2 = int.TryParse(txtTqtyE2.Text.Trim(), out int tq) ? tq : 0;
                int productionOrder2 = int.TryParse(txtEpos2.Text.Trim(), out int po) ? po : 0;
                int pressNum2 = 2;
                string temper2 = txtTemperE2.Text.Trim();
                if (!string.IsNullOrEmpty(sonum2))
                {
                    UpdateOrInsertEpicsProduction2(sonum2, die2, totalQty2, productionOrder2, pressNum2, temper2);

                }

                string sonum1 = txtExtJ1.Text.Trim();
                string die1 = txtdieE1.Text.Trim();
                int totalQty1 = int.TryParse(txtTqtyE1.Text.Trim(), out tq) ? tq : 0;
                int productionOrder1 = int.TryParse(txtEpos1.Text.Trim(), out po) ? po : 0;
                int pressNum1 = 1;
                string temper1 = txtTemperE1.Text.Trim();
                if (string.IsNullOrEmpty(sonum1))
                {
                    return; // Exit the method early if sonum2 is empty or null
                }
                UpdateOrInsertEpicsProduction2(sonum1, die1, totalQty1, productionOrder1, pressNum1, temper1);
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
        }
        private void UpdateTotalQuantityIfLess(
    TextBox txtTqtyC,
    TextBox txtCsawQTY,
    TextBox txtCurrJ,
    TextBox txtDie,
    int pressNum) {
            string sonum = txtCurrJ.Text.Trim();
            string die = txtDie.Text.Trim();

            if (!int.TryParse(txtTqtyC.Text.Trim(), out int tqty))
            {
                return;
            }

            if (!int.TryParse(txtCsawQTY.Text.Trim(), out int sawQty))
            {
                return;
            }

            if (tqty < sawQty)
            {
                tqty = sawQty;
                txtTqtyC.Text = sawQty.ToString(); // Reflect in UI

                using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                using (SqlCommand cmd = new SqlCommand(@"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET totalQuantity = @totalQty
            WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
        ", conn))
                {
                    _ = cmd.Parameters.AddWithValue("@totalQty", tqty);
                    _ = cmd.Parameters.AddWithValue("@sonum", sonum);
                    _ = cmd.Parameters.AddWithValue("@die", die);
                    _ = cmd.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        conn.Open();
                        _ = cmd.ExecuteNonQuery();
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        private void button26_Click(object sender, EventArgs e) {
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
        }

        private void button27_Click(object sender, EventArgs e) {
            RunLoadStepButton27();
        }
        private void ApplyDieUpdates(string die1, string die2) {

            string sql = @"
        UPDATE pc
        SET
            pc.inComb = CASE WHEN d.UserAlpha14 = 'H' THEN 1 ELSE 0 END,
            pc.angle = ISNULL(d.UserNumeric7, 0),
            pc.interProfileSpace = ISNULL(d.UserNumeric9, 0),
            pc.multiplicity = ISNULL(d.UserNumeric10,1)

        FROM [StackPlan].[dbo].[profileCode] pc
        JOIN [epics].[foy].[die] d 
          ON pc.die = TRY_CAST(d.DieNum AS INT)
        WHERE TRY_CAST(d.DieNum AS VARCHAR) IN (@die1, @die2);
    ";

            try
            {
                using (SqlConnection conn = new SqlConnection(settings.Edw.RawConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        _ = cmd.Parameters.AddWithValue("@die1", string.IsNullOrEmpty(die1) ? "-999999" : die1);
                        _ = cmd.Parameters.AddWithValue("@die2", string.IsNullOrEmpty(die2) ? "-999999" : die2);
                        _ = cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception)
            {
            }
        }
        private void button28_Click(object sender, EventArgs e) {
            string die1 = txtDie1.Text.Trim();
            string die2 = txtDie2.Text.Trim();

            if (string.IsNullOrEmpty(die1) && string.IsNullOrEmpty(die2))
            {
                return; // nothing to update
            }

            ApplyDieUpdates(die1, die2);
        }
        private void UpdateStatusIfNeeded(int presNum, string txtPposValue) {
            if (int.TryParse(txtPposValue, out int ppos))
            {
                if (ppos != 1)
                {
                    string sql = "UPDATE epicsproduction2 SET status = 5 WHERE productionOrder < @ppos AND pressnum = @pressnum";

                    using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        _ = cmd.Parameters.AddWithValue("@ppos", ppos);
                        _ = cmd.Parameters.AddWithValue("@pressnum", presNum);
                        conn.Open();
                        _ = cmd.ExecuteNonQuery();
                    }
                }
            }
        }
        private void UpdateStatusIfLbEmpty(int pressnum, string sonum, string die, string lbasket) {
            if (string.IsNullOrEmpty(lbasket?.Trim()))
            {
                string sql = "UPDATE epicsproduction2 SET status = 5 WHERE sonum = @sonum AND die = @die AND pressnum = @pressnum";

                using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    _ = cmd.Parameters.AddWithValue("@sonum", sonum.Trim());
                    _ = cmd.Parameters.AddWithValue("@die", die.Trim());
                    _ = cmd.Parameters.AddWithValue("@pressnum", pressnum);

                    conn.Open();
                    _ = cmd.ExecuteNonQuery();
                }
            }
        }
        private void UpdateStatusForProductionOrder(int presNum, string txtPposValue) {
            if (int.TryParse(txtPposValue, out int ppos))
            {
                if (ppos != 1)
                {
                    string sql = "UPDATE epicsproduction2 SET status = 0 WHERE productionOrder > @ppos AND pressnum = @pressnum";  // Adjusted comparison

                    using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        _ = cmd.Parameters.AddWithValue("@ppos", ppos);
                        _ = cmd.Parameters.AddWithValue("@pressnum", presNum);
                        conn.Open();
                        _ = cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        private void button29_Click(object sender, EventArgs e) {
            UpdateStatusIfNeeded(1, txtPpos1.Text);
            UpdateStatusIfNeeded(2, txtPpos2.Text);
            UpdateStatusForProductionOrder(1, txtCpos1.Text);
            UpdateStatusForProductionOrder(2, txtCpos2.Text);
            UpdateStatusIfLbEmpty(1, txtPrevJ1.Text, txtdieP1.Text, txtLbasketP1.Text);
            UpdateStatusIfLbEmpty(2, txtPrevJ2.Text, txtdieP2.Text, txtLbasketP2.Text);
        }
        private void UpdateProductionOrders(int pressnum, string productionOrder, string sonum, string die) {

            string query = @"
        UPDATE epicsproduction2
        SET productionOrder = productionOrder + 1
        WHERE pressnum = @Pressnum
          AND productionOrder = @ProductionOrder
          AND NOT (pressnum = @Pressnum AND sonum = @Sonum AND die = @Die)
    ";

            try
            {
                using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        _ = cmd.Parameters.AddWithValue("@Pressnum", pressnum);
                        _ = cmd.Parameters.AddWithValue("@ProductionOrder", productionOrder);
                        _ = cmd.Parameters.AddWithValue("@Sonum", sonum);
                        _ = cmd.Parameters.AddWithValue("@Die", die);

                        _ = cmd.ExecuteNonQuery(); // Silent execution
                    }
                }
            }
            catch
            {
            }
        }

        private void button31_Click(object sender, EventArgs e) {
            int pressnum = 2; // or 1 — depending on your need
            string epos = txtEpos2.Text;
            string sonum = txtExtJ2.Text;
            string die = txtdieE2.Text;

            UpdateProductionOrders(pressnum, epos, sonum, die);
            pressnum = 1; // or 1 — depending on your need
            epos = txtEpos1.Text;
            sonum = txtExtJ1.Text;
            die = txtdieE1.Text;
            UpdateProductionOrders(pressnum, epos, sonum, die);
        }

        private void button32_Click(object sender, EventArgs e) {
            RunLoadStepButton32();
        }
        private void UpdateLengthForSoNum(string linkedServerName, TextBox txtCurrJ) {
            string soNum = txtCurrJ.Text.Trim();
            if (string.IsNullOrEmpty(soNum))
            {
                return;
            }

            string sql = $@"
    UPDATE ep
    SET ep.length = vw.extrude_len,ep.doubleLength = 0
    FROM stackplan.dbo.epicsproduction2 ep
    CROSS APPLY (
        SELECT 
            LEFT(ep.soNum, CHARINDEX('-', ep.soNum) + CHARINDEX('-', STUFF(ep.soNum, 1, CHARINDEX('-', ep.soNum), '')) - 1) AS wo_item,
            TRY_CAST(RIGHT(ep.soNum, CHARINDEX('-', REVERSE(ep.soNum)) - 1) AS INT) AS wo_lot
    ) parsed
    OUTER APPLY (
        SELECT TOP 1 extrude_len
        FROM [{linkedServerName}].[APEX].[dbo].[V_WORKORDER] vw
        WHERE vw.wo_item = parsed.wo_item
          AND vw.wo_lot = parsed.wo_lot
    ) vw
    WHERE vw.extrude_len IS NOT NULL
      AND ep.soNum = @SoNum;
    ";

            try
            {
                using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    _ = cmd.Parameters.AddWithValue("@SoNum", soNum);
                    conn.Open();
                    _ = cmd.ExecuteNonQuery();
                }
            }
            catch
            {
            }
        }

        private void button33_Click(object sender, EventArgs e) {
            if (chkboxCStackplan2.Checked)
            {
                UpdateLengthForSoNum("SAE01PRESS02", txtCurrJ2);
            }

            if (chkboxCStackplan1.Checked)
            {
                UpdateLengthForSoNum("SAE01PRESS01", txtCurrJ1);
            }
        }
        private void ClearPressListBox(int pressNum) {
            if (pressNum == 1)
            {
                Lbpress1.Items.Clear();
            }
            else if (pressNum == 2)
            {
                Lbpress2.Items.Clear();
            }
        }
        private void UpdatePressListBoxWithSumPCSByLayer(
    string pressServerName,
    TextBox txtBasketCurrent,
    TextBox txtLayerId,
    ListBox targetListBox) {
            string basketCurrent = txtBasketCurrent.Text.Trim();
            if (string.IsNullOrEmpty(basketCurrent))
            {
                return;
            }

            if (!int.TryParse(txtLayerId.Text.Trim(), out int layerId))
            {
                return;
            }

            string pcsSumQuery = $@"
        SELECT layer, SUM(ISNULL(PCS, 0)) AS SumPCS
        FROM [{pressServerName}].[APEX].[dbo].[LAYER]
        WHERE BASKET_ID = @basketId AND SAW_JOB_ID = @layerID
        GROUP BY layer
        ORDER BY layer DESC;
    ";

            List<(int Layer, int SumPCS)> pcsByLayer = new List<(int Layer, int SumPCS)>();

            using (SqlConnection connEDW = new SqlConnection(settings.Edw.RawConnectionString))
            using (SqlCommand cmdPCS = new SqlCommand(pcsSumQuery, connEDW))
            {
                _ = cmdPCS.Parameters.AddWithValue("@basketId", basketCurrent);
                _ = cmdPCS.Parameters.AddWithValue("@layerID", layerId);

                try
                {
                    connEDW.Open();
                    using (SqlDataReader reader = cmdPCS.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int layer = reader.GetInt32(0);
                            int sumPCS = reader.GetInt32(1);
                            pcsByLayer.Add((layer, sumPCS));
                        }
                    }
                }
                catch (Exception)
                {
                    return;
                }
            }

            targetListBox.Items.Clear();

            if (pcsByLayer.Count == 0)
            {
                _ = targetListBox.Items.Add("No PCS data found.");
                return;
            }

            foreach ((int layer, int sumPCS) in pcsByLayer)
            {
                _ = targetListBox.Items.Add($"L={layer}: T= {sumPCS}");
            }
        }


        private void button34_Click(object sender, EventArgs e) {
            ClearPressListBox(1);  // Clears Lbpress1
            ClearPressListBox(2);  // Clears Lbpress2


            UpdatePressListBoxWithSumPCSByLayer("SAE01PRESS01", txtLbasketC1, txtLayerIDC1, Lbpress1);
            UpdatePressListBoxWithSumPCSByLayer("SAE01PRESS02", txtLbasketC2, txtLayerIDC2, Lbpress2);
        }
        public static void SyncPressData(IAppDbSettings settings, int pressNum, string currj, int currdie, int csawjob) {
            string sourceServer = pressNum == 1 ? "SAE01PRESS01" : "SAE01PRESS02";

            string sourceConnStr = settings.Edw.RawConnectionString;
            string targetConnStr = settings.StackPlan.RawConnectionString;


            string fetchSql = $@"
WITH LayerGrouped AS (
    SELECT
        MAX(id) AS id,
        layer,
        basket_id,
        SUM(pcs) AS total_pcs
    FROM [{sourceServer}].[APEX].[dbo].[LAYER]
    WHERE saw_job_id = @sawjob
    GROUP BY layer, basket_id
),
Numbered AS (
    SELECT *,
           (ROW_NUMBER() OVER (PARTITION BY basket_id ORDER BY layer) -1) AS Ln_basket,
           @sonum AS sonum,
           @dienumber AS dienumber
    FROM LayerGrouped
)
SELECT
    sonum,
    dienumber,
    id,
    layer,
    basket_id,
    total_pcs,
    Ln_basket
FROM Numbered
ORDER BY id DESC;
";

            using (SqlConnection sourceConn = new SqlConnection(sourceConnStr))
            using (SqlCommand fetchCmd = new SqlCommand(fetchSql, sourceConn))
            {
                _ = fetchCmd.Parameters.AddWithValue("@sawjob", csawjob);
                _ = fetchCmd.Parameters.AddWithValue("@sonum", currj);
                _ = fetchCmd.Parameters.AddWithValue("@dienumber", currdie);

                sourceConn.Open();
                using (SqlDataReader reader = fetchCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string sonum = reader["sonum"].ToString();
                        string dienumber = reader["dienumber"].ToString();
                        int id = Convert.ToInt32(reader["id"]);
                        int layer = Convert.ToInt32(reader["layer"]);
                        int basket_id = Convert.ToInt32(reader["basket_id"]);
                        int total_pcs = Convert.ToInt32(reader["total_pcs"]);
                        int ln_basket = Convert.ToInt32(reader["Ln_basket"]);

                        using (SqlConnection targetConn = new SqlConnection(targetConnStr))
                        {
                            string upsertSql = @"
IF EXISTS (
    SELECT 1 FROM LayerSummary
    WHERE sonum = @sonum AND dienumber = @dienumber AND basket_id = @basket_id AND Ln_basket = @ln_basket
)
BEGIN
    UPDATE LayerSummary
    SET total_pcs = @total_pcs, id = @id, layer = @layer, sawjob = @sawjob, pressnum = @pressnum
    WHERE sonum = @sonum AND dienumber = @dienumber AND basket_id = @basket_id AND Ln_basket = @ln_basket
END
ELSE
BEGIN
    INSERT INTO LayerSummary (sonum, dienumber, id, layer, basket_id, total_pcs, Ln_basket, sawjob, pressnum)
    VALUES (@sonum, @dienumber, @id, @layer, @basket_id, @total_pcs, @ln_basket, @sawjob, @pressnum)
END";

                            using (SqlCommand upsertCmd = new SqlCommand(upsertSql, targetConn))
                            {
                                _ = upsertCmd.Parameters.AddWithValue("@sonum", sonum);
                                _ = upsertCmd.Parameters.AddWithValue("@dienumber", dienumber);
                                _ = upsertCmd.Parameters.AddWithValue("@id", id);
                                _ = upsertCmd.Parameters.AddWithValue("@layer", layer);
                                _ = upsertCmd.Parameters.AddWithValue("@basket_id", basket_id);
                                _ = upsertCmd.Parameters.AddWithValue("@total_pcs", total_pcs);
                                _ = upsertCmd.Parameters.AddWithValue("@ln_basket", ln_basket);
                                _ = upsertCmd.Parameters.AddWithValue("@sawjob", csawjob);
                                _ = upsertCmd.Parameters.AddWithValue("@pressnum", pressNum);

                                targetConn.Open();
                                _ = upsertCmd.ExecuteNonQuery();
                            }
                        }
                    }
                }
            }
        }


        private void button35_Click(object sender, EventArgs e) {
            try
            {
                if (!string.IsNullOrWhiteSpace(txtLayerIDC1.Text))
                {
                    string sonum1 = txtCurrJ1.Text.Trim();
                    int dienumber1 = int.Parse(txtDie1.Text.Trim());
                    int csawjob1 = int.Parse(txtLayerIDC1.Text.Trim());

                    SyncPressData(settings, 1, sonum1, dienumber1, csawjob1);
                }

                if (!string.IsNullOrWhiteSpace(txtLayerIDC2.Text))
                {
                    string sonum2 = txtCurrJ2.Text.Trim();
                    int dienumber2 = int.Parse(txtDie2.Text.Trim());
                    int csawjob2 = int.Parse(txtLayerIDC2.Text.Trim());

                    SyncPressData(settings, 2, sonum2, dienumber2, csawjob2);
                }
            }
            catch
            {
            }
        }

        private void button36_Click(object sender, EventArgs e) {

            string sql = @"
    UPDATE ep
    SET linearDencity = CAST(
        CASE 
            WHEN die_data.ActWt > die_data.PrintWt THEN die_data.ActWt
            ELSE die_data.PrintWt
        END AS FLOAT
    )
    FROM epicsProduction2 ep
    INNER JOIN [Epics].[foy].[Die] die_data
        ON CAST(ep.die AS VARCHAR) = die_data.dienum
";

            try
            {
                using (SqlConnection connection = new SqlConnection(settings.StackPlan.RawConnectionString))
                {
                    connection.Open();
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        int rowsAffected = command.ExecuteNonQuery();
                    }
                }
            }
            catch
            {
            }
        }

        private void button37_Click(object sender, EventArgs e) {
            string sql = @"
        UPDATE ep
        SET ep.totalQuantity = ls.sum_total_pcs
        FROM [StackPlan].[dbo].[epicsProduction2] ep
        INNER JOIN (
            SELECT
                pressnum,
                dienumber,
                sonum,
                SUM(total_pcs) AS sum_total_pcs
            FROM [StackPlan].[dbo].[LayerSummary]
            GROUP BY pressnum, dienumber, sonum
        ) ls
        ON ep.pressNum = ls.pressnum
        AND ep.die = ls.dienumber
        AND ep.soNum = ls.sonum
        WHERE ls.sum_total_pcs > ep.totalQuantity;
    ";

            try
            {
                using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    _ = cmd.ExecuteNonQuery();
                }
            }
            catch
            {
            }
        }

        private void button38_Click(object sender, EventArgs e) {
            {
                using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                {
                    using (SqlCommand cmd = new SqlCommand("dbo.UpdateProfileCodeSpacers", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        try
                        {
                            conn.Open();
                            _ = cmd.ExecuteNonQuery();
                        }
                        catch (Exception)
                        {
                        }
                    }
                }
            }
        }

        private void button39_Click(object sender, EventArgs e) {

            string sql = @"
WITH CTE AS (
    SELECT
        *,
        LEAD([tid]) OVER (PARTITION BY [pressnum] ORDER BY [productionorder]) AS NextTid
    FROM [StackPlan].[dbo].[epicsProduction2]
),
ToUpdate AS (
    SELECT tid FROM CTE WHERE [length] > 7619

    UNION ALL

    SELECT NextTid FROM CTE WHERE [length] > 7619 AND NextTid IS NOT NULL
)
UPDATE ep
SET [onNextBasket] = 1
FROM [StackPlan].[dbo].[epicsProduction2] ep
INNER JOIN ToUpdate tu ON ep.tid = tu.tid;
    ";
            try
            {
                using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery(); // Executes the UPDATE

                }
            }
            catch (Exception)
            {
            }
        }


        private void SyncPressWorkordersForAllConfiguredServers() {
            _pressWorkorderSyncService.SyncAllConfiguredPressWorkorders();
        }

        private Task button40Async() {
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
                _ = button40Async();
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


