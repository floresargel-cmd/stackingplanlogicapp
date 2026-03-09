using StackPlan.Application.Abstraction;
using StackPlan.Application.Interfaces;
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


        public Form1() {
            InitializeComponent();
            FormBorderStyle = FormBorderStyle.FixedDialog;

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
            }
            catch (OperationCanceledException)
            {
                // optional: ignore cancellation silently
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error loading data: " + ex.Message,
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
                    RunLoadStepButton17,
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
                _logger.Dispose();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e) {
            _gridLoadCancellationTokenSource?.Cancel();
            _gridLoadCancellationTokenSource?.Dispose();
            base.OnFormClosing(e);
        }

        private CancellationToken BeginGridLoad() {
            _gridLoadCancellationTokenSource?.Cancel();
            _gridLoadCancellationTokenSource?.Dispose();
            _gridLoadCancellationTokenSource = new CancellationTokenSource();
            return _gridLoadCancellationTokenSource.Token;
        }

        private void Form1_Load(object sender, EventArgs e) {
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Stack Plan backend data Processing";
            autoRunTimer = new SysTimer.Timer
            {
                Interval = 3 * 60 * 1000 // 5 minutes in milliseconds changed to 3 minutes
            };
            autoRunTimer.Tick += AutoRunTimer_Tick;
            autoRunTimer.Start();
        }


        public class ProductionQuantities
        {
            public int QuantityInBaskets { get; set; }
            public int TotalQuantity { get; set; }
        }
        public class BasketUpdater
        {
            private readonly string _connectionString;

            public BasketUpdater(string connectionString) {
                _connectionString = connectionString;
            }

            public void UpdateOnNextBasket() {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("dbo.sp_UpdateOnNextBasket", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    try
                    {
                        conn.Open();
                        _ = cmd.ExecuteNonQuery();
                        Console.WriteLine("Stored procedure executed successfully.");
                    }
                    catch (SqlException ex)
                    {
                        Console.Error.WriteLine("SQL Error: " + ex.Message);
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine("General Error: " + ex.Message);
                    }
                }
            }
        }

        private async void RunLoadStepButton1() {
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
        private void RunLoadStepButton2() {
            try
            {
                _logger.Info("Starting production sync from epicsProduction_Test to epicsProduction2.");
                Cursor.Current = Cursors.WaitCursor;
                _productionSyncService.SyncEpicsProductionTestToEpicsProduction2();
            }
            catch (Exception ex)
            {
                _logger.Error("Error during production sync", ex);
                _ = MessageBox.Show(
                    "Production sync failed: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Production sync process ended.");
                Cursor.Current = Cursors.Default;
                _logger.Dispose();
            }
        }
        private async void RunLoadStepButton3() {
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

        private void RunLoadStepButton17() {
            try
            {
                _logger.Info("Starting reorder of production orders and reset of baskets.");
                Cursor.Current = Cursors.WaitCursor;
                _productionOrderService.ReorderProductionOrdersAndResetBaskets();
            }
            catch (Exception ex)
            {
                _logger.Error("Error during reorder of production orders", ex);
                _ = MessageBox.Show(
                    "Reorder failed: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Reorder process ended.");
                _logger.Dispose();
                Cursor.Current = Cursors.Default;
            }
        }

        private void RunLoadStepButton27() {
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                _profileCodeSyncService.UpdateProfileCodeFromDie();
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Profile code update failed: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }

        private void RunLoadStepButton32() {
            try
            {
                _logger.Info("Starting linked server length update.");
                Cursor.Current = Cursors.WaitCursor;
                _linkedServerLengthSyncService.UpdateLengthsFromAllLinkedServers();
            }
            catch (Exception ex)
            {
                _logger.Error("Error during linked server length update", ex);
                _ = MessageBox.Show(
                    "Linked server length update failed: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Linked server length update process ended.");
                _logger.Dispose();
                Cursor.Current = Cursors.Default;
            }
        }

        private void btnLoadData_Click(object sender, EventArgs e) {

            try
            {
                _logger.Info("Manual load initiated by user.");
                Cursor.Current = Cursors.WaitCursor;

                _dataLoadOrchestrator.RunIfNotExecutedToday(
                    "Daily_morning_load",
                    "usp_GetStackLoadPlanFromWorkOrder4B",
                    settings.Edw.RawConnectionString);

            }
            catch (Exception ex)
            {
                _logger.Error("Error during manual load", ex);
                _ = MessageBox.Show(
                    "Load failed: " + ex.Message,
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _logger.Info("Manual load process ended.");
                _logger.Dispose();
                Cursor.Current = Cursors.Default;
            }
        }

        private void btnExitApp_Click(object sender, EventArgs e) {
            _logger.Info("Application exit initiated by user.");
            _logger.Dispose();
            Application.Exit();
        }


        private void button1_Click(object sender, EventArgs e) {
            RunLoadStepButton1();
        }


        private void button2_Click(object sender, EventArgs e) {
            RunLoadStepButton2();
        }

        private void button3_Click(object sender, EventArgs e) {

            RunLoadStepButton3();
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
                _logger.Info("Grid clearing process ended.");
                _logger.Dispose();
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
                _logger.Dispose();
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
                _logger.Info("Finished loading SAW Job and Stack Plan data from Press01 linked server.");
                _logger.Dispose();
                _ = MessageBox.Show(
                    "Finished loading SAW Job and Stack Plan data from Press01 linked server.",
                    "Load Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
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
            }
            catch (OperationCanceledException)
            {
                // ignore cancellation silently
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error loading SAW data: " + ex.Message,
                    "Load Error",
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
                _ = MessageBox.Show(
                    "Finished loading SAW Job and Stack Plan data from Press02 linked server.",
                    "Load Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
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
                _logger.Info("Finished loading SAW Job and Stack Plan data from Press02 linked server.");
                _logger.Dispose();
            }
        }

        private async Task LoadRelatedWorkOrderGridAsync(
            string linkedServerName,
            string sql,
            DataGridView targetGrid,
            string woItem,
            int woLot,
            CancellationToken cancellationToken = default) {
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
                _ = MessageBox.Show(
                    "Finished loading related work order data for selected SAW job.",
                    "Load Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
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
                _logger.Info("Finished processing SAW Job grid row click.");
                _logger.Dispose();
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
                _ = MessageBox.Show(
                    "Finished loading related work order data for selected SAW job.",
                    "Load Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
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
                _logger.Info("Finished processing SAW Job grid (Press02) row click.");
                _logger.Dispose();
            }
        }

        private void dataGridView7_CellClick(object sender, DataGridViewCellEventArgs e) {
            try
            {
                _logger.Info("epicsProduction grid cell clicked, attempting to upsert production data based on selected row.");
                HandleEpicsProductionGridCellClick(dataGridView7, e.RowIndex, 1);
                _ = MessageBox.Show(
                    "Finished processing cell click for epicsProduction grid (Press01).",
                    "Process Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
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
                _logger.Info("Finished processing cell click in epicsProduction grid (Press01).");
                _logger.Dispose();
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
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show(
                    "Error upserting epics production: " + ex.Message,
                    "Upsert Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }


        private void dataGridView8_CellClick(object sender, DataGridViewCellEventArgs e) {
            try
            {
                _logger.Info("epicsProduction grid (Press02) cell clicked, attempting to upsert production data based on selected row.");
                HandleEpicsProductionGridCellClick(dataGridView8, e.RowIndex, 2);
                _ = MessageBox.Show(
                    "Finished processing cell click for epicsProduction grid (Press02).",
                    "Process Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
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
                _logger.Info("Finished processing cell click in epicsProduction grid (Press02).");
                _logger.Dispose();
            }
        }
        private string GetCurrentJobNumber(string query) {


            using (SqlConnection connection = new SqlConnection(settings.StackPlan.RawConnectionString))
            using (SqlCommand command = new SqlCommand(query, connection))
            {
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string sonum = reader["SONUM"].ToString();
                        string soitemnum = reader["SOITEMNUM"].ToString();
                        string lot = reader["LOT"].ToString();

                        return $"{sonum}-{soitemnum}-{lot}";
                    }
                    else
                    {
                        return "No Active Job.";
                    }
                }
            }
        }
        private string GetDieNumberPrefix(string newsonum, string PServer) {
            if (string.IsNullOrWhiteSpace(newsonum) || !newsonum.Contains("-"))
            {
                return null;
            }

            string dieNumPrefix = null;

            string sqlQuery = $@"
        DECLARE @newsonum NVARCHAR(50) = @input;
        DECLARE @wo_item NVARCHAR(50) = LEFT(@newsonum, LEN(@newsonum) - CHARINDEX('-', REVERSE(@newsonum)));
        DECLARE @wo_lot INT = CAST(RIGHT(@newsonum, CHARINDEX('-', REVERSE(@newsonum)) - 1) AS INT);

        SELECT TOP (1)
            CASE 
                WHEN CHARINDEX('-', die_num) > 0 
                THEN LEFT(die_num, CHARINDEX('-', die_num) - 1)
                ELSE die_num
            END AS dienum
        FROM [{PServer}].[APEX].[dbo].[V_WORKORDER]
        WHERE wo_item = @wo_item
          AND wo_lot = @wo_lot;
    ";


            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                _ = cmd.Parameters.AddWithValue("@input", newsonum);

                try
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            dieNumPrefix = reader["dienum"].ToString();
                        }
                    }
                }
                catch (Exception)
                {
                }
            }

            return dieNumPrefix;
        }
        private string GetPCS_NUM(string newsonum, string PServer) {
            if (string.IsNullOrWhiteSpace(newsonum) || !newsonum.Contains("-"))
            {
                return null;
            }

            string PCSNumPrefix = null;

            string sqlQuery = $@"
        DECLARE @newsonum NVARCHAR(50) = @input;
        DECLARE @wo_item NVARCHAR(50) = LEFT(@newsonum, LEN(@newsonum) - CHARINDEX('-', REVERSE(@newsonum)));
        DECLARE @wo_lot INT = CAST(RIGHT(@newsonum, CHARINDEX('-', REVERSE(@newsonum)) - 1) AS INT);

        SELECT TOP (1)
            PCS_NUM
        FROM [{PServer}].[APEX].[dbo].[V_WORKORDER]
        WHERE wo_item = @wo_item
          AND wo_lot = @wo_lot;
    ";


            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                _ = cmd.Parameters.AddWithValue("@input", newsonum);

                try
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            PCSNumPrefix = reader["PCS_NUM"].ToString();
                        }
                    }
                }
                catch (Exception)
                {
                }
            }

            return PCSNumPrefix;
        }
        private void btnStartP2_Click(object sender, EventArgs e) {
            button4_Click(sender, e);
            string query = @"
        SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
        FROM [SAE01PRESS02].[APEX].[dbo].[SAW_JOB]
        WHERE START_DT IS NOT NULL AND STOP_DT IS NULL";

            string newSOnum = GetCurrentJobNumber(query);
            txtCurrJ2.Text = newSOnum;
            query = @"
         SELECT TOP (1) [SONUM],[SOITEMNUM],[LOT]
         FROM [SAE01PRESS02].[APEX].[dbo].[SAW_JOB] 
         WHERE START_DT IS NOT NULL AND STOP_DT IS NOT NULL ORDER BY STOP_DT DESC;";
            newSOnum = GetCurrentJobNumber(query);
            txtPrevJ2.Text = newSOnum;

            query = @"
        SELECT TOP (1) [SONUM], [SOITEMNUM], [LOT]
        FROM [SAE01PRESS01].[APEX].[dbo].[SAW_JOB]
        WHERE START_DT IS NOT NULL AND STOP_DT IS NULL";

            newSOnum = GetCurrentJobNumber(query);
            txtCurrJ1.Text = newSOnum;
            query = @"
         SELECT TOP (1) [SONUM],[SOITEMNUM],[LOT]
         FROM [SAE01PRESS01].[APEX].[dbo].[SAW_JOB] 
         WHERE START_DT IS NOT NULL AND STOP_DT IS NOT NULL ORDER BY STOP_DT DESC;";
            string Sserver = "SAE01PRESS01";
            newSOnum = GetCurrentJobNumber(query);
            txtPrevJ1.Text = newSOnum;
            string newsonum = txtCurrJ1.Text.Trim();
            string dieNum = GetDieNumberPrefix(newsonum, Sserver);

            if (!string.IsNullOrEmpty(dieNum))
            {
                txtDie1.Text = dieNum;
            }
            Sserver = "SAE01PRESS02";
            newsonum = txtCurrJ2.Text.Trim();
            dieNum = GetDieNumberPrefix(newsonum, Sserver);

            if (!string.IsNullOrEmpty(dieNum))
            {
                txtDie2.Text = dieNum;
            }
            Sserver = "SAE01PRESS02";
            newsonum = txtPrevJ2.Text.Trim();
            dieNum = GetDieNumberPrefix(newsonum, Sserver);

            if (!string.IsNullOrEmpty(dieNum))
            {
                txtdieP2.Text = dieNum;
            }
            Sserver = "SAE01PRESS01";
            newsonum = txtPrevJ1.Text.Trim();
            dieNum = GetDieNumberPrefix(newsonum, Sserver);

            if (!string.IsNullOrEmpty(dieNum))
            {
                txtdieP1.Text = dieNum;
            }
            Sserver = "SAE01PRESS01";

            newsonum = txtCurrJ1.Text.Trim();
            string PCSNum = GetPCS_NUM(newsonum, Sserver);

            if (!string.IsNullOrEmpty(PCSNum))
            {
                txtCsawQTY1.Text = PCSNum;
            }
            Sserver = "SAE01PRESS01";

            newsonum = txtPrevJ1.Text.Trim();
            PCSNum = GetPCS_NUM(newsonum, Sserver);

            if (!string.IsNullOrEmpty(PCSNum))
            {
                txtPsawQTY1.Text = PCSNum;
            }
            Sserver = "SAE01PRESS02";

            newsonum = txtCurrJ2.Text.Trim();
            PCSNum = GetPCS_NUM(newsonum, Sserver);

            if (!string.IsNullOrEmpty(PCSNum))
            {
                txtCsawQTY2.Text = PCSNum;
            }
            Sserver = "SAE01PRESS02";

            newsonum = txtPrevJ2.Text.Trim();
            PCSNum = GetPCS_NUM(newsonum, Sserver);

            if (!string.IsNullOrEmpty(PCSNum))
            {
                txtPsawQTY2.Text = PCSNum;
            }
            btnStartP1_Click(sender, e);
            button5_Click(sender, e);
            button20_Click(sender, e);
            button22_Click(sender, e);
            button13_Click(sender, e);
        }

        private void button4_Click(object sender, EventArgs e) {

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






        }
        private string GetProductionOrder(string die, string sonum, int pressNum) {
            string productionOrder = null;

            string sqlQuery = @"
        SELECT TOP 1 productionOrder 
        FROM [StackPlan].[dbo].[epicsProduction2]
        WHERE DIE = @die AND sonum = @sonum AND pressNum = @pressNum;
    ";

            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                _ = cmd.Parameters.AddWithValue("@die", die);
                _ = cmd.Parameters.AddWithValue("@sonum", sonum);
                _ = cmd.Parameters.AddWithValue("@pressNum", pressNum);

                try
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            productionOrder = reader["productionOrder"].ToString();
                        }
                    }
                }
                catch (Exception)
                {
                }
            }

            return productionOrder;
        }
        private void UpdateProductionOrder(TextBox txtDie, TextBox txtCurrJ, int pressNum, TextBox txtCpos, CheckBox chkBox) {
            string dieText = txtDie.Text.Trim();
            string sonum = txtCurrJ.Text.Trim();

            if (!int.TryParse(dieText, out int die))
            {
                chkBox.Checked = false;
                txtCpos.Text = "";
                return;
            }

            string productionOrder = GetProductionOrder(die.ToString(), sonum, pressNum);

            if (!string.IsNullOrEmpty(productionOrder))
            {
                txtCpos.Text = productionOrder;
                chkBox.Checked = true;
            }
            else
            {
                txtCpos.Text = "";
                chkBox.Checked = false;
            }
        }
        private ProductionQuantities GetProductionQuantities(int die, string sonum, int pressNum) {

            ProductionQuantities result = new ProductionQuantities();

            string sqlQuery = @"
        SELECT top 1 quantityInBaskets, totalQuantity 
        FROM [StackPlan].[dbo].[epicsProduction2]
        WHERE DIE = @die AND sonum = @sonum AND pressNum = @pressNum;
    ";
            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                _ = cmd.Parameters.AddWithValue("@die", die);
                _ = cmd.Parameters.AddWithValue("@sonum", sonum);
                _ = cmd.Parameters.AddWithValue("@pressNum", pressNum);

                try
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {

                        if (reader.Read())
                        {
                            /* MessageBox.Show(
                                 $"Raw Values:\nquantityInBaskets = {reader["quantityInBaskets"]}\ntotalQuantity = {reader["totalQuantity"]}",
                                 "Debug");
                            */
                            result.QuantityInBaskets = reader["quantityInBaskets"] != DBNull.Value
                                ? Convert.ToInt32(reader["quantityInBaskets"])
                                : 0;

                            result.TotalQuantity = reader["totalQuantity"] != DBNull.Value
                                ? Convert.ToInt32(reader["totalQuantity"])
                                : 0;
                        }
                        else
                        {
                        }
                    }
                }
                catch (Exception)
                {
                }
            }

            return result;
        }
        private void UpdateQuantities(TextBox txtDie, TextBox txtSonum, int pressNum, TextBox txtIBC, TextBox txtTqty) {
            string dieText = txtDie.Text.Trim();
            string sonum = txtSonum.Text.Trim();

            if (!int.TryParse(dieText, out int die))
            {
                txtIBC.Text = "";
                txtTqty.Text = "";
                return;
            }
            sonum = sonum.Trim();
            ProductionQuantities quantities = GetProductionQuantities(die, sonum, pressNum);

            txtIBC.Text = quantities.QuantityInBaskets.ToString();
            txtTqty.Text = quantities.TotalQuantity.ToString();
        }
        private void btnStartP1_Click(object sender, EventArgs e) {
            UpdateProductionOrder(txtDie1, txtCurrJ1, 1, txtCpos1, chkboxCStackplan1);
            UpdateProductionOrder(txtDie2, txtCurrJ2, 2, txtCpos2, chkboxCStackplan2);
            UpdateProductionOrder(txtdieP1, txtPrevJ1, 1, txtPpos1, chkboxPStackplan1);
            UpdateProductionOrder(txtdieP2, txtPrevJ2, 2, txtPpos2, chkboxPStackplan2);
        }

        private void button5_Click(object sender, EventArgs e) {
            UpdateQuantities(txtDie1, txtCurrJ1, 1, txtIBC1, txtTqtyC1);
            UpdateQuantities(txtDie2, txtCurrJ2, 2, txtIBC2, txtTqtyC2); // optional second press
            UpdateQuantities(txtdieP1, txtPrevJ1, 1, txtIBP1, txtTqtyP1);
            UpdateQuantities(txtdieP2, txtPrevJ2, 2, txtIBP2, txtTqtyP2);
        }


        private void AdjustProductionOrder(
    TextBox txtPrevPos,
    TextBox txtCurrPos,
    TextBox txtPrevSonum,
    TextBox txtPrevDie,
    TextBox txtCurrSonum,
    TextBox txtCurrDie,
    int pressNum) {
            if (int.TryParse(txtPrevPos.Text.Trim(), out int prevPos) &&
                int.TryParse(txtCurrPos.Text.Trim(), out int currPos) &&
                prevPos > currPos)
            {
                string prevSonum = txtPrevSonum.Text.Trim();
                string prevDie = txtPrevDie.Text.Trim();
                string currSonum = txtCurrSonum.Text.Trim();
                string currDie = txtCurrDie.Text.Trim();

                int newProductionOrder = prevPos;

                using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                {
                    conn.Open();
                    using (SqlTransaction tran = conn.BeginTransaction())
                    {
                        try
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE [StackPlan].[dbo].[epicsProduction2]
                        SET productionOrder = @newProductionOrder
                        WHERE sonum = @prevSonum AND DIE = @prevDie AND pressNum = @pressNum;
                    ", conn, tran))
                            {
                                _ = cmd.Parameters.AddWithValue("@newProductionOrder", newProductionOrder);
                                _ = cmd.Parameters.AddWithValue("@prevSonum", prevSonum);
                                _ = cmd.Parameters.AddWithValue("@prevDie", prevDie);
                                _ = cmd.Parameters.AddWithValue("@pressNum", pressNum);
                                _ = cmd.ExecuteNonQuery();
                            }

                            using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE [StackPlan].[dbo].[epicsProduction2]
                        SET productionOrder = @nextProductionOrder
                        WHERE sonum = @currSonum AND DIE = @currDie AND pressNum = @pressNum;
                    ", conn, tran))
                            {
                                _ = cmd.Parameters.AddWithValue("@nextProductionOrder", newProductionOrder + 1);
                                _ = cmd.Parameters.AddWithValue("@currSonum", currSonum);
                                _ = cmd.Parameters.AddWithValue("@currDie", currDie);
                                _ = cmd.Parameters.AddWithValue("@pressNum", pressNum);
                                _ = cmd.ExecuteNonQuery();
                            }

                            tran.Commit();
                        }
                        catch (Exception)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
        }

        private void button6_Click(object sender, EventArgs e) {
            AdjustProductionOrder(txtPpos1, txtCpos1, txtPrevJ1, txtdieP1, txtCurrJ1, txtDie1, 1);
            AdjustProductionOrder(txtPpos2, txtCpos2, txtPrevJ2, txtdieP2, txtCurrJ2, txtDie2, 2);
        }
        private void AdjustPreviousJobIfNeeded(
    TextBox txtCurrPos,
    TextBox txtPrevPos,
    TextBox txtPrevSonum,
    TextBox txtPrevDie,
    int pressNum) {
            if (int.TryParse(txtCurrPos.Text.Trim(), out int currPos) &&
                int.TryParse(txtPrevPos.Text.Trim(), out int prevPos) &&
               /* prevPos != 0 && */ (currPos - prevPos) > 1)
            {
                string prevSonum = txtPrevSonum.Text.Trim();
                string prevDie = txtPrevDie.Text.Trim();
                int newProductionOrder = currPos - 1;

                using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                using (SqlCommand cmd = new SqlCommand(@"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum AND DIE = @prevDie AND pressNum = @pressNum;
        ", conn))
                {
                    _ = cmd.Parameters.AddWithValue("@newProductionOrder", newProductionOrder);
                    _ = cmd.Parameters.AddWithValue("@prevSonum", prevSonum);
                    _ = cmd.Parameters.AddWithValue("@prevDie", prevDie);
                    _ = cmd.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        conn.Open();
                        int rows = cmd.ExecuteNonQuery();
                        if (rows > 0)
                        {
                        }
                        else
                        {
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }
        private void AdjustPreviousJobIfNeededNeg(
   TextBox txtCurrPos,
   TextBox txtPrevPos,
   TextBox txtPrevSonum,
   TextBox txtPrevDie,
   int pressNum) {
            if (int.TryParse(txtCurrPos.Text.Trim(), out int currPos) &&
                int.TryParse(txtPrevPos.Text.Trim(), out int prevPos) &&
                prevPos != 0 && (prevPos - currPos) > 1)
            {
                string prevSonum = txtPrevSonum.Text.Trim();
                string prevDie = txtPrevDie.Text.Trim();
                int newProductionOrder = currPos - 1;

                using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
                using (SqlCommand cmd = new SqlCommand(@"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum AND DIE = @prevDie AND pressNum = @pressNum;
        ", conn))
                {
                    _ = cmd.Parameters.AddWithValue("@newProductionOrder", newProductionOrder);
                    _ = cmd.Parameters.AddWithValue("@prevSonum", prevSonum);
                    _ = cmd.Parameters.AddWithValue("@prevDie", prevDie);
                    _ = cmd.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        conn.Open();
                        int rows = cmd.ExecuteNonQuery();
                        if (rows > 0)
                        {
                        }
                        else
                        {
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }
        private void button7_Click(object sender, EventArgs e) {
            AdjustPreviousJobIfNeeded(txtCpos1, txtPpos1, txtPrevJ1, txtdieP1, 1);
            AdjustPreviousJobIfNeeded(txtCpos2, txtPpos2, txtPrevJ2, txtdieP2, 2);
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

        private void button8_Click(object sender, EventArgs e) {
            AdjustPreviousJobIfNeededNeg(txtCpos1, txtPpos1, txtPrevJ1, txtdieP1, 1);
            AdjustPreviousJobIfNeededNeg(txtCpos2, txtPpos2, txtPrevJ2, txtdieP2, 2);
        }
        private void UpdateTotalQuantityIfSingleGeneric(
    TextBox txtTqty,
    TextBox txtSawQty,
    TextBox txtSonum,
    TextBox txtDie,
    int pressNum) {
            if (txtTqty.Text.Trim() != "1")
            {
                return;
            }

            if (!int.TryParse(txtSawQty.Text.Trim(), out int newTotalQty))
            {
                return;
            }

            string sonum = txtSonum.Text.Trim();
            string die = txtDie.Text.Trim();

            string updateQuery = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET totalQuantity = @newQty
        WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
    ";

            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
            {
                _ = cmd.Parameters.AddWithValue("@newQty", newTotalQty);
                _ = cmd.Parameters.AddWithValue("@sonum", sonum);
                _ = cmd.Parameters.AddWithValue("@die", die);
                _ = cmd.Parameters.AddWithValue("@pressNum", pressNum);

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

        private void button9_Click(object sender, EventArgs e) {
            UpdateTotalQuantityIfSingleGeneric(txtTqtyC1, txtCsawQTY1, txtCurrJ1, txtDie1, 1);
            UpdateTotalQuantityIfSingleGeneric(txtTqtyC2, txtCsawQTY2, txtCurrJ2, txtDie2, 2);
            UpdateTotalQuantityIfSingleGeneric(txtTqtyP1, txtPsawQTY1, txtPrevJ1, txtdieP1, 1);
            UpdateTotalQuantityIfSingleGeneric(txtTqtyP2, txtPsawQTY2, txtPrevJ2, txtdieP2, 2);
        }
        private void InsertPreviousJobIfMissing(
    CheckBox chkboxCurrent,
    CheckBox chkboxPrevious,
    TextBox txtCurrPos,
    TextBox txtPrevSonum,
    TextBox txtPrevDie,
    TextBox txtPrevSawQty,
    int pressNum) {
            if (!chkboxCurrent.Checked)
            {
                return;
            }

            if (!int.TryParse(txtCurrPos.Text.Trim(), out int currPos) || currPos < 1)
            {
                return;
            }

            if (chkboxPrevious.Checked || currPos == 1)
            {
                return;
            }

            int newPrevPos = currPos - 1;

            string sonum = txtPrevSonum.Text.Trim();
            string die = txtPrevDie.Text.Trim();
            string totalQtyStr = txtPrevSawQty.Text.Trim();

            if (!int.TryParse(totalQtyStr, out int totalQty))
            {
                return;
            }

            string checkSql = @"
        SELECT COUNT(*) 
        FROM [StackPlan].[dbo].[epicsProduction2]
        WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
    ";

            string insertSql = @"
        INSERT INTO [StackPlan].[dbo].[epicsProduction2]
            (sonum, DIE, totalQuantity, quantityInBaskets, productionOrder, pressNum,status,onNextLayer,doubleLength)
        VALUES
            (@sonum, @die, @totalQty, 0, @productionOrder, @pressNum,0,1,0);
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
                        return;
                    }
                }

                using (SqlCommand insertCmd = new SqlCommand(insertSql, conn))
                {
                    _ = insertCmd.Parameters.AddWithValue("@sonum", sonum);
                    _ = insertCmd.Parameters.AddWithValue("@die", die);
                    _ = insertCmd.Parameters.AddWithValue("@totalQty", totalQty);
                    _ = insertCmd.Parameters.AddWithValue("@productionOrder", newPrevPos);
                    _ = insertCmd.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        int rows = insertCmd.ExecuteNonQuery();
                        if (rows > 0)
                        {
                        }
                        else
                        {
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        private void button10_Click(object sender, EventArgs e) {
            InsertPreviousJobIfMissing(chkboxCStackplan1, chkboxPStackplan1, txtCpos1, txtPrevJ1, txtdieP1, txtPsawQTY1, 1);

            InsertPreviousJobIfMissing(chkboxCStackplan2, chkboxPStackplan2, txtCpos2, txtPrevJ2, txtdieP2, txtPsawQTY2, 2);
            btnStartP2_Click(sender, e);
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
            if (!chkboxPrev.Checked || chkboxCurr.Checked)
            {
                return; // Only run if previous exists and current is missing
            }

            if (!int.TryParse(txtPpos.Text.Trim(), out int prevPos))
            {
                return;
            }

            int newCpos = prevPos + 1;
            txtCpos.Text = newCpos.ToString(); // update UI

            string sonum = txtCurrSonum.Text.Trim();
            string die = txtCurrDie.Text.Trim();
            string totalQtyStr = txtCurrSawQty.Text.Trim();

            if (!int.TryParse(totalQtyStr, out int totalQty))
            {
                return;
            }

            string checkSql = @"
        SELECT COUNT(*) 
        FROM [StackPlan].[dbo].[epicsProduction2]
        WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
    ";

            string insertSql = @"
        INSERT INTO [StackPlan].[dbo].[epicsProduction2]
            (sonum, DIE, totalQuantity, quantityInBaskets, productionOrder, pressNum,status,onNextLayer,doubleLength)
        VALUES
            (@sonum, @die, @totalQty, 0, @productionOrder, @pressNum,0,1,0);
    ";

            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            {
                conn.Open();

                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    _ = checkCmd.Parameters.AddWithValue("@sonum", sonum);
                    _ = checkCmd.Parameters.AddWithValue("@die", die);
                    _ = checkCmd.Parameters.AddWithValue("@pressNum", pressNum);

                    int exists = (int)checkCmd.ExecuteScalar();
                    if (exists > 0)
                    {
                        return;
                    }
                }

                using (SqlCommand insertCmd = new SqlCommand(insertSql, conn))
                {
                    _ = insertCmd.Parameters.AddWithValue("@sonum", sonum);
                    _ = insertCmd.Parameters.AddWithValue("@die", die);
                    _ = insertCmd.Parameters.AddWithValue("@totalQty", totalQty);
                    _ = insertCmd.Parameters.AddWithValue("@productionOrder", newCpos);
                    _ = insertCmd.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        int rows = insertCmd.ExecuteNonQuery();
                    }
                    catch (Exception)
                    {

                    }
                }
            }
        }

        private void button11_Click(object sender, EventArgs e) {
            InsertMissingCurrentJobIfPreviousExists(chkboxPStackplan1, chkboxCStackplan1, txtPpos1, txtCpos1, txtCurrJ1, txtDie1, txtCsawQTY1, 1);
            InsertMissingCurrentJobIfPreviousExists(chkboxPStackplan2, chkboxCStackplan2, txtPpos2, txtCpos2, txtCurrJ2, txtDie2, txtCsawQTY2, 2);
            btnStartP2_Click(sender, e);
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
                return; // Only run if both checkboxes are unchecked
            }

            txtPpos.Text = "1";
            txtCpos.Text = "2";

            string prevSonum = txtPrevSonum.Text.Trim();
            string prevDie = txtPrevDie.Text.Trim();
            string prevQtyStr = txtPrevQty.Text.Trim();

            string currSonum = txtCurrSonum.Text.Trim();
            string currDie = txtCurrDie.Text.Trim();
            string currQtyStr = txtCurrQty.Text.Trim();

            if (!int.TryParse(prevQtyStr, out int prevQty) || !int.TryParse(currQtyStr, out int currQty))
            {
                return;
            }

            string checkSql = @"
        SELECT COUNT(*) 
        FROM [StackPlan].[dbo].[epicsProduction2]
        WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
    ";

            string insertSql = @"
        INSERT INTO [StackPlan].[dbo].[epicsProduction2]
            (sonum, DIE, totalQuantity, quantityInBaskets, productionOrder, pressNum,status,onNextLayer,doubleLength)
        VALUES
            (@sonum, @die, @qty, 0, @order, @pressNum,0,1,0);
    ";

            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            {
                conn.Open();

                void TryInsert(string sonum, string die, int qty, int order, string label, CheckBox chkbox) {
                    using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                    {
                        _ = checkCmd.Parameters.AddWithValue("@sonum", sonum);
                        _ = checkCmd.Parameters.AddWithValue("@die", die);
                        _ = checkCmd.Parameters.AddWithValue("@pressNum", pressNum);

                        int exists = (int)checkCmd.ExecuteScalar();
                        if (exists > 0)
                        {
                            return;
                        }
                    }

                    using (SqlCommand insertCmd = new SqlCommand(insertSql, conn))
                    {
                        _ = insertCmd.Parameters.AddWithValue("@sonum", sonum);
                        _ = insertCmd.Parameters.AddWithValue("@die", die);
                        _ = insertCmd.Parameters.AddWithValue("@qty", qty);
                        _ = insertCmd.Parameters.AddWithValue("@order", order);
                        _ = insertCmd.Parameters.AddWithValue("@pressNum", pressNum);

                        int rows = insertCmd.ExecuteNonQuery();
                        if (rows > 0)
                        {
                            chkbox.Checked = true;
                        }
                    }
                }

                TryInsert(prevSonum, prevDie, prevQty, 1, "Previous", chkboxPrev);
                TryInsert(currSonum, currDie, currQty, 2, "Current", chkboxCurr);
            }
        }

        private void button12_Click(object sender, EventArgs e) {
            InsertBothJobsIfMissing(chkboxCStackplan1, chkboxPStackplan1, txtCpos1, txtPpos1, txtCurrJ1, txtPrevJ1, txtDie1, txtdieP1, txtCsawQTY1, txtPsawQTY1, 1);

            InsertBothJobsIfMissing(chkboxCStackplan2, chkboxPStackplan2, txtCpos2, txtPpos2, txtCurrJ2, txtPrevJ2, txtDie2, txtdieP2, txtCsawQTY2, txtPsawQTY2, 2);
            btnStartP2_Click(sender, e);
        }
        private void LoadLastBasketId(string sqlServerName, TextBox targetTextBox) {
            string sqlQuery = $@"
        SELECT TOP 1
            l.[BASKET_ID]
        FROM [{sqlServerName}].[APEX].[dbo].[LAYER] l
        JOIN (
            SELECT TOP (1) ID AS SAW_JOB_ID, SONUM, SOITEMNUM, LOT
            FROM [{sqlServerName}].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL AND STOP_DT IS NULL
            ORDER BY START_DT DESC
        ) sj ON l.SAW_JOB_ID = sj.SAW_JOB_ID
        ORDER BY l.ID DESC;
    ";

            /* Choose connection string based on server
            string connectionString = (sqlServerName == "SAE01PRESS01")
                ? connectionString_press1
                : (sqlServerName == "SAE01PRESS02")
                    ? connectionString_press2
                    : null;

            if (connectionString == null)
            {
                MessageBox.Show("Invalid SQL Server name.");
                return;
            }
            */
            using (SqlConnection conn = new SqlConnection(settings.Edw.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                try
                {
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    targetTextBox.Text = result != null && result != DBNull.Value ? result.ToString() : "";
                }
                catch (Exception)
                {
                }
            }
        }
        private void LoadLastBasketIdlayer(string sqlServerName, TextBox targetTextBox) {
            string sqlQuery = $@"
        SELECT TOP 1
            l.SAW_JOB_ID
        FROM [{sqlServerName}].[APEX].[dbo].[LAYER] l
        JOIN (
            SELECT TOP (1) ID AS SAW_JOB_ID, SONUM, SOITEMNUM, LOT
            FROM [{sqlServerName}].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL AND STOP_DT IS NULL
            ORDER BY START_DT DESC
        ) sj ON l.SAW_JOB_ID = sj.SAW_JOB_ID
        ORDER BY l.ID DESC;
    ";

            /* Choose connection string based on server
            string connectionString = (sqlServerName == "SAE01PRESS01")
                ? connectionString_press1
                : (sqlServerName == "SAE01PRESS02")
                    ? connectionString_press2
                    : null;

            if (connectionString == null)
            {
                MessageBox.Show("Invalid SQL Server name.");
                return;
            }
            */
            using (SqlConnection conn = new SqlConnection(settings.Edw.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                try
                {
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    targetTextBox.Text = result != null && result != DBNull.Value ? result.ToString() : "";
                }
                catch (Exception)
                {
                }
            }
        }
        private void LoadLastCompletedBasketId(string sqlServerName, TextBox targetTextBox) {
            string sqlQuery = $@"
        SELECT TOP 1
            l.[BASKET_ID]
        FROM [{sqlServerName}].[APEX].[dbo].[LAYER] l
        JOIN (
            SELECT TOP (1) [ID] AS SAW_JOB_ID, [SONUM], [SOITEMNUM], [LOT]
            FROM [{sqlServerName}].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL AND STOP_DT IS NOT NULL
            ORDER BY STOP_DT DESC
        ) sj ON l.SAW_JOB_ID = sj.SAW_JOB_ID
        ORDER BY l.ID DESC;
    ";

            /* Determine which connection string to use
            string connectionString = (sqlServerName == "SAE01PRESS01")
                ? connectionString_press1
                : (sqlServerName == "SAE01PRESS02")
                    ? connectionString_press2
                    : null;

            if (string.IsNullOrEmpty(connectionString))
            {
                MessageBox.Show("Invalid SQL Server name.");
                return;
            }
            */
            using (SqlConnection conn = new SqlConnection(settings.Edw.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                try
                {
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    targetTextBox.Text = result != null && result != DBNull.Value ? result.ToString() : "";
                }
                catch (Exception)
                {
                }
            }
        }
        private void LoadLastCompletedBasketIdLayer(string sqlServerName, TextBox targetTextBox) {
            string sqlQuery = $@"
        SELECT TOP 1
              l.SAW_JOB_ID
        FROM [{sqlServerName}].[APEX].[dbo].[LAYER] l
        JOIN (
            SELECT TOP (1) [ID] AS SAW_JOB_ID, [SONUM], [SOITEMNUM], [LOT]
            FROM [{sqlServerName}].[APEX].[dbo].[SAW_JOB]
            WHERE START_DT IS NOT NULL AND STOP_DT IS NOT NULL
            ORDER BY STOP_DT DESC
        ) sj ON l.SAW_JOB_ID = sj.SAW_JOB_ID
        ORDER BY l.ID DESC;
    ";

            /* Determine which connection string to use
            string connectionString = (sqlServerName == "SAE01PRESS01")
                ? connectionString_press1
                : (sqlServerName == "SAE01PRESS02")
                    ? connectionString_press2
                    : null;

            if (string.IsNullOrEmpty(connectionString))
            {
                MessageBox.Show("Invalid SQL Server name.");
                return;
            }
            */
            using (SqlConnection conn = new SqlConnection(settings.Edw.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                try
                {
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    targetTextBox.Text = result != null && result != DBNull.Value ? result.ToString() : "";
                }
                catch (Exception)
                {
                }
            }
        }
        private void button13_Click(object sender, EventArgs e) {
            LoadLastBasketId("SAE01PRESS01", txtLbasketC1);
            LoadLastBasketId("SAE01PRESS02", txtLbasketC2);
            LoadLastCompletedBasketId("SAE01PRESS01", txtLbasketP1);
            LoadLastCompletedBasketId("SAE01PRESS02", txtLbasketP2);
            LoadLastCompletedBasketIdLayer("SAE01PRESS01", txtLayerIDP1);
            LoadLastCompletedBasketIdLayer("SAE01PRESS02", txtLayerIDP2);
            LoadLastBasketIdlayer("SAE01PRESS01", txtLayerIDC1);
            LoadLastBasketIdlayer("SAE01PRESS02", txtLayerIDC2);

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
            UpdateCurrentBasketShiftStatus("SAE01PRESS01", settings.Edw.RawConnectionString, settings.StackPlan.RawConnectionString, txtLbasketC1, txtLbasketP1, txtCurrJ1, txtDie1, txtCpos1, 1, txtLayerIDC1);
            UpdateCurrentBasketShiftStatus("SAE01PRESS02", settings.Edw.RawConnectionString, settings.StackPlan.RawConnectionString, txtLbasketC2, txtLbasketP2, txtCurrJ2, txtDie2, txtCpos2, 2, txtLayerIDC2);
            btnStartP2_Click(sender, e);
        }

        private void button16_Click(object sender, EventArgs e) {
            MarkUserForUpdate("admin");
        }

        private void button17_Click(object sender, EventArgs e) {
            RunLoadStepButton17();

        }
        public void LoadSawJobData(
      string sqlServerName,
    TextBox txtLayerIDC2,
    TextBox txtLbasketC2,
    TextBox txtDie2,
    TextBox txtCurrJ2,
    TextBox txtCsawQTY2,
    TextBox txtTemperC1) {
            if (!string.IsNullOrWhiteSpace(txtLayerIDC2.Text) &&
                !string.IsNullOrWhiteSpace(txtLbasketC2.Text) &&
                string.IsNullOrWhiteSpace(txtDie2.Text))
            {

                string query = $@"
            SELECT TOP (1)
                d.name AS DIE,t.name AS Temper,
                wo.WO_ITEM + '-' + wo.WO_LOT AS SONUM,
                wo.PCS_NUM
            FROM [{sqlServerName}].[APEX].[dbo].[SAW_JOB] sj
            JOIN [{sqlServerName}].[APEX].[dbo].[PRESS_JOB] pj ON pj.id = sj.PRESS_JOB_ID
            JOIN [{sqlServerName}].[APEX].[dbo].[WORKORDER] wo ON wo.id = pj.WORKORDER_ID
            JOIN [{sqlServerName}].[APEX].[dbo].[DIE] d ON d.id = wo.DIE_ID
            JOIN [{sqlServerName}].[APEX].[dbo].[TEMPER] t ON t.id = wo.TEMPER_ID
            WHERE sj.START_DT IS NOT NULL AND sj.STOP_DT IS NULL;
        ";

                try
                {
                    using (SqlConnection conn = new SqlConnection(settings.Edw.RawConnectionString))
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        conn.Open();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                txtDie2.Text = reader["DIE"].ToString();
                                txtCurrJ2.Text = reader["SONUM"].ToString();
                                txtCsawQTY2.Text = reader["PCS_NUM"].ToString();
                                txtTemperC1.Text = reader["Temper"].ToString();
                            }
                        }
                    }
                }
                catch (Exception)
                {
                }
            }
        }
        public void LoadSawJobDataP(
      string sqlServerName,
    TextBox txtLayerIDC2,
    TextBox txtLbasketC2,
    TextBox txtDie2,
    TextBox txtCurrJ2,
    TextBox txtCsawQTY2,
            TextBox txtTemperP1) {
            if (!string.IsNullOrWhiteSpace(txtLayerIDC2.Text) &&
                !string.IsNullOrWhiteSpace(txtLbasketC2.Text) &&
                string.IsNullOrWhiteSpace(txtDie2.Text))
            {

                string query = $@"
            SELECT TOP (1)
                d.name AS DIE, t,name
                wo.WO_ITEM + '-' + wo.WO_LOT AS SONUM,
                wo.PCS_NUM
            FROM [{sqlServerName}].[APEX].[dbo].[SAW_JOB] sj
            JOIN [{sqlServerName}].[APEX].[dbo].[PRESS_JOB] pj ON pj.id = sj.PRESS_JOB_ID
            JOIN [{sqlServerName}].[APEX].[dbo].[WORKORDER] wo ON wo.id = pj.WORKORDER_ID
            JOIN [{sqlServerName}].[APEX].[dbo].[DIE] d ON d.id = wo.DIE_ID
            JOIN [{sqlServerName}].[APEX].[dbo].[TEMPER] t ON t.id = wo.TEMPER_ID

            WHERE sj.START_DT IS NOT NULL AND sj.STOP_DT IS NOT NULL;
        ";

                try
                {
                    using (SqlConnection conn = new SqlConnection(settings.Edw.RawConnectionString))
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        conn.Open();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                txtDie2.Text = reader["DIE"].ToString();
                                txtCurrJ2.Text = reader["SONUM"].ToString();
                                txtCsawQTY2.Text = reader["PCS_NUM"].ToString();
                                txtTemperP1.Text = reader["Temper"].ToString();
                            }
                        }
                    }
                }
                catch (Exception)
                {
                }
            }
        }
        private void button18_Click(object sender, EventArgs e) {
            LoadSawJobData("SAE01PRESS02", txtLayerIDC2, txtLbasketC2, txtDie2, txtCurrJ2, txtCsawQTY2, txtTemperC2);
            LoadSawJobDataP("SAE01PRESS02", txtLayerIDP2, txtLbasketP2, txtdieP2, txtPrevJ2, txtPsawQTY2, txtTemperP2);
            LoadSawJobData("SAE01PRESS01", txtLayerIDC1, txtLbasketC1, txtDie1, txtCurrJ1, txtCsawQTY1, txtTemperC1);
            LoadSawJobDataP("SAE01PRESS01", txtLayerIDP1, txtLbasketP1, txtdieP1, txtPrevJ1, txtPsawQTY1, txtTemperP1);
            btnStartP1_Click(sender, e);
            button5_Click(sender, e);
            button13_Click(sender, e);
        }
        private async void AutoRunTimer_Tick(object sender, EventArgs e) {
            _ = await Task.Run(() => Invoke(new EventHandler(button19_Click), this, EventArgs.Empty));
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

        private async void button19_Click(object sender, EventArgs e) {

            if (!await AreAllDatabasesAvailableAsync())
            {
                label50.Text = "Database unavailable. Waiting for retry...";
                progressBar1.Value = 0;
                return; // graceful exit — timer will call again
            }
            label50.Text = "Database available.";
            progressBar1.Minimum = 0;
            progressBar1.Maximum = 34;
            progressBar1.Value = 0;
            progressBar1.ForeColor = Color.Pink;
            btnLoadData_Click(sender, e);
            List<Action> steps = new List<Action>
    {
        () => button17_Click(null, EventArgs.Empty), //0
        () => btnStartP2_Click(null, EventArgs.Empty),//1
        () => button18_Click(null, EventArgs.Empty),//2
        () => button40_Click(null, EventArgs.Empty),//3
        () => button6_Click(null, EventArgs.Empty),//4
        () => button7_Click(null, EventArgs.Empty),//5
        () => button8_Click(null, EventArgs.Empty),//6
        () => button9_Click(null, EventArgs.Empty),//7
        () => button10_Click(null, EventArgs.Empty),//8
        () => button11_Click(null, EventArgs.Empty),//9
        () => button12_Click(null, EventArgs.Empty),//10
        () => button15_Click(null, EventArgs.Empty),//11
        () => button16_Click(null, EventArgs.Empty),//12
        () => button18_Click(null, EventArgs.Empty),// repeated, if intended13
     
        () => button21_Click(null, EventArgs.Empty),//14
        () => button24_Click(null, EventArgs.Empty),//15
        () => button25_Click(null, EventArgs.Empty),//16
        () => button26_Click(null, EventArgs.Empty),//17
        () => button28_Click(null, EventArgs.Empty),//18
         () => button31_Click(null, EventArgs.Empty),//19
         () => button33_Click(null, EventArgs.Empty),//20
         () => button36_Click(null, EventArgs.Empty),//21
         () => button16_Click(null, EventArgs.Empty),//22
         () => button17_Click(null, EventArgs.Empty),//23
         () => button29_Click(null, EventArgs.Empty),//24
         () => button34_Click(null, EventArgs.Empty),//25
         () => button35_Click(null, EventArgs.Empty),//26
         () => button32_Click(null, EventArgs.Empty),//27
         () => button37_Click(null, EventArgs.Empty),//28
         () => button38_Click(null, EventArgs.Empty),//29
         () => button39_Click(null, EventArgs.Empty),//30
         () => button14_Click(null, EventArgs.Empty),//31
           () => button23_Click(null, EventArgs.Empty),//32
         () => button16_Click(null, EventArgs.Empty)//33
    };

            for (int i = 0; i < steps.Count; i++)
            {
                steps[i].Invoke();

                await Task.Delay(100); //change back to 100
                label43.Text = i.ToString();
                progressBar1.Value = i + 1;
            }
            progressBar1.Value = 0;
        }
        private void LoadTemperFromEpicsProduction(TextBox txtDie, TextBox txtSonum, int pressNum, TextBox txtTemperOut) {
            string die = txtDie.Text.Trim();
            string sonum = txtSonum.Text.Trim();

            if (string.IsNullOrWhiteSpace(die) || string.IsNullOrWhiteSpace(sonum))
            {
                return;
            }

            string sql = @"
        SELECT TOP 1 temper
        FROM [StackPlan].[dbo].[epicsProduction2]
        WHERE pressNum = @pressNum AND sonum = @sonum AND DIE = @die;
    ";

            using (SqlConnection conn = new SqlConnection(settings.StackPlan.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                _ = cmd.Parameters.AddWithValue("@pressNum", pressNum);
                _ = cmd.Parameters.AddWithValue("@sonum", sonum);
                _ = cmd.Parameters.AddWithValue("@die", die);

                try
                {
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        txtTemperOut.Text = result.ToString();
                    }
                    else
                    {
                        txtTemperOut.Text = ""; // or some default value
                    }
                }
                catch (Exception)
                {
                    txtTemperOut.Text = "";
                }
            }
        }

        private void button20_Click(object sender, EventArgs e) {
            LoadTemperFromEpicsProduction(txtDie1, txtCurrJ1, 1, txtTemperC1);
            LoadTemperFromEpicsProduction(txtdieP1, txtPrevJ1, 1, txtTemperP1);

            LoadTemperFromEpicsProduction(txtDie2, txtCurrJ2, 2, txtTemperC2);
            LoadTemperFromEpicsProduction(txtdieP2, txtPrevJ2, 2, txtTemperP2);
        }
        private void UpdateTemperForCurrentJob(
      string pressServerName,
      int pressNum,
      TextBox txtSonum,
      TextBox txtDie,
      TextBox txtTemperOutput) {
            string[] parts = txtSonum.Text.Trim().Split('-');
            if (parts.Length < 3)
            {
                txtTemperOutput.Text = "";
                return;
            }

            string woItem = $"{parts[0]}-{parts[1]}";
            if (!int.TryParse(parts[2], out int woLot))
            {
                txtTemperOutput.Text = "";
                return;
            }

            string query = $@"
        SELECT TOP 1 t.name AS TemperName
        FROM [{pressServerName}].[APEX].[dbo].[V_WORKORDER] w
        JOIN [{pressServerName}].[APEX].[dbo].[TEMPER] t ON t.id = w.temper_id
        WHERE w.WO_ITEM = @woItem AND w.WO_LOT = @woLot;
    ";

            string temperName = "";

            using (SqlConnection conn = new SqlConnection(settings.Edw.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                _ = cmd.Parameters.AddWithValue("@woItem", woItem);
                _ = cmd.Parameters.AddWithValue("@woLot", woLot);

                try
                {
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    temperName = result?.ToString() ?? "";
                    txtTemperOutput.Text = temperName;
                }
                catch (Exception)
                {
                    txtTemperOutput.Text = "";
                    return;
                }
            }

            if (!string.IsNullOrEmpty(temperName))
            {
                string updateSql = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET temper = @temper
            WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
        ";

                using (SqlConnection conn2 = new SqlConnection(settings.StackPlan.RawConnectionString))
                using (SqlCommand cmd2 = new SqlCommand(updateSql, conn2))
                {
                    _ = cmd2.Parameters.AddWithValue("@temper", temperName);
                    _ = cmd2.Parameters.AddWithValue("@sonum", txtSonum.Text.Trim());
                    _ = cmd2.Parameters.AddWithValue("@die", txtDie.Text.Trim());
                    _ = cmd2.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        conn2.Open();
                        _ = cmd2.ExecuteNonQuery();
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }


        private void button22_Click(object sender, EventArgs e) {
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
            string serverName = "SAE01PRESS02";  // Or get dynamically if needed
            LoadExtrusionData(serverName, txtExtJ2, txtdieE2, txtTqtyE2, txtTemperE2);
            serverName = "SAE01PRESS01";
            LoadExtrusionData(serverName, txtExtJ1, txtdieE1, txtTqtyE1, txtTemperE1);

            UpdateProductionOrder(txtdieE1, txtExtJ1, 1, txtEpos1, chkboxEStackplan1);
            UpdateProductionOrder(txtdieE2, txtExtJ2, 2, txtEpos2, chkboxEStackplan2);

            UpdateEpos(txtCurrJ2, txtExtJ2, txtDie2, txtdieE2, txtEpos2, txtCpos2);
            UpdateEpos(txtCurrJ1, txtExtJ1, txtDie1, txtdieE1, txtEpos1, txtCpos1);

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
            UpdateTotalQuantityIfLess(txtTqtyC1, txtCsawQTY1, txtCurrJ1, txtDie1, 1);

            UpdateTotalQuantityIfLess(txtTqtyC2, txtCsawQTY2, txtCurrJ2, txtDie2, 2);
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
        public void SyncPressWorkorders(string pressServer) {

            string sql = $@"
INSERT INTO [StackPlan].[dbo].[epicsProduction2] (
      sonum,
      pressnum,
      die,
      productionOrder,
      totalQuantity,
      length,
      temper
)
SELECT 
      (wo.wo_item + '-' + CAST(wo.wo_lot AS VARCHAR))           AS sonum,
      wo.press_id                                               AS pressnum,
      die.name                                                  AS die,
      (
         SELECT COALESCE(MAX(ep.productionOrder), 0) + 1
         FROM [StackPlan].[dbo].[epicsProduction2] ep
         WHERE ep.pressnum = wo.press_id
      )                                                         AS productionOrder,
      wo.pcs_num,
      wo.pcs_len,
      temper.name
    
FROM [{pressServer}].[APEX].[dbo].[V_WORKORDER_INFO] info
JOIN [{pressServer}].[APEX].[dbo].[WORKORDER] wo 
      ON wo.id = info.id
LEFT JOIN [{pressServer}].[APEX].[dbo].[DIE] die 
      ON wo.die_id = die.id
LEFT JOIN [{pressServer}].[APEX].[dbo].[TEMPER] temper 
      ON wo.temper_id = temper.id
WHERE wo.READY = '1'
  AND wo.WORKORDER_STATUS_ID IN ('1', '40')
  AND NOT EXISTS (
        SELECT 1 
        FROM [StackPlan].[dbo].[epicsProduction2] ep
        WHERE ep.sonum    = (wo.wo_item + '-' + CAST(wo.wo_lot AS VARCHAR))
          AND ep.pressnum = wo.press_id
          AND ep.die      = die.name
  )
ORDER BY wo.READY_DT;
";

            using (SqlConnection con = new SqlConnection(settings.StackPlan.RawConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                con.Open();
                int rows = cmd.ExecuteNonQuery();
            }
        }

        private void button40_Click(object sender, EventArgs e) {
            SyncPressWorkorders("SAE01PRESS01");
            SyncPressWorkorders("SAE01PRESS02");
        }
    }
}


