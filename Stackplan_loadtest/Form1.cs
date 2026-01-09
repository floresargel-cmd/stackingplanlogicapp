using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Security.Policy;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace Stackplan_loadtest
{
    public partial class Form1 : Form
    {
        private Timer autoRunTimer;
        private static string connectionString = "Data Source=SAE01MSSQL01;Initial Catalog=EDW;User ID=peadm2;Password=peadm2;"; //edw database
        private static string connectionString_stackplan = "Data Source=SAE01MSSQL01;Initial Catalog=StackPlan;User ID=peadm2;Password=peadm2;";//live stack[lan database
        private static string connectionString_Teststackedplan = "Data Source=SAE01MSSQL01;Initial Catalog=StackPlan;User ID=peadm2;Password=peadm2;";
        //  private string connectionString_Teststackedplan = "Data Source=SVG01MSSQL09;Initial Catalog=StackPlan;User ID=peadm2;Password=peadm2;";// development test database
        public Form1()
        {
            InitializeComponent();
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

        }

        private void Form1_Load(object sender, EventArgs e)
        {
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "Stack Plan backend data Processing";
            autoRunTimer = new Timer();
            autoRunTimer.Interval = 3 * 60 * 1000; // 5 minutes in milliseconds changed to 3 minutes
            autoRunTimer.Tick += AutoRunTimer_Tick;
            autoRunTimer.Start();
        }
        public class EpicsProduction_Test
        {
            public int tId { get; set; }
            public string Temper { get; set; }
            public int PressNum { get; set; }
            public int OnNextBasket { get; set; }
        }
        public class JobInfo
        {
            public string Sonum { get; set; }
            public int Position { get; set; }
        }
        public class JobSummary
        {
            public string DieNum { get; set; }
            public string WO_Item { get; set; }
            public string BasketNum { get; set; }
            public int TotalGoodPcs { get; set; }
            public int Qty { get; set; }
        }
        public class ProductionQuantities
        {
            public int QuantityInBaskets { get; set; }
            public int TotalQuantity { get; set; }
        }
        public class BasketUpdater
        {
            private readonly string _connectionString;

            public BasketUpdater(string connectionString)
            {
                _connectionString = connectionString;
            }

            public void UpdateOnNextBasket()
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("dbo.sp_UpdateOnNextBasket", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    try
                    {
                        conn.Open();
                        cmd.ExecuteNonQuery();
                        Console.WriteLine("Stored procedure executed successfully.");
                    }
                    catch (SqlException ex)
                    {
                        Console.Error.WriteLine("SQL Error: " + ex.Message);
                        // Handle or log the error as needed
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine("General Error: " + ex.Message);
                        // Handle or log the error as needed
                    }
                }
            }
        }

        private void btnLoadData_Click(object sender, EventArgs e)
        {
           
            try
            {
                Cursor.Current = Cursors.WaitCursor; // Change cursor to hourglass

                // this is the connection for the following stored procedures "connectionString"
                // for the first one, check if day of today is NOT equal to day of last_run,
                // if it's not equal, run script then make date of last_run = today
                RunIfNotExecutedToday("Daily_morning_load", "usp_GetStackLoadPlanFromWorkOrder4B", connectionString);

                // the following runs every time this runs -- schedule every 5 minutes
              ///////  ExecuteStoredProcedure("UpdateProductionOrderByPressNum", connectionString_stackplan);
              ///////  ExecuteStoredProcedure("sp_UpdateOnNextBasket", connectionString_stackplan);
                // button2_Click(null, EventArgs.Empty);
            }
            finally
            {
                Cursor.Current = Cursors.Default; // Restore cursor to default
            }
           // MessageBox.Show("master load complete.");
        }
        public void RunIfNotExecutedToday(string syncKey, string storedProcedureName, string connectionString)
        {
            
            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            {
                conn.Open();

                // Step 1: Get last_run for the given sync_key
                using (SqlCommand checkCmd = new SqlCommand(@"
            SELECT CAST(last_run AS DATE) 
            FROM sync_config 
            WHERE sync_key = @sync_key", conn))
                {
                    checkCmd.Parameters.AddWithValue("@sync_key", syncKey);
                    var result = checkCmd.ExecuteScalar();

                    DateTime today = DateTime.Today;

                    // If no row found, treat as first run
                    bool shouldRun = result == null || Convert.ToDateTime(result) != today;

                    if (shouldRun)
                    {
                        // Step 2: Run the script or stored procedure
                        using (SqlConnection connx = new SqlConnection(connectionString))
                        {
                            connx.Open();
                            using (SqlCommand runCmd = new SqlCommand(storedProcedureName, connx))
                            {
                                runCmd.CommandType = CommandType.StoredProcedure;
                                runCmd.ExecuteNonQuery();
                                TruncateTable("epicsProduction2", connectionString_Teststackedplan);
                            }
                        }
                        button2_Click(null, EventArgs.Empty);
                        button17_Click(null, EventArgs.Empty);
                        button27_Click(null, EventArgs.Empty);
                        button32_Click(null, EventArgs.Empty);

                        // Step 3: Update or insert last_run to today's date and time
                        using (SqlCommand updateCmd = new SqlCommand(@"
                    MERGE sync_config AS target
                    USING (SELECT @sync_key AS sync_key, GETDATE() AS last_run) AS source
                    ON target.sync_key = source.sync_key
                    WHEN MATCHED THEN 
                        UPDATE SET last_run = source.last_run
                    WHEN NOT MATCHED THEN
                        INSERT (sync_key, last_run) VALUES (source.sync_key, source.last_run);", conn))
                        {
                            updateCmd.Parameters.AddWithValue("@sync_key", syncKey);
                            updateCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
           
        }
        public void TruncateTable(string tableName, string connectionString)
        {
            string truncateSql = $"TRUNCATE TABLE [{tableName}]";

            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(truncateSql, conn))
            {
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        private int SafeInt(object value)
        {
            return value == DBNull.Value || value == null ? 0 : Convert.ToInt32(value);
        }
        private DataTable ConvertSummaryListToDataTable(List<JobSummary> summary)
        {
            var dt = new DataTable();
            dt.Columns.Add("DieNum", typeof(string));
            dt.Columns.Add("WO_Item", typeof(string));
            dt.Columns.Add("BasketNum", typeof(string));
            dt.Columns.Add("TotalGoodPcs", typeof(int));
            dt.Columns.Add("Qty", typeof(int));

            foreach (var item in summary)
            {
                dt.Rows.Add(item.DieNum, item.WO_Item, item.BasketNum, item.TotalGoodPcs, item.Qty);
            }

            return dt;
        }
        public void ExecuteStoredProcedure(string storedProcedureName, string connectionString)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    using (SqlCommand cmd = new SqlCommand(storedProcedureName, conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                LogErrorToDatabase(ex, storedProcedureName, connectionString);
            }
        }
        private void ProcessJobsTable(DataTable table)
        {
            foreach (DataRow row in table.Rows)
            {
                var press = row["Press"];
                var jobId = row["Press_Job_ID"];
                var startTime = row["Press_Job_Start"];
                var dieNum = row["DieNum"];

                Console.WriteLine($"Press: {press}, Job ID: {jobId}, Start Time: {startTime}, DieNum: {dieNum}");
            }
        }

        private void btnExitApp_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void dataGridView3_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            button1.Enabled = false;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString_stackplan))
                {
                    string query = "SELECT * FROM epicsProduction_Test"; // You can customize this query

                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    DataTable dataTable = new DataTable();
                    adapter.Fill(dataTable);

                    dataGridView1.DataSource = dataTable;
                }
            }
            catch (Exception )
            {
               // MessageBox.Show("Error loading data: " + ex.Message);
            }
            finally
            {
                button1.Enabled = true;
            }
        }
        private void StyleGrid(DataGridView grid)
        {
            grid.EnableHeadersVisualStyles = false;

            // Header style
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.SteelBlue;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);

            // Alternating row style
            grid.RowsDefaultCellStyle.BackColor = Color.White;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.LightGray;

            // Selection style
            grid.DefaultCellStyle.SelectionBackColor = Color.DarkBlue;
            grid.DefaultCellStyle.SelectionForeColor = Color.White;

            // Auto size columns
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        }

        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                DataTable sourceTable = new DataTable();

                // 1. Read data from source DB
                using (SqlConnection sourceConn = new SqlConnection(connectionString_stackplan))
                {
                    string selectQuery = "SELECT * FROM epicsProduction_Test where completed = 0  order by pressnum,productionOrder  ";
                    using (SqlDataAdapter adapter = new SqlDataAdapter(selectQuery, sourceConn))
                    {
                        adapter.Fill(sourceTable);
                    }
                }

                using (SqlConnection destConn = new SqlConnection(connectionString_Teststackedplan))
                {
                    destConn.Open();

                    foreach (DataRow row in sourceTable.Rows)
                    {
                        string die = row["die"].ToString();
                        string soNum = row["soNum"].ToString();

                        // 2. Check if record exists by die + soNum
                        string checkQuery = "SELECT COUNT(*) FROM epicsProduction2 WHERE die = @die AND soNum = @soNum";
                        using (SqlCommand checkCmd = new SqlCommand(checkQuery, destConn))
                        {
                            checkCmd.Parameters.AddWithValue("@die", die);
                            checkCmd.Parameters.AddWithValue("@soNum", soNum);

                            int exists = (int)checkCmd.ExecuteScalar();

                            if (exists == 0)
                            {
                                // INSERT (no tid)
                                string insertQuery = @"
INSERT INTO epicsProduction2 (
    pressNum, die, productionOrder, status, totalQuantity, quantityInBaskets, temper,
    length, linearDencity, profileSpacing, doubleLength, inComb, onNextBasket, onNextLayer,
    scheduleDate, scheduleShift, soNum, isVirtual, billetsNo, billetLength, billetButtLength,
    scrapFrontLength, scrapRearLength, runOutLength, dieMultiplicity, baskets
)
SELECT
    @pressNum,
    @die,
    @productionOrder,
    CASE 
        WHEN ISNULL(@quantityInBaskets, 0) >= @totalQuantity THEN 2
        ELSE @status
    END,
   ISNULL(@totalQuantity,1),
    ISNULL(@quantityInBaskets, 0),
    @temper,
    @length,
    @linearDencity,
    @profileSpacing,
    @doubleLength,
    @inComb,
    @onNextBasket,
    @onNextLayer,
    CAST(@scheduleDate AS date),
    @scheduleShift,
    @soNum,
    @isVirtual,
    @billetsNo,
    @billetLength,
    @billetButtLength,
    @scrapFrontLength,
    @scrapRearLength,
    @runOutLength,
    @dieMultiplicity,
    @baskets;
";

                                using (SqlCommand insertCmd = new SqlCommand(insertQuery, destConn))
                                {
                                    AddParameters(insertCmd, row, includeTid: false);
                                    insertCmd.ExecuteNonQuery();
                                }
                            }
                            else
                            {
                                // UPDATE by die + soNum
                                string updateQuery = @"
UPDATE epicsProduction2
SET
    pressNum = @pressNum,
    productionOrder = @productionOrder,
    totalQuantity = ISNULL(@totalQuantity,1),
    quantityInBaskets = ISNULL(@quantityInBaskets, 0),
    temper = @temper,
    length = @length,
    linearDencity = @linearDencity,
    profileSpacing = @profileSpacing,
    doubleLength = @doubleLength,
    inComb = @inComb,
    onNextBasket = @onNextBasket,
    onNextLayer = @onNextLayer,
    scheduleDate = CAST(@scheduleDate AS date),
    scheduleShift = @scheduleShift,
    isVirtual = @isVirtual,
    billetsNo = @billetsNo,
    billetLength = @billetLength,
    billetButtLength = @billetButtLength,
    scrapFrontLength = @scrapFrontLength,
    scrapRearLength = @scrapRearLength,
    runOutLength = @runOutLength,
    dieMultiplicity = @dieMultiplicity,
    baskets = @baskets,
    status = CASE 
                WHEN ISNULL(@quantityInBaskets, 0) >= @totalQuantity THEN 2
                ELSE @status
             END
WHERE die = @die AND soNum = @soNum;
";

                                using (SqlCommand updateCmd = new SqlCommand(updateQuery, destConn))
                                {
                                    AddParameters(updateCmd, row, includeTid: false); // no tid needed
                                    updateCmd.ExecuteNonQuery();
                                }

                            }
                        }
                    }

                    // 3. Update the 'users' table
                    string updateUserQuery = "UPDATE users SET needsupdate = 1 WHERE login = 'admin'";
                    using (SqlCommand updateUserCmd = new SqlCommand(updateUserQuery, destConn))
                    {
                        updateUserCmd.ExecuteNonQuery();
                    }

                   // MessageBox.Show("Sync complete.");
                }
            }
            catch (Exception )
            {
               // System.Diagnostics.Debug.Print(ex.Message);
              //  MessageBox.Show("Error: " + ex.Message);
            }
        }
        private void AddParameters(SqlCommand cmd, DataRow row, bool includeTid)
        {
            if (includeTid)
                cmd.Parameters.AddWithValue("@tid", row["tid"]);
            cmd.Parameters.AddWithValue("@pressNum", row["pressNum"]);
            cmd.Parameters.AddWithValue("@die", row["die"]);
            cmd.Parameters.AddWithValue("@productionOrder", row["productionOrder"]);
            cmd.Parameters.AddWithValue("@status", row["status"]);
            cmd.Parameters.AddWithValue("@totalQuantity", row["totalQuantity"]);
            cmd.Parameters.AddWithValue("@quantityInBaskets", row["quantityInBaskets"]);
            cmd.Parameters.AddWithValue("@temper", row["temper"]);
            cmd.Parameters.AddWithValue("@length", row["billetLength"]);
            cmd.Parameters.AddWithValue("@linearDencity", row["linearDencity"]);
            cmd.Parameters.AddWithValue("@profileSpacing", row["profileSpacing"]);
            cmd.Parameters.AddWithValue("@doubleLength",0);
            cmd.Parameters.AddWithValue("@inComb", row["inComb"]);
            cmd.Parameters.AddWithValue("@onNextBasket", row["onNextBasket"]);
            cmd.Parameters.AddWithValue("@onNextLayer", 1);
            cmd.Parameters.AddWithValue("@scheduleDate", row["scheduleDate"]);
            cmd.Parameters.AddWithValue("@scheduleShift", row["scheduleShift"]);
            cmd.Parameters.AddWithValue("@soNum", row["soNum"]);
            cmd.Parameters.AddWithValue("@isVirtual", row["isVirtual"]);
            cmd.Parameters.AddWithValue("@billetsNo", row["billetsNo"]);
            cmd.Parameters.AddWithValue("@billetLength", row["billetLength"]);
            cmd.Parameters.AddWithValue("@billetButtLength", row["billetButtLength"]);
            cmd.Parameters.AddWithValue("@scrapFrontLength", row["scrapFrontLength"]);
            cmd.Parameters.AddWithValue("@scrapRearLength", row["scrapRearLength"]);
            cmd.Parameters.AddWithValue("@runOutLength", row["runOutLength"]);
            cmd.Parameters.AddWithValue("@dieMultiplicity", row["dieMultiplicity"]);
            cmd.Parameters.AddWithValue("@baskets", row["baskets"]);
        }
        private void LogErrorToDatabase(Exception ex, string storedProcedureName, string connectionString)
        {
            string insertSql = @"
        INSERT INTO ErrorLogs (StoredProcedureName, ErrorMessage, StackTrace)
        VALUES (@ProcName, @ErrorMessage, @StackTrace);
    ";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@ProcName", storedProcedureName ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@ErrorMessage", ex.Message);
                    cmd.Parameters.AddWithValue("@StackTrace", ex.StackTrace ?? (object)DBNull.Value);

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                // Avoid throwing exceptions in error logging
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {

            button3.Enabled = false;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                {
                    string query = "SELECT * FROM epicsProduction2 order by pressnum, productionorder asc"; // You can customize this query

                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    DataTable dataTable = new DataTable();
                    adapter.Fill(dataTable);

                    dataGridView4.DataSource = dataTable;
                }
            }
            catch (Exception )
            {
              //  MessageBox.Show("Error loading data: " + ex.Message);
            }
            finally
            {
                button3.Enabled = true;
            }
        }

        private void btntemperupdate_Click(object sender, EventArgs e)
        {
            // string query = "SELECT * FROM [SAE01PRESS01].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN]";
        }
        private void LoadGridView7()
        {
            string query = "SELECT * FROM [SAE01PRESS01].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN]";
            LoadDataToGrid(query, dataGridView7);
        }

        private void LoadGridView8()
        {
            string query = "SELECT * FROM [SAE01PRESS02].[APEX].[dbo].[V_SAW_JOB_FOR_STACKPLAN]";
            LoadDataToGrid(query, dataGridView8);
        }
        private void LoadDataToGrid(string query, DataGridView targetGridView)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                    DataTable table = new DataTable();
                    adapter.Fill(table);
                    targetGridView.DataSource = table;
                }
            }
            catch (Exception )
            {
              //  MessageBox.Show("Error loading data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnClearGrid_Click(object sender, EventArgs e)
        {
            dataGridView1.Columns.Clear();
            dataGridView2.Columns.Clear();
            dataGridView3.Columns.Clear();
            dataGridView4.Columns.Clear();
            dataGridView5.Columns.Clear();
            dataGridView6.Columns.Clear();
            dataGridView7.Columns.Clear();
            dataGridView8.Columns.Clear();
            dataGridView9.Columns.Clear();
            dataGridView10.Columns.Clear();
        }

        private void btncompleted_Click(object sender, EventArgs e)
        {

            try
            {
                Cursor.Current = Cursors.WaitCursor;

                // Step 1: Load data from EDW using the full union SQL query
                DataTable edwData = new DataTable();
                using (SqlConnection edwConn = new SqlConnection(connectionString))
                {
                    edwConn.Open();

                    string query = @"
                SELECT 
                    ewo.SONum, 
                    ewo.SOItemNum, 
                    ewo.Lot, 
                    pj.Start_Time, 
                    sj.Completed_Dt, 
                    ewo.SchedDt, 
                    ewo.DieNum, 
                    ewo.CopyNum,
                    CONCAT(
                        CAST(ewo.SONum AS VARCHAR(100)) COLLATE Latin1_General_CI_AS,
                        '-', 
                        CAST(ewo.SOItemNum AS VARCHAR(100)) COLLATE Latin1_General_CI_AS,
                        '-', 
                        CAST(ewo.Lot AS VARCHAR(100)) COLLATE Latin1_General_CI_AS
                    ) AS neSoNum,
                    ewo.Press
                FROM SAE01PRESS02.APEX.dbo.Press_Job pj
                JOIN SAE01PRESS02.APEX.dbo.Saw_Job sj 
                    ON pj.ID = sj.Press_Job_ID
                JOIN EPICS.foy.WorkOrder ewo 
                    ON ewo.SONum = sj.SONum 
                    AND ewo.SOItemNum = sj.SOItemNum 
                    AND ewo.Lot = sj.Lot
                WHERE CAST(pj.Start_Time AS DATE) = CAST(GETDATE() AS DATE)
                    AND sj.Completed_Dt IS NOT NULL

                UNION

                SELECT 
                    ewo.SONum, 
                    ewo.SOItemNum, 
                    ewo.Lot, 
                    pj.Start_Time, 
                    sj.Completed_Dt, 
                    ewo.SchedDt, 
                    ewo.DieNum, 
                    ewo.CopyNum,
                    CONCAT(
                        CAST(ewo.SONum AS VARCHAR(100)) COLLATE Latin1_General_CI_AS,
                        '-', 
                        CAST(ewo.SOItemNum AS VARCHAR(100)) COLLATE Latin1_General_CI_AS,
                        '-', 
                        CAST(ewo.Lot AS VARCHAR(100)) COLLATE Latin1_General_CI_AS
                    ) AS neSoNum,
                    ewo.Press
                FROM SAE01PRESS01.APEX.dbo.Press_Job pj
                JOIN SAE01PRESS01.APEX.dbo.Saw_Job sj 
                    ON pj.ID = sj.Press_Job_ID
                JOIN EPICS.foy.WorkOrder ewo 
                    ON ewo.SONum = sj.SONum 
                    AND ewo.SOItemNum = sj.SOItemNum 
                    AND ewo.Lot = sj.Lot
                WHERE CAST(pj.Start_Time AS DATE) = CAST(GETDATE() AS DATE)
                    AND sj.Completed_Dt IS NOT NULL

                ORDER BY Completed_Dt DESC;
            ";

                    using (SqlCommand cmd = new SqlCommand(query, edwConn))
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        adapter.Fill(edwData);
                    }
                }

                // Step 2: Update StackPlan if record exists
                using (SqlConnection stackPlanConn = new SqlConnection(connectionString_Teststackedplan))
                {
                    stackPlanConn.Open();

                    foreach (DataRow row in edwData.Rows)
                    {
                        string checkQuery = @"
                    SELECT COUNT(*) 
                    FROM epicsproduction2 
                    WHERE die = @DieNum AND pressnum = @Press AND sonum = @NeSoNum";

                        using (SqlCommand checkCmd = new SqlCommand(checkQuery, stackPlanConn))
                        {
                            checkCmd.Parameters.AddWithValue("@DieNum", row["DieNum"]);
                            checkCmd.Parameters.AddWithValue("@Press", row["Press"]);
                            checkCmd.Parameters.AddWithValue("@NeSoNum", row["neSoNum"]);

                            int count = (int)checkCmd.ExecuteScalar();

                            if (count > 0)
                            {
                                string updateQuery = @"
                            UPDATE epicsproduction2
                            SET status = 5
                            WHERE die = @DieNum AND pressnum = @Press AND sonum = @NeSoNum";

                                using (SqlCommand updateCmd = new SqlCommand(updateQuery, stackPlanConn))
                                {
                                    updateCmd.Parameters.AddWithValue("@DieNum", row["DieNum"]);
                                    updateCmd.Parameters.AddWithValue("@Press", row["Press"]);
                                    updateCmd.Parameters.AddWithValue("@NeSoNum", row["neSoNum"]);

                                    updateCmd.ExecuteNonQuery();
                                }
                            }
                        }
                    }
                }

               // MessageBox.Show("Update complete.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception)
            {
                //MessageBox.Show("An error occurred:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void btnLoadSAW1_Click(object sender, EventArgs e)
        {
            LoadSAWData("SELECT * FROM [SAE01PRESS01].[APEX].[dbo].[V_saw_JOB]", dataGridView2);
            LoadGridView7();
            StyleGrid(dataGridView7);
        }


        private void LoadSAWData(string query, DataGridView targetGridView)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                using (SqlDataAdapter adapter = new SqlDataAdapter(query, connection))
                {
                    DataTable table = new DataTable();
                    adapter.Fill(table);
                    targetGridView.DataSource = table;
                }
            }
            catch (Exception )
            {
             //   MessageBox.Show("Error loading data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnLoadSAW2_Click(object sender, EventArgs e)
        {
            LoadSAWData("SELECT * FROM [SAE01PRESS02].[APEX].[dbo].[V_saw_JOB]", dataGridView3);
            LoadGridView8();
            StyleGrid(dataGridView8);
        }

        private void dataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void dataGridView2_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dataGridView2.Rows[e.RowIndex];

                string sonum = row.Cells["sonum"].Value?.ToString();
                string soitemnum = row.Cells["soitemnum"].Value?.ToString();

                if (!string.IsNullOrEmpty(sonum) && !string.IsNullOrEmpty(soitemnum))
                {
                    string wo_item = $"{sonum}-{soitemnum}";

                    int wo_lot = Convert.ToInt32(row.Cells["lot"].Value);

                    LoadRelatedDataToGrid5(wo_item, wo_lot);
                }
                StyleGrid(dataGridView5);
            }
        }
        private void LoadRelatedDataToGrid5(string wo_item, int wo_lot)
        {
            string query = @"
        SELECT * 
        FROM [SAE01PRESS01].[APEX].[dbo].[V_WORKORDER] 
        WHERE wo_item = @wo_item AND wo_lot = @wo_lot";

            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@wo_item", wo_item);
                cmd.Parameters.AddWithValue("@wo_lot", wo_lot);

                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                DataTable table = new DataTable();
                adapter.Fill(table);
                dataGridView5.DataSource = table;
            }
        }
        private void LoadRelatedDataToGrid6(string wo_item, int wo_lot)
        {
            string query = @"
        SELECT * 
        FROM [SAE01PRESS02].[APEX].[dbo].[V_WORKORDER] 
        WHERE wo_item = @wo_item AND wo_lot = @wo_lot";

            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@wo_item", wo_item);
                cmd.Parameters.AddWithValue("@wo_lot", wo_lot);

                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                DataTable table = new DataTable();
                adapter.Fill(table);
                dataGridView6.DataSource = table;
            }
        }
        private void dataGridView3_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dataGridView3.Rows[e.RowIndex];

                string sonum = row.Cells["sonum"].Value?.ToString();
                string soitemnum = row.Cells["soitemnum"].Value?.ToString();

                if (!string.IsNullOrEmpty(sonum) && !string.IsNullOrEmpty(soitemnum))
                {
                    string wo_item = $"{sonum}-{soitemnum}";

                    if (int.TryParse(row.Cells["lot"].Value?.ToString(), out int wo_lot))
                    {
                        LoadRelatedDataToGrid6(wo_item, wo_lot);
                    }
                    else
                    {
                 //       MessageBox.Show("Invalid lot number in selected row (dataGridView3).");
                    }
                }
            }
            StyleGrid(dataGridView6);
        }
        private void LoadDataToGridView9(string sonum, string die, int pressnum)
        {
            string query = @"
        SELECT * 
        FROM [stackplan].[dbo].[epicsproduction2]
        WHERE pressnum = @pressnum AND die = @die AND sonum = @sonum";

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@pressnum", pressnum);
                cmd.Parameters.AddWithValue("@die", die);
                cmd.Parameters.AddWithValue("@sonum", sonum);

                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                DataTable table = new DataTable();
                adapter.Fill(table);
                dataGridView9.DataSource = table;
            }
        }

        private void dataGridView7_CellClick(object sender, DataGridViewCellEventArgs e)
        {

            // Check that the click is on a valid row (not the header row or outside bounds)
            if (e.RowIndex >= 0 && e.RowIndex < dataGridView7.Rows.Count)
            {
                DataGridViewRow clickedRow = dataGridView7.Rows[e.RowIndex];

                // Optional: skip new row (blank row at the end if AllowUserToAddRows = true)
                if (clickedRow.IsNewRow)
                    return;

                try
                {
                    // Call your method with the clicked row
                    UpsertEpicsProduction(clickedRow, 1);
                }
                catch (Exception)
                {
                 //   MessageBox.Show($"Error processing row: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            /* if (e.RowIndex >= 0)
             {
                 DataGridViewRow row = dataGridView7.Rows[e.RowIndex];

                 var startDtVal = row.Cells["start_dt"].Value;
                 if (startDtVal != null && DateTime.TryParse(startDtVal.ToString(), out _))
                 {
                     string sonum = row.Cells["sonum"].Value?.ToString();
                     string soitemnum = row.Cells["soitemnum"].Value?.ToString();
                     string lot = row.Cells["lot"].Value?.ToString();
                     string die_num = row.Cells["die_num"].Value?.ToString();

                     if (!string.IsNullOrEmpty(sonum) && !string.IsNullOrEmpty(soitemnum)
                         && !string.IsNullOrEmpty(lot) && !string.IsNullOrEmpty(die_num))
                     {
                         string newSOnum = $"{sonum}-{soitemnum}-{lot}";
                         int pressnum = 1;

                         LoadDataToGridView9(newSOnum, die_num, pressnum);
                     }
                 }
             } */
        }
        public void UpsertEpicsProduction(DataGridViewRow row, int Npressum)

        {
            //string nconnectionString = "your_connection_string_here"; // Replace with your actual connection string
            //  connectionString_Teststackedplan
            // Get values from grid
            int die_num = 0;
            int.TryParse(row.Cells["die_num"].Value?.ToString(), out die_num);
            string sonum = row.Cells["sonum"].Value?.ToString();
            string soitemnum = row.Cells["soitemnum"].Value?.ToString();
            string lot = row.Cells["lot"].Value?.ToString();

            string temper = row.Cells["temper"].Value?.ToString();

            int pcs_num = 0;
            int.TryParse(row.Cells["pcs_num"]?.Value?.ToString(), out pcs_num);

            string newSOnum = $"{sonum}-{soitemnum}-{lot}";
            int pressnum; // or get this dynamically if needed
            pressnum = Npressum;
            // int.TryParse(row.Cells["pressnum"]?.Value?.ToString(), out pressnum);
            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            {
                using (SqlCommand cmd = new SqlCommand("UpsertEpicsProduction", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@pressnum", pressnum);
                    cmd.Parameters.AddWithValue("@die_num", die_num);
                    cmd.Parameters.AddWithValue("@newSOnum", newSOnum ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@pcs_num", pcs_num);
                    cmd.Parameters.AddWithValue("@temper", temper ?? (object)DBNull.Value);

                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int returnedPressnum = reader.GetInt32(reader.GetOrdinal("pressnum"));
                            int returnedDie = reader.GetInt32(reader.GetOrdinal("die"));
                            string returnedSonum = reader.GetString(reader.GetOrdinal("sonum"));
                            int productionOrder = reader.GetInt32(reader.GetOrdinal("productionorder"));

                            // Use returned values as needed
                            Console.WriteLine($"PressNum: {returnedPressnum}, Die: {returnedDie}, SONum: {returnedSonum}, ProdOrder: {productionOrder}");
                        }
                    }
                }
            }
        }
        private void dataGridView7_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            // MessageBox.Show("cellcontent click: ");
        }

        private void dataGridView5_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void dataGridView8_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
        private void LoadDataToGridView10(string sonum, string die, int pressnum)
        {
            string query = @"
        SELECT * 
        FROM [stackplan].[dbo].[epicsproduction2]
        WHERE pressnum = @pressnum AND die = @die AND sonum = @sonum";

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@pressnum", pressnum);
                cmd.Parameters.AddWithValue("@die", die);
                cmd.Parameters.AddWithValue("@sonum", sonum);

                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                DataTable table = new DataTable();
                adapter.Fill(table);
                dataGridView10.DataSource = table;

                if (table.Rows.Count == 0)
                {
                  //  MessageBox.Show("No matching records found in stackplan.epicsproduction2 (press 2).",
                  //      "No Results", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void dataGridView8_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < dataGridView8.Rows.Count)
            {
                DataGridViewRow clickedRow = dataGridView8.Rows[e.RowIndex];

                // Optional: skip new row (blank row at the end if AllowUserToAddRows = true)
                if (clickedRow.IsNewRow)
                    return;

                try
                {
                    // Call your method with the clicked row
                    UpsertEpicsProduction(clickedRow, 2);
                }
                catch (Exception)
                {   
                   // MessageBox.Show($"Error processing row: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        private string GetCurrentJobNumber(string query)
        {


            using (SqlConnection connection = new SqlConnection(connectionString_stackplan))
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
        private string GetDieNumberPrefix(string newsonum, string PServer)
        {
            if (string.IsNullOrWhiteSpace(newsonum) || !newsonum.Contains("-"))
                return null;

            string dieNumPrefix = null;

            // Build the SQL query string dynamically with the database/server name included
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

            // NOTE: connectionString_stackplan must be a valid connection string, adjust server if needed

            using (SqlConnection conn = new SqlConnection(connectionString_stackplan))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                cmd.Parameters.AddWithValue("@input", newsonum);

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
                  //  MessageBox.Show("Error querying die number: " + ex.Message, "Error");
                }
            }

            return dieNumPrefix;
        }
        private string GetPCS_NUM(string newsonum, string PServer)
        {
            if (string.IsNullOrWhiteSpace(newsonum) || !newsonum.Contains("-"))
                return null;

            string PCSNumPrefix = null;

            // Build the SQL query string dynamically with the database/server name included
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

            // NOTE: connectionString_stackplan must be a valid connection string, adjust server if needed

            using (SqlConnection conn = new SqlConnection(connectionString_stackplan))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                cmd.Parameters.AddWithValue("@input", newsonum);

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
                 //   MessageBox.Show("Error querying die number: " + ex.Message, "Error");
                }
            }

            return PCSNumPrefix;
        }
        private void btnStartP2_Click(object sender, EventArgs e)
        {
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

        private void button4_Click(object sender, EventArgs e)
        {

            txtTemperC1.Text=string.Empty;
            txtTemperE1.Text=string.Empty;
            txtTemperP1.Text=string.Empty;
            txtTemperC2.Text = string.Empty;
            txtTemperE2.Text = string.Empty;
            txtTemperP2.Text = string.Empty;

            txtCurrJ1.Text = string.Empty;
            txtCurrJ2.Text = string.Empty;
            txtExtJ1.Text= string.Empty;    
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
            chkboxEStackplan1.Checked=false;
            chkboxEStackplan2.Checked=false;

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
            txtPsawQTY1.Text= string.Empty;
            txtPsawQTY2.Text= string.Empty;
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
        private string GetProductionOrder(string die, string sonum, int pressNum)
        {
            string productionOrder = null;

            string sqlQuery = @"
        SELECT TOP 1 productionOrder 
        FROM [StackPlan].[dbo].[epicsProduction2]
        WHERE DIE = @die AND sonum = @sonum AND pressNum = @pressNum;
    ";

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                cmd.Parameters.AddWithValue("@die", die);
                cmd.Parameters.AddWithValue("@sonum", sonum);
                cmd.Parameters.AddWithValue("@pressNum", pressNum);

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
                   // MessageBox.Show("Error getting production order: " + ex.Message, "Error");
                }
            }

            return productionOrder;
        }
        private void UpdateProductionOrder(TextBox txtDie, TextBox txtCurrJ, int pressNum, TextBox txtCpos, CheckBox chkBox)
        {
            string dieText = txtDie.Text.Trim();
            string sonum = txtCurrJ.Text.Trim();

            if (!int.TryParse(dieText, out int die))
            {
              //  MessageBox.Show($"Invalid DIE number for press {pressNum}.", "Input Error");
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
        private ProductionQuantities GetProductionQuantities(int die, string sonum, int pressNum)
        {

            var result = new ProductionQuantities();

            string sqlQuery = @"
        SELECT top 1 quantityInBaskets, totalQuantity 
        FROM [StackPlan].[dbo].[epicsProduction2]
        WHERE DIE = @die AND sonum = @sonum AND pressNum = @pressNum;
    ";
            //   MessageBox.Show($"die: {die}\nsonum: {sonum}\npressNum: {pressNum}", "DEBUG INPUT");
            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                cmd.Parameters.AddWithValue("@die", die);
                cmd.Parameters.AddWithValue("@sonum", sonum);
                cmd.Parameters.AddWithValue("@pressNum", pressNum);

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
                            //  MessageBox.Show("No row returned from SQL.", "Debug");
                        }
                    }
                }
                catch (Exception)
                {
                  //  MessageBox.Show("Error reading quantities: " + ex.Message, "Error");
                }
            }

            return result;
        }
        private void UpdateQuantities(TextBox txtDie, TextBox txtSonum, int pressNum, TextBox txtIBC, TextBox txtTqty)
        {
            string dieText = txtDie.Text.Trim();
            string sonum = txtSonum.Text.Trim();

            if (!int.TryParse(dieText, out int die))
            {
                //MessageBox.Show($"Invalid DIE number for press {pressNum}.", "Input Error");
                txtIBC.Text = "";
                txtTqty.Text = "";
                return;
            }
            sonum = sonum.Trim();
            ProductionQuantities quantities = GetProductionQuantities(die, sonum, pressNum);

            txtIBC.Text = quantities.QuantityInBaskets.ToString();
            txtTqty.Text = quantities.TotalQuantity.ToString();
        }
        private void btnStartP1_Click(object sender, EventArgs e)
        {
            UpdateProductionOrder(txtDie1, txtCurrJ1, 1, txtCpos1, chkboxCStackplan1);
            UpdateProductionOrder(txtDie2, txtCurrJ2, 2, txtCpos2, chkboxCStackplan2);
            UpdateProductionOrder(txtdieP1, txtPrevJ1, 1, txtPpos1, chkboxPStackplan1);
            UpdateProductionOrder(txtdieP2, txtPrevJ2, 2, txtPpos2, chkboxPStackplan2);
        }

        private void button5_Click(object sender, EventArgs e)
        {
            UpdateQuantities(txtDie1, txtCurrJ1, 1, txtIBC1, txtTqtyC1);
            UpdateQuantities(txtDie2, txtCurrJ2, 2, txtIBC2, txtTqtyC2); // optional second press
            UpdateQuantities(txtdieP1, txtPrevJ1, 1, txtIBP1, txtTqtyP1);
            UpdateQuantities(txtdieP2, txtPrevJ2, 2, txtIBP2, txtTqtyP2);
        }
        private void ReorderJobs(int prevPos, int currPos, int pressNum)
        {
            // Example: call your SQL reorder logic here,
            // passing pressNum and the positions.
            // You’ll probably want to identify the jobs (sonum) at these positions first.

            string prevSonum = GetSonumByPosition(pressNum, prevPos);
            string currSonum = GetSonumByPosition(pressNum, currPos);

            if (prevSonum == null || currSonum == null)
            {
               // MessageBox.Show("Could not find jobs for given positions.");
                return;
            }

            // Now run your SQL update to set prevSonum position=12, currSonum position=13
            // and reorder the rest as we discussed before.

            // Call your SQL reorder method here, e.g.:
            bool success = UpdateJobPositions(prevSonum, currSonum, prevPos, currPos, pressNum);

            if (success)
            {
              //  MessageBox.Show("Jobs reordered successfully.");
            }
            else
            {
               // MessageBox.Show("Error reordering jobs.");
            }
        }

        // Dummy placeholders you need to implement:
        private string GetSonumByPosition(int pressNum, int position)
        {
            string sonum = null;

            string sql = @"
        SELECT TOP 1 sonum 
        FROM [StackPlan].[dbo].[epicsProduction2]
        WHERE pressNum = @pressNum AND productionOrder = @position;
    ";

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@pressNum", pressNum);
                cmd.Parameters.AddWithValue("@position", position);

                conn.Open();
                var result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                    sonum = result.ToString();
            }

            return sonum;
        }
        private bool UpdateJobPositions(string prevSonum, string currSonum, int prevpos, int currpos, int pressNum)
        {
            // Use transaction to ensure atomic update
            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction())
                {
                    try
                    {
                        // 1) Set previous job to position 12
                        using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE [StackPlan].[dbo].[epicsProduction2]
                    SET productionOrder = @currpos
                    WHERE sonum = @prevSonum AND pressNum = @pressNum;
                ", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@prevSonum", prevSonum);
                            cmd.Parameters.AddWithValue("@pressNum", pressNum);
                            cmd.Parameters.AddWithValue("@currposs", currpos);
                            cmd.ExecuteNonQuery();
                        }

                        // 2) Set current job to position 13
                        using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE [StackPlan].[dbo].[epicsProduction2]
                    SET productionOrder = @currpos 
                    WHERE sonum = @currSonum AND pressNum = @pressNum;
                ", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@currSonum", currSonum);
                            cmd.Parameters.AddWithValue("@pressNum", pressNum);
                            cmd.Parameters.AddWithValue("@currposs", currpos + 1);
                            cmd.ExecuteNonQuery();
                        }

                        // 3) Reorder the rest starting from position 14
                        using (SqlCommand cmd = new SqlCommand(@"
                    ;WITH Ordered AS (
                        SELECT sonum,
                            ROW_NUMBER() OVER (ORDER BY productionOrder) AS NewPosition
                        FROM [StackPlan].[dbo].[epicsProduction2]
                        WHERE pressNum = @pressNum
                          AND sonum NOT IN (@prevSonum, @currSonum)
                    )
                    UPDATE ep
                    SET productionOrder = o.NewPosition + @newPos
                    FROM [StackPlan].[dbo].[epicsProduction2] ep
                    INNER JOIN Ordered o ON ep.sonum = o.sonum
                    WHERE ep.pressNum = @pressNum;
                ", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@pressNum", pressNum);
                            cmd.Parameters.AddWithValue("@prevSonum", prevSonum);
                            cmd.Parameters.AddWithValue("@currSonum", currSonum);
                            cmd.Parameters.AddWithValue("@newpos", currpos);
                            cmd.ExecuteNonQuery();
                        }

                        tran.Commit();
                        return true;
                    }
                    catch
                    {
                        tran.Rollback();
                        return false;
                    }
                }
            }
        }
        private bool TryReorderJobs(string prevPosText, string currPosText, int pressNum)
        {
            if (int.TryParse(prevPosText.Trim(), out int prevPos) &&
                int.TryParse(currPosText.Trim(), out int currPos) &&
                prevPos != 0 && currPos != 0 && currPos < prevPos)
            {
                string prevSonum = GetSonumByPosition(pressNum, prevPos);
                string currSonum = GetSonumByPosition(pressNum, currPos);

                if (string.IsNullOrEmpty(prevSonum) || string.IsNullOrEmpty(currSonum))
                {
                  //  MessageBox.Show($"Could not find jobs at given positions for press {pressNum}.", "Error");
                    return false;
                }

                bool success = UpdateJobPositions(prevSonum, currSonum, prevPos, currPos, pressNum);
                if (success)
                {
                   // MessageBox.Show($"Jobs reordered successfully for press {pressNum}.");
                    return true;
                }
                else
                {
                   // MessageBox.Show($"Error occurred during reorder for press {pressNum}.");
                    return false;
                }
            }
            else
            {
                // Conditions not met, no reorder
                return false;
            }
        }
        private void AdjustProductionOrder(
    TextBox txtPrevPos,
    TextBox txtCurrPos,
    TextBox txtPrevSonum,
    TextBox txtPrevDie,
    TextBox txtCurrSonum,
    TextBox txtCurrDie,
    int pressNum)
        {
            if (int.TryParse(txtPrevPos.Text.Trim(), out int prevPos) &&
                int.TryParse(txtCurrPos.Text.Trim(), out int currPos) &&
                prevPos > currPos)
            {
                string prevSonum = txtPrevSonum.Text.Trim();
                string prevDie = txtPrevDie.Text.Trim();
                string currSonum = txtCurrSonum.Text.Trim();
                string currDie = txtCurrDie.Text.Trim();

                int newProductionOrder = prevPos;

                using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                {
                    conn.Open();
                    using (SqlTransaction tran = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. Update previous job
                            using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE [StackPlan].[dbo].[epicsProduction2]
                        SET productionOrder = @newProductionOrder
                        WHERE sonum = @prevSonum AND DIE = @prevDie AND pressNum = @pressNum;
                    ", conn, tran))
                            {
                                cmd.Parameters.AddWithValue("@newProductionOrder", newProductionOrder);
                                cmd.Parameters.AddWithValue("@prevSonum", prevSonum);
                                cmd.Parameters.AddWithValue("@prevDie", prevDie);
                                cmd.Parameters.AddWithValue("@pressNum", pressNum);
                                cmd.ExecuteNonQuery();
                            }

                            // 2. Update current job
                            using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE [StackPlan].[dbo].[epicsProduction2]
                        SET productionOrder = @nextProductionOrder
                        WHERE sonum = @currSonum AND DIE = @currDie AND pressNum = @pressNum;
                    ", conn, tran))
                            {
                                cmd.Parameters.AddWithValue("@nextProductionOrder", newProductionOrder + 1);
                                cmd.Parameters.AddWithValue("@currSonum", currSonum);
                                cmd.Parameters.AddWithValue("@currDie", currDie);
                                cmd.Parameters.AddWithValue("@pressNum", pressNum);
                                cmd.ExecuteNonQuery();
                            }

                            tran.Commit();
                        //    MessageBox.Show($"Production order adjusted for press {pressNum}.");
                        }
                        catch (Exception)
                        {
                            tran.Rollback();
                         //   MessageBox.Show($"Error for press {pressNum}:\n{ex.Message}");
                        }
                    }
                }
            }
        }
        private void ReorderProductionOrderByPress(int pressNum)
        {
            string sql = @"
      WITH OrderedJobs AS (
    SELECT 
        tid,  -- assuming 'tid' is the primary key
        ROW_NUMBER() OVER (ORDER BY productionOrder ASC) AS NewOrder
    FROM [StackPlan].[dbo].[epicsProduction2]
    WHERE pressNum = @pressNum
)
UPDATE epics
SET productionOrder = OrderedJobs.NewOrder
FROM [StackPlan].[dbo].[epicsProduction2] epics
JOIN OrderedJobs ON epics.tid = OrderedJobs.tid;
    ";

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@pressNum", pressNum);

                try
                {
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                //    MessageBox.Show($"Reordered {rows} jobs for press {pressNum}.");
                }
                catch (Exception)
                {
                 //   MessageBox.Show($"Error reordering press {pressNum}:\n{ex.Message}");
                }
            }
        }

        private void button6_Click(object sender, EventArgs e)
        {
            AdjustProductionOrder(txtPpos1, txtCpos1, txtPrevJ1, txtdieP1, txtCurrJ1, txtDie1, 1);
            AdjustProductionOrder(txtPpos2, txtCpos2, txtPrevJ2, txtdieP2, txtCurrJ2, txtDie2, 2);
          //  ReorderProductionOrderByPress(1);
         //   ReorderProductionOrderByPress(2);
        }
        private void AdjustPreviousJobIfNeeded(
    TextBox txtCurrPos,
    TextBox txtPrevPos,
    TextBox txtPrevSonum,
    TextBox txtPrevDie,
    int pressNum)
        {
            if (int.TryParse(txtCurrPos.Text.Trim(), out int currPos) &&
                int.TryParse(txtPrevPos.Text.Trim(), out int prevPos) &&
               /* prevPos != 0 && */ (currPos - prevPos) > 1)
            {
                string prevSonum = txtPrevSonum.Text.Trim();
                string prevDie = txtPrevDie.Text.Trim();
                int newProductionOrder = currPos - 1;

                using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                using (SqlCommand cmd = new SqlCommand(@"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum AND DIE = @prevDie AND pressNum = @pressNum;
        ", conn))
                {
                    cmd.Parameters.AddWithValue("@newProductionOrder", newProductionOrder);
                    cmd.Parameters.AddWithValue("@prevSonum", prevSonum);
                    cmd.Parameters.AddWithValue("@prevDie", prevDie);
                    cmd.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        conn.Open();
                        int rows = cmd.ExecuteNonQuery();
                        if (rows > 0)
                        {
                          //  MessageBox.Show($"Press {pressNum}: Previous job updated to position {newProductionOrder}.");
                        }
                        else
                        {
                          //  MessageBox.Show($"Press {pressNum}: No matching record found to update.");
                        }
                    }
                    catch (Exception)
                    {
                      //  MessageBox.Show($"Error updating previous job for press {pressNum}:\n" + ex.Message);
                    }
                }
            }
        }
        private void AdjustPreviousJobIfNeededNeg(
   TextBox txtCurrPos,
   TextBox txtPrevPos,
   TextBox txtPrevSonum,
   TextBox txtPrevDie,
   int pressNum)
        {
            if (int.TryParse(txtCurrPos.Text.Trim(), out int currPos) &&
                int.TryParse(txtPrevPos.Text.Trim(), out int prevPos) &&
                prevPos != 0 && (prevPos - currPos) > 1)
            {
                string prevSonum = txtPrevSonum.Text.Trim();
                string prevDie = txtPrevDie.Text.Trim();
                int newProductionOrder = currPos - 1;

                using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                using (SqlCommand cmd = new SqlCommand(@"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET productionOrder = @newProductionOrder
            WHERE sonum = @prevSonum AND DIE = @prevDie AND pressNum = @pressNum;
        ", conn))
                {
                    cmd.Parameters.AddWithValue("@newProductionOrder", newProductionOrder);
                    cmd.Parameters.AddWithValue("@prevSonum", prevSonum);
                    cmd.Parameters.AddWithValue("@prevDie", prevDie);
                    cmd.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        conn.Open();
                        int rows = cmd.ExecuteNonQuery();
                        if (rows > 0)
                        {
                          //  MessageBox.Show($"Press {pressNum}: Previous job updated to position {newProductionOrder}.");
                        }
                        else
                        {
                          //  MessageBox.Show($"Press {pressNum}: No matching record found to update.");
                        }
                    }
                    catch (Exception)
                    {
                      //  MessageBox.Show($"Error updating previous job for press {pressNum}:\n" + ex.Message);
                    }
                }
            }
        }
        private void button7_Click(object sender, EventArgs e)
        {
            AdjustPreviousJobIfNeeded(txtCpos1, txtPpos1, txtPrevJ1, txtdieP1, 1);
            AdjustPreviousJobIfNeeded(txtCpos2, txtPpos2, txtPrevJ2, txtdieP2, 2);
           // ReorderProductionOrderByPress(1);
           // ReorderProductionOrderByPress(2);
          //  MarkUserForUpdate("admin");
        }
        private void MarkUserForUpdate(string login)
        {
            string updateUserQuery = "UPDATE users SET needsupdate = 1 WHERE login = @login";
            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            using (SqlCommand cmd = new SqlCommand(updateUserQuery, conn))
            {
                cmd.Parameters.AddWithValue("@login", login);

                try
                {
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                  //  MessageBox.Show($"User '{login}' marked for update. Rows affected: {rows}.");
                }
                catch (Exception)
                {
                 //   MessageBox.Show($"Error updating user '{login}': {ex.Message}");
                }
            }
        }

        private void button8_Click(object sender, EventArgs e)
        {
            AdjustPreviousJobIfNeededNeg(txtCpos1, txtPpos1, txtPrevJ1, txtdieP1, 1);
            AdjustPreviousJobIfNeededNeg(txtCpos2, txtPpos2, txtPrevJ2, txtdieP2, 2);
           // ReorderProductionOrderByPress(1);
           // ReorderProductionOrderByPress(2);
           // MarkUserForUpdate("admin");
        }
        private void UpdateTotalQuantityIfSingleGeneric(
    TextBox txtTqty,
    TextBox txtSawQty,
    TextBox txtSonum,
    TextBox txtDie,
    int pressNum)
        {
            if (txtTqty.Text.Trim() != "1")
                return;

            if (!int.TryParse(txtSawQty.Text.Trim(), out int newTotalQty))
            {
              //  MessageBox.Show($"Invalid value in Saw Qty for Press {pressNum}.");
                return;
            }

            string sonum = txtSonum.Text.Trim();
            string die = txtDie.Text.Trim();

            string updateQuery = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET totalQuantity = @newQty
        WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
    ";

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
            {
                cmd.Parameters.AddWithValue("@newQty", newTotalQty);
                cmd.Parameters.AddWithValue("@sonum", sonum);
                cmd.Parameters.AddWithValue("@die", die);
                cmd.Parameters.AddWithValue("@pressNum", pressNum);

                try
                {
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();

                   // if (rows > 0)
                    //    MessageBox.Show($"Press {pressNum}: totalQuantity updated to {newTotalQty}.");
                 //   else
                    //    MessageBox.Show($"Press {pressNum}: No matching record found to update.");
                }
                catch (Exception)
                {
                   // MessageBox.Show($"Error updating totalQuantity for Press {pressNum}:\n" + ex.Message);
                }
            }
        }

        private void button9_Click(object sender, EventArgs e)
        {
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
    int pressNum)
        {
            if (!chkboxCurrent.Checked)
                return;

            if (!int.TryParse(txtCurrPos.Text.Trim(), out int currPos) || currPos < 1)
            {
               // MessageBox.Show($"Invalid current position for Press {pressNum}.");
                return;
            }

            if (chkboxPrevious.Checked || currPos == 1)
                return;

            int newPrevPos = currPos - 1;

            string sonum = txtPrevSonum.Text.Trim();
            string die = txtPrevDie.Text.Trim();
            string totalQtyStr = txtPrevSawQty.Text.Trim();

            if (!int.TryParse(totalQtyStr, out int totalQty))
            {
              //  MessageBox.Show($"Invalid saw quantity for Press {pressNum}.");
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

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            {
                conn.Open();

                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@sonum", sonum);
                    checkCmd.Parameters.AddWithValue("@die", die);
                    checkCmd.Parameters.AddWithValue("@pressNum", pressNum);

                    int count = (int)checkCmd.ExecuteScalar();
                    if (count > 0)
                    {
                      //  MessageBox.Show($"Record already exists for '{sonum}', DIE {die}, Press {pressNum}. Skipping insert.");
                        return;
                    }
                }

                using (SqlCommand insertCmd = new SqlCommand(insertSql, conn))
                {
                    insertCmd.Parameters.AddWithValue("@sonum", sonum);
                    insertCmd.Parameters.AddWithValue("@die", die);
                    insertCmd.Parameters.AddWithValue("@totalQty", totalQty);
                    insertCmd.Parameters.AddWithValue("@productionOrder", newPrevPos);
                    insertCmd.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        int rows = insertCmd.ExecuteNonQuery();
                        if (rows > 0)
                        {
                          //  MessageBox.Show($"Inserted previous job at position {newPrevPos} for Press {pressNum}.");
                        }
                        else
                        {
                         //   MessageBox.Show("Insert failed.");
                        }
                    }
                    catch (Exception )
                    {
                      //  MessageBox.Show($"Error inserting job: {ex.Message}");
                    }
                }
            }
        }
     
        private void button10_Click(object sender, EventArgs e)
        {
            // Press 1
            InsertPreviousJobIfMissing(chkboxCStackplan1,chkboxPStackplan1,txtCpos1,txtPrevJ1,txtdieP1,txtPsawQTY1,1 );

            // Press 2
            InsertPreviousJobIfMissing(chkboxCStackplan2,chkboxPStackplan2,txtCpos2,txtPrevJ2,txtdieP2,txtPsawQTY2,2 );
            btnStartP2_Click(sender, e);
          //  MarkUserForUpdate("admin");
        }
        private void InsertMissingCurrentJobIfPreviousExists(
    CheckBox chkboxPrev,
    CheckBox chkboxCurr,
    TextBox txtPpos,
    TextBox txtCpos,
    TextBox txtCurrSonum,
    TextBox txtCurrDie,
    TextBox txtCurrSawQty,
    int pressNum)
        {
            if (!chkboxPrev.Checked || chkboxCurr.Checked)
                return; // Only run if previous exists and current is missing

            if (!int.TryParse(txtPpos.Text.Trim(), out int prevPos))
            {
             //   MessageBox.Show($"Invalid previous position for Press {pressNum}.");
                return;
            }

            int newCpos = prevPos + 1;
            txtCpos.Text = newCpos.ToString(); // update UI

            string sonum = txtCurrSonum.Text.Trim();
            string die = txtCurrDie.Text.Trim();
            string totalQtyStr = txtCurrSawQty.Text.Trim();

            if (!int.TryParse(totalQtyStr, out int totalQty))
            {
               // MessageBox.Show($"Invalid saw quantity for Press {pressNum}.");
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

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            {
                conn.Open();

                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@sonum", sonum);
                    checkCmd.Parameters.AddWithValue("@die", die);
                    checkCmd.Parameters.AddWithValue("@pressNum", pressNum);

                    int exists = (int)checkCmd.ExecuteScalar();
                    if (exists > 0)
                    {
                     //   MessageBox.Show($"Current job already exists for Press {pressNum}.");
                        return;
                    }
                }

                using (SqlCommand insertCmd = new SqlCommand(insertSql, conn))
                {
                    insertCmd.Parameters.AddWithValue("@sonum", sonum);
                    insertCmd.Parameters.AddWithValue("@die", die);
                    insertCmd.Parameters.AddWithValue("@totalQty", totalQty);
                    insertCmd.Parameters.AddWithValue("@productionOrder", newCpos);
                    insertCmd.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        int rows = insertCmd.ExecuteNonQuery();
                      //  if (rows > 0)
                        //    MessageBox.Show($"Inserted current job at position {newCpos} for Press {pressNum}.");
                      //  else
                        //    MessageBox.Show("Insert failed.");
                    }
                    catch (Exception )
                    {
                        // MessageBox.Show("Error inserting current job:\n" + ex.Message);
                       
                    }
                }
            }
        }

        private void button11_Click(object sender, EventArgs e)
        {
            InsertMissingCurrentJobIfPreviousExists(chkboxPStackplan1,chkboxCStackplan1,txtPpos1,txtCpos1,txtCurrJ1,txtDie1,txtCsawQTY1,1);
            InsertMissingCurrentJobIfPreviousExists(chkboxPStackplan2,chkboxCStackplan2,txtPpos2,txtCpos2,txtCurrJ2,txtDie2,txtCsawQTY2,2);
            btnStartP2_Click(sender, e);
         //   MarkUserForUpdate("admin");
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
    int pressNum)
        {
            if (chkboxCurr.Checked || chkboxPrev.Checked)
                return; // Only run if both checkboxes are unchecked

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
              //  MessageBox.Show($"Invalid saw quantities for Press {pressNum}.");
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

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            {
                conn.Open();

                void TryInsert(string sonum, string die, int qty, int order, string label, CheckBox chkbox)
                {
                    using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@sonum", sonum);
                        checkCmd.Parameters.AddWithValue("@die", die);
                        checkCmd.Parameters.AddWithValue("@pressNum", pressNum);

                        int exists = (int)checkCmd.ExecuteScalar();
                        if (exists > 0)
                        {
                         //   MessageBox.Show($"{label} job already exists for Press {pressNum}.");
                            return;
                        }
                    }

                    using (SqlCommand insertCmd = new SqlCommand(insertSql, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@sonum", sonum);
                        insertCmd.Parameters.AddWithValue("@die", die);
                        insertCmd.Parameters.AddWithValue("@qty", qty);
                        insertCmd.Parameters.AddWithValue("@order", order);
                        insertCmd.Parameters.AddWithValue("@pressNum", pressNum);

                        int rows = insertCmd.ExecuteNonQuery();
                        if (rows > 0)
                        {
                          //  MessageBox.Show($"{label} job inserted at position {order} for Press {pressNum}.");
                            chkbox.Checked = true;
                        }
                    }
                }

                TryInsert(prevSonum, prevDie, prevQty, 1, "Previous", chkboxPrev);
                TryInsert(currSonum, currDie, currQty, 2, "Current", chkboxCurr);
            }
        }

        private void button12_Click(object sender, EventArgs e)
        {
         InsertBothJobsIfMissing(chkboxCStackplan1,chkboxPStackplan1,txtCpos1,txtPpos1,txtCurrJ1,txtPrevJ1,txtDie1,txtdieP1,txtCsawQTY1,txtPsawQTY1,1);

         InsertBothJobsIfMissing(chkboxCStackplan2,chkboxPStackplan2,txtCpos2,txtPpos2,txtCurrJ2,txtPrevJ2,txtDie2,txtdieP2,txtCsawQTY2,txtPsawQTY2,2);
            btnStartP2_Click(sender, e);
          //  MarkUserForUpdate("admin");
        }
        private void LoadLastBasketId(string sqlServerName, TextBox targetTextBox)
        {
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
            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                try
                {
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        targetTextBox.Text = result.ToString();
                    }
                    else
                    {
                        targetTextBox.Text = "";
                     //   MessageBox.Show("No active basket ID found.");
                    }
                }
                catch (Exception )
                {
                  //  MessageBox.Show("Error loading basket ID:\n" + ex.Message);
                }
            }
        }
        private void LoadLastBasketIdlayer(string sqlServerName, TextBox targetTextBox)
        {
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
            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                try
                {
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        targetTextBox.Text = result.ToString();
                    }
                    else
                    {
                        targetTextBox.Text = "";
                     //   MessageBox.Show("No active basket ID found.");
                    }
                }
                catch (Exception )
                {
                  //  MessageBox.Show("Error loading basket ID:\n" + ex.Message);
                }
            }
        }
        private void LoadLastCompletedBasketId(string sqlServerName, TextBox targetTextBox)
        {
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
            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                try
                {
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        targetTextBox.Text = result.ToString();
                    }
                    else
                    {
                        targetTextBox.Text = "";
                      //  MessageBox.Show("No completed basket found.");
                    }
                }
                catch (Exception )
                {
                   // MessageBox.Show("Error loading completed basket ID:\n" + ex.Message);
                }
            }
        }
        private void LoadLastCompletedBasketIdLayer(string sqlServerName, TextBox targetTextBox)
        {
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
            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
            {
                try
                {
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        targetTextBox.Text = result.ToString();
                    }
                    else
                    {
                        targetTextBox.Text = "";
                    //   MessageBox.Show("No completed basket found.");
                    }
                }
                catch (Exception )
                {
                 //   MessageBox.Show("Error loading completed basket ID:\n" + ex.Message);
                }
            }
        }
        private void button13_Click(object sender, EventArgs e)
        {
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
    TextBox txtLayerid)
        {
            string basketCurrent = txtLbasketC.Text.Trim();
            string basketPrev = txtLbasketP.Text.Trim();
            if (!int.TryParse(txtLayerid.Text, out int layerId))
            {
                // Console.WriteLine("Invalid Layer ID");
                return;
            }
            if (basketCurrent != basketPrev)
                return;

            if (!int.TryParse(txtDieP.Text.Trim(), out int die) ||
                !int.TryParse(txtPpos.Text.Trim(), out int ppos))
            {
              //  MessageBox.Show("Invalid DIE or Position value.");
                return;
            }

            string sonum = txtPrevJ.Text.Trim();
            int sumPCS = 0;

            // Step 1: Get PCS sum from EDW
            string sumPcsQuery = $@"
        SELECT SUM(ISNULL(PCS, 0)) 
        FROM [{pressServerName}].[APEX].[dbo].[LAYER]
        WHERE BASKET_ID = @basketId and SAW_JOB_ID = @layerID;
    ";

            using (SqlConnection connEDW = new SqlConnection(connectionString))
            using (SqlCommand cmdSum = new SqlCommand(sumPcsQuery, connEDW))
            {
                cmdSum.Parameters.AddWithValue("@basketId", basketPrev);
                cmdSum.Parameters.AddWithValue("@layerID", layerId);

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
                       // MessageBox.Show("No PCS found for the given basket in EDW.");
                        return;
                    }
                }
                catch (Exception )
                {
                  //  MessageBox.Show("Error fetching PCS sum: " + ex.Message);
                    return;
                }
            }

            // Step 2: Update StackPlan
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
                        cmdUpdate.Parameters.AddWithValue("@sumPCS", sumPCS);
                        cmdUpdate.Parameters.AddWithValue("@sonum", sonum);
                        cmdUpdate.Parameters.AddWithValue("@die", die);
                        cmdUpdate.Parameters.AddWithValue("@pressNum", pressNum);
                        cmdUpdate.ExecuteNonQuery();
                    }

                    using (SqlCommand cmdStatus = new SqlCommand(updatePriorStatuses, connStack, tran))
                    {
                        cmdStatus.Parameters.AddWithValue("@pressNum", pressNum);
                        cmdStatus.Parameters.AddWithValue("@ppos", ppos);
                        cmdStatus.ExecuteNonQuery();
                    }

                    tran.Commit();
                  //  MessageBox.Show("Production and status updated successfully.");
                }
                catch (Exception)
                {
                    tran.Rollback();
                //    MessageBox.Show("Error updating StackPlan: " + ex.Message);
                }
            }
        }
       
        private void button14_Click(object sender, EventArgs e)
        {
      UpdateProductionFromBasket("SAE01PRESS01",connectionString,connectionString_Teststackedplan,txtLbasketC1,txtLbasketP1,txtPrevJ1,txtdieP1,txtPpos1,1, txtLayerIDP1);
      UpdateProductionFromBasket("SAE01PRESS02",connectionString,connectionString_Teststackedplan,txtLbasketC2,txtLbasketP2,txtPrevJ2,txtdieP2,txtPpos2,2, txtLayerIDP2);
         //   btnStartP2_Click(sender, e);
         //   MarkUserForUpdate("admin");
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
    TextBox txtLayerid)
        {
            string currentBasket = txtLbasketC.Text.Trim();
            string previousBasket = txtLbasketP.Text.Trim();
            if (!int.TryParse(txtLayerid.Text, out int layerId))
            {
               // Console.WriteLine("Invalid Layer ID");
                return;
            }

            if (string.IsNullOrEmpty(currentBasket) || currentBasket == previousBasket)
                return;

            if (!int.TryParse(txtDie.Text.Trim(), out int die) ||
                !int.TryParse(txtCpos.Text.Trim(), out int cpos))
            {
              //  MessageBox.Show("Invalid DIE or Position input.");
                return;
            }

            string sonum = txtCurrJ.Text.Trim();
            int sumPCS = 0;

            // Step 1: Sum PCS where BASKET_ID != current
            string sumPCSQuery = $@"
        SELECT SUM(ISNULL(PCS, 0))
        FROM [{pressServerName}].[APEX].[dbo].[LAYER]
         WHERE BASKET_ID != @currentBasket and SAW_JOB_ID = @layerID;
    ";
            // WHERE BASKET_ID != @currentBasket and SAW_JOB_ID = @layerID; old clause
            using (SqlConnection connEDW = new SqlConnection(connectionString_EDW))
            using (SqlCommand cmdSum = new SqlCommand(sumPCSQuery, connEDW))
            {
                cmdSum.Parameters.AddWithValue("@currentBasket", currentBasket);
                cmdSum.Parameters.AddWithValue("@layerID", layerId);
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
                       // MessageBox.Show("No PCS data found for other baskets.");
                       // return;
                    }
                }
                catch (Exception )
                {
                   // MessageBox.Show("Error querying PCS sum from EDW: " + ex.Message);
                    return;
                }
            }

            // Step 2: Update epicsProduction2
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
                        cmdUpdateJob.Parameters.AddWithValue("@sumPCS", sumPCS);
                        cmdUpdateJob.Parameters.AddWithValue("@sonum", sonum);
                        cmdUpdateJob.Parameters.AddWithValue("@die", die);
                        cmdUpdateJob.Parameters.AddWithValue("@pressNum", pressNum);
                        cmdUpdateJob.ExecuteNonQuery();
                    }

                    using (SqlCommand cmdUpdatePrior = new SqlCommand(updatePriorStatusQuery, connStack, tran))
                    {
                        cmdUpdatePrior.Parameters.AddWithValue("@pressNum", pressNum);
                        cmdUpdatePrior.Parameters.AddWithValue("@cpos", cpos);
                        cmdUpdatePrior.ExecuteNonQuery();
                    }

                    tran.Commit();
                  //  MessageBox.Show("Updated quantityInBaskets and adjusted statuses successfully.");
                }
                catch (Exception )
                {
                    tran.Rollback();
                   // MessageBox.Show("Error updating StackPlan: " + ex.Message);
                }
            }
        }

        private void button15_Click(object sender, EventArgs e)
        {
            UpdateCurrentBasketShiftStatus("SAE01PRESS01",connectionString,connectionString_Teststackedplan,txtLbasketC1,txtLbasketP1,txtCurrJ1,txtDie1,txtCpos1,1, txtLayerIDC1);
            UpdateCurrentBasketShiftStatus("SAE01PRESS02",connectionString,connectionString_Teststackedplan,txtLbasketC2,txtLbasketP2,txtCurrJ2,txtDie2,txtCpos2,2, txtLayerIDC2);
            btnStartP2_Click(sender, e);
           // MarkUserForUpdate("admin");
        }

        private void button16_Click(object sender, EventArgs e)
        {
            MarkUserForUpdate("admin");
        }
        private void SetBasketsToNull(string connectionString)
        {
            string query = "UPDATE epicsproduction2 SET baskets = NULL";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.ExecuteNonQuery(); // No user feedback
                    }
                }
            }
            catch
            {
                // Swallow exceptions silently — use cautiously in production
            }
        }
        private void button17_Click(object sender, EventArgs e)
        {
            ReorderProductionOrderByPress(1);
            ReorderProductionOrderByPress(2);
            SetBasketsToNull(connectionString_stackplan);

        }
        public void LoadSawJobData(
      string sqlServerName,
    TextBox txtLayerIDC2,
    TextBox txtLbasketC2,
    TextBox txtDie2,
    TextBox txtCurrJ2,
    TextBox txtCsawQTY2,
    TextBox txtTemperC1)
        {
            if (!string.IsNullOrWhiteSpace(txtLayerIDC2.Text) &&
                !string.IsNullOrWhiteSpace(txtLbasketC2.Text) &&
                string.IsNullOrWhiteSpace(txtDie2.Text))
            {
               // string connectionString = $"Server={sqlServerName};Database=APEX;Trusted_Connection=True;";

                // Build the SQL query with dynamic server reference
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
                    using (SqlConnection conn = new SqlConnection(connectionString))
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
                                txtTemperC1.Text = reader["Temper"].ToString() ;    
                            }
                        }
                    }
                }
                catch (Exception )
                {
                  //  MessageBox.Show("Error loading job data: " + ex.Message);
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
            TextBox txtTemperP1)
        {
            if (!string.IsNullOrWhiteSpace(txtLayerIDC2.Text) &&
                !string.IsNullOrWhiteSpace(txtLbasketC2.Text) &&
                string.IsNullOrWhiteSpace(txtDie2.Text))
            {
                // string connectionString = $"Server={sqlServerName};Database=APEX;Trusted_Connection=True;";

                // Build the SQL query with dynamic server reference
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
                    using (SqlConnection conn = new SqlConnection(connectionString))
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
                catch (Exception )
                {
                    // MessageBox.Show("Error loading job data: " + ex.Message);
                }
            }
        }
        private void button18_Click(object sender, EventArgs e)
        {
            LoadSawJobData("SAE01PRESS02",txtLayerIDC2,txtLbasketC2,txtDie2,txtCurrJ2,txtCsawQTY2, txtTemperC2);
            LoadSawJobDataP("SAE01PRESS02",txtLayerIDP2, txtLbasketP2,txtdieP2, txtPrevJ2, txtPsawQTY2, txtTemperP2);
            LoadSawJobData("SAE01PRESS01", txtLayerIDC1, txtLbasketC1, txtDie1, txtCurrJ1, txtCsawQTY1, txtTemperC1);
            LoadSawJobDataP("SAE01PRESS01", txtLayerIDP1, txtLbasketP1, txtdieP1, txtPrevJ1, txtPsawQTY1, txtTemperP1);
            btnStartP1_Click(sender, e);
            button5_Click(sender, e);
            button13_Click(sender, e);
        }
        private async void AutoRunTimer_Tick(object sender, EventArgs e)
        {
            await Task.Run(() => Invoke(new EventHandler(button19_Click), this, EventArgs.Empty));
        }

        private static async Task<bool> IsDatabaseAvailableAsync(string connectionString)
        {
            try
            {
                using (var conn = new SqlConnection(connectionString))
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
        private async Task<bool> AreAllDatabasesAvailableAsync()
        {
            if (!await IsDatabaseAvailableAsync(connectionString))
                return false;

            if (!await IsDatabaseAvailableAsync(connectionString_stackplan))
                return false;

            if (!await IsDatabaseAvailableAsync(connectionString_Teststackedplan))
                return false;

            return true;
        }

        private async void button19_Click(object sender, EventArgs e)
        {

            // Check databases first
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
            var steps = new List<Action>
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
   //     () => button14_Click(null, EventArgs.Empty),
        () => button15_Click(null, EventArgs.Empty),//11
        () => button16_Click(null, EventArgs.Empty),//12
        () => button18_Click(null, EventArgs.Empty),// repeated, if intended13
     
        () => button21_Click(null, EventArgs.Empty),//14
        () => button24_Click(null, EventArgs.Empty),//15
        () => button25_Click(null, EventArgs.Empty),//16
        () => button26_Click(null, EventArgs.Empty),//17
        () => button28_Click(null, EventArgs.Empty),//18
      //   () => button23_Click(null, EventArgs.Empty),
      // () => button29_Click(null, EventArgs.Empty),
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
          //    () => button23_Click(null, EventArgs.Empty),
         () => button14_Click(null, EventArgs.Empty),//31
           () => button23_Click(null, EventArgs.Empty),//32
         () => button16_Click(null, EventArgs.Empty)//33
    };

            for (int i = 0; i < steps.Count; i++)
            {
                steps[i].Invoke();

                // Let the UI update and avoid freezing
                await Task.Delay(100); //change back to 100
                label43.Text = i.ToString();
                progressBar1.Value = i + 1;
            }
            progressBar1.Value = 0;
        }
        private void LoadTemperFromEpicsProduction(TextBox txtDie, TextBox txtSonum, int pressNum, TextBox txtTemperOut)
        {
            string die = txtDie.Text.Trim();
            string sonum = txtSonum.Text.Trim();

            if (string.IsNullOrWhiteSpace(die) || string.IsNullOrWhiteSpace(sonum))
            {
                // MessageBox.Show("Missing SONUM or DIE.");
                return;
            }

            string sql = @"
        SELECT TOP 1 temper
        FROM [StackPlan].[dbo].[epicsProduction2]
        WHERE pressNum = @pressNum AND sonum = @sonum AND DIE = @die;
    ";

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@pressNum", pressNum);
                cmd.Parameters.AddWithValue("@sonum", sonum);
                cmd.Parameters.AddWithValue("@die", die);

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
                catch (Exception )
                {
                    // Handle/log error if needed
                    txtTemperOut.Text = "";
                }
            }
        }

        private void button20_Click(object sender, EventArgs e)
        {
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
      TextBox txtTemperOutput)
        {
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

            // Step 1: Get the temper name from APEX database
            string query = $@"
        SELECT TOP 1 t.name AS TemperName
        FROM [{pressServerName}].[APEX].[dbo].[V_WORKORDER] w
        JOIN [{pressServerName}].[APEX].[dbo].[TEMPER] t ON t.id = w.temper_id
        WHERE w.WO_ITEM = @woItem AND w.WO_LOT = @woLot;
    ";

            string temperName = "";

            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@woItem", woItem);
                cmd.Parameters.AddWithValue("@woLot", woLot);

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

            // Step 2: Update temper in epicsProduction2
            if (!string.IsNullOrEmpty(temperName))
            {
                string updateSql = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET temper = @temper
            WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
        ";

                using (SqlConnection conn2 = new SqlConnection(connectionString_Teststackedplan))
                using (SqlCommand cmd2 = new SqlCommand(updateSql, conn2))
                {
                    cmd2.Parameters.AddWithValue("@temper", temperName);
                    cmd2.Parameters.AddWithValue("@sonum", txtSonum.Text.Trim());
                    cmd2.Parameters.AddWithValue("@die", txtDie.Text.Trim());
                    cmd2.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        conn2.Open();
                        cmd2.ExecuteNonQuery();
                    }
                    catch (Exception)
                    {
                        // Log or silently handle error
                    }
                }
            }
        }


        private void button22_Click(object sender, EventArgs e)
        {
            if (chkboxCStackplan2.Checked)
            {
                UpdateTemperForCurrentJob("SAE01PRESS02", 2, txtCurrJ2, txtDie2, txtTemperC2);
            }
            if (chkboxPStackplan2.Checked)
            {
                UpdateTemperForCurrentJob("SAE01PRESS02",2, txtPrevJ2, txtdieP2, txtTemperP2);
            }

            if (chkboxCStackplan1.Checked)
            {
                UpdateTemperForCurrentJob("SAE01PRESS01",1, txtCurrJ1, txtDie1, txtTemperC1);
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
    string prevTemper)
        {
            if (string.IsNullOrWhiteSpace(currTemper) || string.IsNullOrWhiteSpace(prevTemper))
                return;

            // Define compatible temper groups
            var group1 = new List<string> { "F", "T1", "T4" };
            var group2 = new List<string> { "T52" };
            var group3 = new List<string> { "T54", "T5", "T6", "T61", "T6511" };

            bool IsSameGroup(string t1, string t2)
            {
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

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
            {
                cmd.Parameters.AddWithValue("@onNextBasket", onNextBasketValue);
                cmd.Parameters.AddWithValue("@sonum", currSonum);
                cmd.Parameters.AddWithValue("@die", die);
                cmd.Parameters.AddWithValue("@pressNum", pressNum);

                try
                {
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                catch (Exception)
                {
                    // Silent catch as requested
                }
            }
        }

        private void button21_Click(object sender, EventArgs e)
        {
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
        private void ResetStatusIfNeeded(CheckBox chkbox, TextBox txtCurrJ, TextBox txtDie, int pressNum)
        {
            if (!chkbox.Checked)
                return;

            string sonum = txtCurrJ.Text.Trim();
            string die = txtDie.Text.Trim();

            if (string.IsNullOrEmpty(sonum) || string.IsNullOrEmpty(die))
                return;

            string updateQuery = @"
        UPDATE [StackPlan].[dbo].[epicsProduction2]
        SET status = 0
        WHERE pressNum = @pressNum AND sonum = @sonum AND DIE = @die ;
    ";

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
            {
                cmd.Parameters.AddWithValue("@pressNum", pressNum);
                cmd.Parameters.AddWithValue("@sonum", sonum);
                cmd.Parameters.AddWithValue("@die", die);

                try
                {
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                catch
                {
                    // Silent catch — do nothing on failure
                }
            }
        }

        private void button23_Click(object sender, EventArgs e)
        {
            ResetStatusIfNeeded(chkboxCStackplan1, txtCurrJ1, txtDie1, 1);
            ResetStatusIfNeeded(chkboxCStackplan2, txtCurrJ2, txtDie2, 2);
        }
        private void LoadExtrusionData(string serverName, TextBox txtSoNum, TextBox txtDie, TextBox txtQty, TextBox txtTemper)
        {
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
                using (SqlConnection conn = new SqlConnection(connectionString_stackplan))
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
                // Silent catch
            }
        }
        private void UpdateEpos(
    TextBox txtCurrJ,   // e.g. txtCurrJ2
    TextBox txtExtJ,    // e.g. txtExtJ2
    TextBox txtDie,     // e.g. txtDie2
    TextBox txtDieE,    // e.g. txtdieE2
    TextBox txtEpos,    // e.g. txtEpos2
    TextBox txtCpos     // e.g. txtCpos2
)
        {
            if (!string.IsNullOrWhiteSpace(txtExtJ.Text) &&
     txtCurrJ.Text.Trim() == txtExtJ.Text.Trim() &&
     txtDie.Text.Trim() == txtDieE.Text.Trim())
            {
                txtEpos.Text = txtCpos.Text.Trim();
            }
            else
            {
                if (int.TryParse(txtCpos.Text.Trim(), out int cpos))
                    txtEpos.Text = (cpos + 1).ToString();
                else
                    txtEpos.Text = ""; // or some default
            }
        }

        private void button24_Click(object sender, EventArgs e)
        {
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
    string sonum, string die, int totalQty, int productionOrder, int pressNum, string temper)
        {
            //if (!chkboxEStackplan2.Checked)
            //    return;  // Exit early if checkbox not checked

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

            using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
            {
                conn.Open();

                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@sonum", sonum);
                    checkCmd.Parameters.AddWithValue("@die", die);
                    checkCmd.Parameters.AddWithValue("@pressNum", pressNum);

                    int count = (int)checkCmd.ExecuteScalar();

                    if (count > 0)
                    {
                        // Update existing record
                        using (SqlCommand updateCmd = new SqlCommand(updateSql, conn))
                        {
                           // updateCmd.Parameters.AddWithValue("@totalQty", totalQty);
                            updateCmd.Parameters.AddWithValue("@productionOrder", productionOrder);
                          //  updateCmd.Parameters.AddWithValue("@temper", temper);
                            updateCmd.Parameters.AddWithValue("@sonum", sonum);
                            updateCmd.Parameters.AddWithValue("@die", die);
                            updateCmd.Parameters.AddWithValue("@pressNum", pressNum);

                            updateCmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        // Insert new record
                        using (SqlCommand insertCmd = new SqlCommand(insertSql, conn))
                        {
                            insertCmd.Parameters.AddWithValue("@sonum", sonum);
                            insertCmd.Parameters.AddWithValue("@die", die);
                            insertCmd.Parameters.AddWithValue("@totalQty", totalQty);
                            insertCmd.Parameters.AddWithValue("@productionOrder", productionOrder);
                            insertCmd.Parameters.AddWithValue("@pressNum", pressNum);
                            insertCmd.Parameters.AddWithValue("@temper", temper);

                            insertCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        private void button25_Click(object sender, EventArgs e)
        {
            // Declare reusable variables for TryParse
            int tq, po;

            // PRESS 2
            string sonum2 = txtExtJ2.Text.Trim();
            string die2 = txtdieE2.Text.Trim();
            int totalQty2 = int.TryParse(txtTqtyE2.Text.Trim(), out tq) ? tq : 0;
            int productionOrder2 = int.TryParse(txtEpos2.Text.Trim(), out po) ? po : 0;
            int pressNum2 = 2;
            string temper2 = txtTemperE2.Text.Trim();
            if (!string.IsNullOrEmpty(sonum2))
            {
                UpdateOrInsertEpicsProduction2(sonum2, die2, totalQty2, productionOrder2, pressNum2, temper2);

            }
           // UpdateOrInsertEpicsProduction2(sonum2, die2, totalQty2, productionOrder2, pressNum2, temper2);

            // PRESS 1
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


            // InsertEXTJobIfMissing(chkboxEStackplan2, txtEpos2, txtExtJ2, txtdieE2, txtTqtyE2, 2, txtTemperE2);
            //  InsertEXTJobIfMissing(chkboxEStackplan1, txtEpos1, txtExtJ1, txtdieE1, txtTqtyE1, 1, txtTemperE1);
        }
        private void UpdateTotalQuantityIfLess(
    TextBox txtTqtyC,
    TextBox txtCsawQTY,
    TextBox txtCurrJ,
    TextBox txtDie,
    int pressNum)
        {
            string sonum = txtCurrJ.Text.Trim();
            string die = txtDie.Text.Trim();

            if (!int.TryParse(txtTqtyC.Text.Trim(), out int tqty))
                return;

            if (!int.TryParse(txtCsawQTY.Text.Trim(), out int sawQty))
                return;

            if (tqty < sawQty)
            {
                tqty = sawQty;
                txtTqtyC.Text = sawQty.ToString(); // Reflect in UI

                using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                using (SqlCommand cmd = new SqlCommand(@"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET totalQuantity = @totalQty
            WHERE sonum = @sonum AND DIE = @die AND pressNum = @pressNum;
        ", conn))
                {
                    cmd.Parameters.AddWithValue("@totalQty", tqty);
                    cmd.Parameters.AddWithValue("@sonum", sonum);
                    cmd.Parameters.AddWithValue("@die", die);
                    cmd.Parameters.AddWithValue("@pressNum", pressNum);

                    try
                    {
                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                    catch (Exception)
                    {
                        // Silent catch
                    }
                }
            }
        }

        private void button26_Click(object sender, EventArgs e)
        {
            // For Press 1
           UpdateTotalQuantityIfLess(txtTqtyC1, txtCsawQTY1, txtCurrJ1, txtDie1, 1);

            // For Press 2
           UpdateTotalQuantityIfLess(txtTqtyC2, txtCsawQTY2, txtCurrJ2, txtDie2, 2);
        }
        private void UpdateButton_Click(object sender, EventArgs e)
        {
            UpdateProfileCodeFromDie();
        }

        private void UpdateProfileCodeFromDie()
        {
          
            string sql = @"
            UPDATE pc
            SET
                pc.inComb = CASE 
                              WHEN d.UserAlpha14 = 'H' THEN 1 
                              ELSE 0 
                            END,
                pc.angle = ISNULL(d.UserNumeric7, 0),
                pc.interProfileSpace = ISNULL(d.UserNumeric9, 0),
                pc.multiplicity = ISNULL(d.UserNumeric10,1)

            FROM [StackPlan].[dbo].[profileCode] pc
            JOIN [epics].[foy].[die] d 
                ON pc.die = TRY_CAST(d.DieNum AS INT);
        ";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception)
            {
                // Silent catch — do nothing
            }
        }
        private void button27_Click(object sender, EventArgs e)
        {
            UpdateProfileCodeFromDie();
        }
        private void ApplyDieUpdates(string die1, string die2)
        {
            // string connectionString = "Data Source=YOUR_SERVER;Initial Catalog=YOUR_DATABASE;Integrated Security=True;";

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
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@die1", string.IsNullOrEmpty(die1) ? "-999999" : die1);
                        cmd.Parameters.AddWithValue("@die2", string.IsNullOrEmpty(die2) ? "-999999" : die2);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception)
            {
                // Silent catch
            }
        }
        private void button28_Click(object sender, EventArgs e)
        {
            string die1 = txtDie1.Text.Trim();
            string die2 = txtDie2.Text.Trim();

            if (string.IsNullOrEmpty(die1) && string.IsNullOrEmpty(die2))
                return; // nothing to update

            ApplyDieUpdates(die1, die2);
        }
        private void UpdateStatusIfNeeded(int presNum, string txtPposValue)
        {
            if (int.TryParse(txtPposValue, out int ppos))
            {
                if (ppos != 1)
                {
                   // string connectionString = "your_connection_string_here";
                    string sql = "UPDATE epicsproduction2 SET status = 5 WHERE productionOrder < @ppos AND pressnum = @pressnum";

                    using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ppos", ppos);
                        cmd.Parameters.AddWithValue("@pressnum", presNum);
                        conn.Open();
                        cmd.ExecuteNonQuery();
                        // Removed MessageBox
                    }
                }
                // Else: do nothing if value is 1
            }
            // Else: do nothing if value can't be parsed
        }
        private void UpdateStatusIfLbEmpty(int pressnum, string sonum, string die, string lbasket)
        {
            if (string.IsNullOrEmpty(lbasket?.Trim()))
            {
              //  string connectionString = "your_connection_string_here";
                string sql = "UPDATE epicsproduction2 SET status = 5 WHERE sonum = @sonum AND die = @die AND pressnum = @pressnum";

                using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@sonum", sonum.Trim());
                    cmd.Parameters.AddWithValue("@die", die.Trim());
                    cmd.Parameters.AddWithValue("@pressnum", pressnum);

                    conn.Open();
                    cmd.ExecuteNonQuery();
                    // No MessageBox
                }
            }
        }
        private void UpdateStatusForProductionOrder(int presNum, string txtPposValue)
        {
            if (int.TryParse(txtPposValue, out int ppos))
            {
                if (ppos != 1)
                {
                    string sql = "UPDATE epicsproduction2 SET status = 0 WHERE productionOrder > @ppos AND pressnum = @pressnum";  // Adjusted comparison

                    using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ppos", ppos);
                        cmd.Parameters.AddWithValue("@pressnum", presNum);
                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        private void button29_Click(object sender, EventArgs e)
        {
            UpdateStatusIfNeeded(1, txtPpos1.Text);
            UpdateStatusIfNeeded(2, txtPpos2.Text);
            UpdateStatusForProductionOrder(1, txtCpos1.Text);
            UpdateStatusForProductionOrder(2, txtCpos2.Text);
            UpdateStatusIfLbEmpty(1,txtPrevJ1.Text,txtdieP1.Text,txtLbasketP1.Text );
            UpdateStatusIfLbEmpty(2,txtPrevJ2.Text,txtdieP2.Text, txtLbasketP2.Text );
        }
        private void UpdateProductionOrders(int pressnum, string productionOrder, string sonum, string die)
        {
           
            string query = @"
        UPDATE epicsproduction2
        SET productionOrder = productionOrder + 1
        WHERE pressnum = @Pressnum
          AND productionOrder = @ProductionOrder
          AND NOT (pressnum = @Pressnum AND sonum = @Sonum AND die = @Die)
    ";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Pressnum", pressnum);
                        cmd.Parameters.AddWithValue("@ProductionOrder", productionOrder);
                        cmd.Parameters.AddWithValue("@Sonum", sonum);
                        cmd.Parameters.AddWithValue("@Die", die);

                        cmd.ExecuteNonQuery(); // Silent execution
                    }
                }
            }
            catch
            {
                // Swallow exceptions silently — optional logging can be added
            }
        }

        private void button31_Click(object sender, EventArgs e)
        {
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
        private void UpdateLengthFromLinkedServer(string linkedServerName)
        {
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
    WHERE vw.extrude_len IS NOT NULL;
    ";

            using (SqlConnection conn = new SqlConnection(connectionString_stackplan))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                int rowsAffected = cmd.ExecuteNonQuery();
              //  MessageBox.Show($"{rowsAffected} rows updated from {linkedServerName}.", "Update Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void button32_Click(object sender, EventArgs e)
        {
            UpdateLengthFromLinkedServer("SAE01PRESS02");
            UpdateLengthFromLinkedServer("SAE01PRESS01");
        }
        private void UpdateLengthForSoNum(string linkedServerName, TextBox txtCurrJ)
        {
            string soNum = txtCurrJ.Text.Trim();
            if (string.IsNullOrEmpty(soNum))
                return;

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
                using (SqlConnection conn = new SqlConnection(connectionString_stackplan))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@SoNum", soNum);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                // silently ignore errors or optionally handle them differently
            }
        }

        private void button33_Click(object sender, EventArgs e)
        {
            if (chkboxCStackplan2.Checked)
            {
                UpdateLengthForSoNum("SAE01PRESS02", txtCurrJ2);
            }

            if (chkboxCStackplan1.Checked)
            {
                UpdateLengthForSoNum("SAE01PRESS01", txtCurrJ1);
            }
        }
        private void ClearPressListBox(int pressNum)
        {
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
    ListBox targetListBox)
        {
            string basketCurrent = txtBasketCurrent.Text.Trim();
            if (string.IsNullOrEmpty(basketCurrent))
                return;

            if (!int.TryParse(txtLayerId.Text.Trim(), out int layerId))
                return;

            string pcsSumQuery = $@"
        SELECT layer, SUM(ISNULL(PCS, 0)) AS SumPCS
        FROM [{pressServerName}].[APEX].[dbo].[LAYER]
        WHERE BASKET_ID = @basketId AND SAW_JOB_ID = @layerID
        GROUP BY layer
        ORDER BY layer DESC;
    ";

            var pcsByLayer = new List<(int Layer, int SumPCS)>();

            using (SqlConnection connEDW = new SqlConnection(connectionString))
            using (SqlCommand cmdPCS = new SqlCommand(pcsSumQuery, connEDW))
            {
                cmdPCS.Parameters.AddWithValue("@basketId", basketCurrent);
                cmdPCS.Parameters.AddWithValue("@layerID", layerId);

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
                    // handle exception if needed
                    return;
                }
            }

            targetListBox.Items.Clear();

            if (pcsByLayer.Count == 0)
            {
                targetListBox.Items.Add("No PCS data found.");
                return;
            }

            foreach (var (layer, sumPCS) in pcsByLayer)
            {
                targetListBox.Items.Add($"L={layer}: T= {sumPCS}");
            }
        }


        private void button34_Click(object sender, EventArgs e)
        {
            ClearPressListBox(1);  // Clears Lbpress1
            ClearPressListBox(2);  // Clears Lbpress2
                                   // For press 1


            UpdatePressListBoxWithSumPCSByLayer("SAE01PRESS01", txtLbasketC1, txtLayerIDC1, Lbpress1);
            UpdatePressListBoxWithSumPCSByLayer("SAE01PRESS02", txtLbasketC2, txtLayerIDC2, Lbpress2);
        }
        public static void SyncPressData(int pressNum, string currj, int currdie, int csawjob)
        {
            string sourceServer = pressNum == 1 ? "SAE01PRESS01" : "SAE01PRESS02";
            string sourceConnStr = connectionString;
            string targetConnStr = connectionString_stackplan;
         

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
                fetchCmd.Parameters.AddWithValue("@sawjob", csawjob);
                fetchCmd.Parameters.AddWithValue("@sonum", currj);
                fetchCmd.Parameters.AddWithValue("@dienumber", currdie);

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
                                upsertCmd.Parameters.AddWithValue("@sonum", sonum);
                                upsertCmd.Parameters.AddWithValue("@dienumber", dienumber);
                                upsertCmd.Parameters.AddWithValue("@id", id);
                                upsertCmd.Parameters.AddWithValue("@layer", layer);
                                upsertCmd.Parameters.AddWithValue("@basket_id", basket_id);
                                upsertCmd.Parameters.AddWithValue("@total_pcs", total_pcs);
                                upsertCmd.Parameters.AddWithValue("@ln_basket", ln_basket);
                                upsertCmd.Parameters.AddWithValue("@sawjob", csawjob);
                                upsertCmd.Parameters.AddWithValue("@pressnum", pressNum);

                                targetConn.Open();
                                upsertCmd.ExecuteNonQuery();
                            }
                        }
                    }
                }
            }
        }


        private void button35_Click(object sender, EventArgs e)
        {
            try
            {
                // ----- Press 1 -----
                if (!string.IsNullOrWhiteSpace(txtLayerIDC1.Text))
                {
                    string sonum1 = txtCurrJ1.Text.Trim();
                    int dienumber1 = int.Parse(txtDie1.Text.Trim());
                    int csawjob1 = int.Parse(txtLayerIDC1.Text.Trim());

                    SyncPressData(1, sonum1, dienumber1, csawjob1);
                }

                // ----- Press 2 -----
                if (!string.IsNullOrWhiteSpace(txtLayerIDC2.Text))
                {
                    string sonum2 = txtCurrJ2.Text.Trim();
                    int dienumber2 = int.Parse(txtDie2.Text.Trim());
                    int csawjob2 = int.Parse(txtLayerIDC2.Text.Trim());

                    SyncPressData(2, sonum2, dienumber2, csawjob2);
                }
            }
            catch
            {
                // Suppress all errors silently
            }
        }

        private void button36_Click(object sender, EventArgs e)
      
          
        {
            //string connectionString = "Data Source=YOUR_SERVER;Initial Catalog=YOUR_DATABASE;Integrated Security=True";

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
                using (SqlConnection connection = new SqlConnection(connectionString_stackplan))
                {
                    connection.Open();
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        int rowsAffected = command.ExecuteNonQuery();
                    //    MessageBox.Show($"Update successful. {rowsAffected} rows affected.");
                    }
                }
            }
            catch 
            {
             //   MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void button37_Click(object sender, EventArgs e)
        {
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
                using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    cmd.ExecuteNonQuery();
                    // No feedback
                }
            }
            catch
            {
                // Optionally log the error or ignore silently
            }
        }

        private void button38_Click(object sender, EventArgs e)
        {
            {
                using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                {
                    using (SqlCommand cmd = new SqlCommand("dbo.UpdateProfileCodeSpacers", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        try
                        {
                            conn.Open();
                            cmd.ExecuteNonQuery();
                       //     MessageBox.Show("Stored procedure executed successfully!");
                        }
                        catch (Exception ex)
                        {
                        //    MessageBox.Show("Error executing stored procedure: " + ex.Message);
                        }
                    }
                }
            }
        }

        private void button39_Click(object sender, EventArgs e)
        {

            // Define the SQL update command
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
                using (SqlConnection conn = new SqlConnection(connectionString_Teststackedplan))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery(); // Executes the UPDATE

               //   MessageBox.Show($"{rowsAffected} row(s) updated successfully.");
                }
            }
            catch (Exception ex)
            {
        //   MessageBox.Show("Error: " + ex.Message);
            }
        }
        public void SyncPressWorkorders(string pressServer)
        {
           // string connectionString = "Server=YOUR_SQL_SERVER;Database=StackPlan;Integrated Security=True;";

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

            using (SqlConnection con = new SqlConnection(connectionString_stackplan))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                con.Open();
                int rows = cmd.ExecuteNonQuery();
             //   MessageBox.Show($"{rows} new rows inserted from {pressServer}.");
            }
        }

        private void button40_Click(object sender, EventArgs e)
        {
            SyncPressWorkorders("SAE01PRESS01");
            SyncPressWorkorders("SAE01PRESS02");
        }
    }
}


