namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for managing completed job operations.
    /// Provides queries for retrieving, checking existence, and updating completed job records
    /// from APEX press job databases and EPICS production systems.
    /// </summary>
    public static class CompletedJobSqlScripts
    {
        /// <summary>
        /// Retrieves all completed jobs for the current date from both press systems (SAE01PRESS01 and SAE01PRESS02).
        /// Joins Press_Job, Saw_Job, and WorkOrder tables to gather comprehensive job information.
        /// Results are ordered by completion date in descending order.
        /// </summary>
        /// <remarks>
        /// Returns the following columns:
        /// <list type="bullet">
        /// <item><description>SONum - Sales Order Number</description></item>
        /// <item><description>SOItemNum - Sales Order Item Number</description></item>
        /// <item><description>Lot - Lot Number</description></item>
        /// <item><description>Start_Time - Job start timestamp</description></item>
        /// <item><description>Completed_Dt - Job completion timestamp</description></item>
        /// <item><description>SchedDt - Scheduled date</description></item>
        /// <item><description>DieNum - Die number</description></item>
        /// <item><description>CopyNum - Copy number</description></item>
        /// <item><description>neSoNum - Concatenated SO identifier (SONum-SOItemNum-Lot)</description></item>
        /// <item><description>Press - Press identifier</description></item>
        /// </list>
        /// Filters:
        /// <list type="bullet">
        /// <item><description>Only jobs started today (compared by date)</description></item>
        /// <item><description>Only jobs with a completed date (non-null Completed_Dt)</description></item>
        /// </list>
        /// </remarks>
        public const string SelectCompletedJobsToday = @"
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
            INNER JOIN SAE01PRESS02.APEX.dbo.Saw_Job sj
                ON pj.ID = sj.Press_Job_ID
            INNER JOIN EPICS.foy.WorkOrder ewo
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
            INNER JOIN SAE01PRESS01.APEX.dbo.Saw_Job sj
                ON pj.ID = sj.Press_Job_ID
            INNER JOIN EPICS.foy.WorkOrder ewo
                ON ewo.SONum = sj.SONum
               AND ewo.SOItemNum = sj.SOItemNum
               AND ewo.Lot = sj.Lot
            WHERE CAST(pj.Start_Time AS DATE) = CAST(GETDATE() AS DATE)
              AND sj.Completed_Dt IS NOT NULL

            ORDER BY Completed_Dt DESC;";

        /// <summary>
        /// Checks if a completed job record exists in the epicsproduction2 table
        /// based on the combination of die number, press number, and sales order number.
        /// Returns the count of matching records (0 or 1 expected).
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@DieNum - Die number to search for</description></item>
        /// <item><description>@Press - Press number to search for</description></item>
        /// <item><description>@NeSoNum - Concatenated sales order identifier (format: SONum-SOItemNum-Lot)</description></item>
        /// </list>
        /// </remarks>
        public const string CheckEpicsProduction2ExistsByCompletedKey = @"
            SELECT COUNT(1)
            FROM dbo.epicsproduction2
            WHERE die = @DieNum
              AND pressnum = @Press
              AND sonum = @NeSoNum;";

        /// <summary>
        /// Updates the status of a completed job in the epicsproduction2 table.
        /// Identifies the record by die number, press number, and sales order number.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// <list type="bullet">
        /// <item><description>@Status - New status value to set</description></item>
        /// <item><description>@DieNum - Die number identifying the record</description></item>
        /// <item><description>@Press - Press number identifying the record</description></item>
        /// <item><description>@NeSoNum - Concatenated sales order identifier (format: SONum-SOItemNum-Lot)</description></item>
        /// </list>
        /// </remarks>
        public const string UpdateEpicsProduction2CompletedStatus = @"
            UPDATE dbo.epicsproduction2
            SET status = @Status
            WHERE die = @DieNum
              AND pressnum = @Press
              AND sonum = @NeSoNum;";
    }
}
