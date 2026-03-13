namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for querying and processing completed production jobs.
    /// </summary>
    public static class CompletedJobSqlScripts
    {
        /// <summary>
        /// SQL query to retrieve completed jobs for the current date from both press database servers.
        /// Combines results from SAE01PRESS02 and SAE01PRESS01 APEX databases, joining Press_Job, 
        /// Saw_Job, and EPICS WorkOrder tables. Returns jobs that started today and have a completed date.
        /// </summary>
        /// <remarks>
        /// Returns columns:
        /// - NeSoNum: Concatenated string of SONum, SOItemNum, and Lot separated by hyphens
        /// - DieNum: The die number associated with the job
        /// - Press: The press number where the job was executed
        /// </remarks>
        public const string SelectCompletedJobsForToday = @"
SELECT 
    CONCAT(
        CAST(ewo.SONum AS VARCHAR(100)) COLLATE Latin1_General_CI_AS,
        '-',
        CAST(ewo.SOItemNum AS VARCHAR(100)) COLLATE Latin1_General_CI_AS,
        '-',
        CAST(ewo.Lot AS VARCHAR(100)) COLLATE Latin1_General_CI_AS
    ) AS NeSoNum,
    CAST(ewo.DieNum AS VARCHAR(50)) AS DieNum,
    CAST(ewo.Press AS INT) AS Press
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
    CONCAT(
        CAST(ewo.SONum AS VARCHAR(100)) COLLATE Latin1_General_CI_AS,
        '-',
        CAST(ewo.SOItemNum AS VARCHAR(100)) COLLATE Latin1_General_CI_AS,
        '-',
        CAST(ewo.Lot AS VARCHAR(100)) COLLATE Latin1_General_CI_AS
    ) AS NeSoNum,
    CAST(ewo.DieNum AS VARCHAR(50)) AS DieNum,
    CAST(ewo.Press AS INT) AS Press
FROM SAE01PRESS01.APEX.dbo.Press_Job pj
INNER JOIN SAE01PRESS01.APEX.dbo.Saw_Job sj
    ON pj.ID = sj.Press_Job_ID
INNER JOIN EPICS.foy.WorkOrder ewo
    ON ewo.SONum = sj.SONum
   AND ewo.SOItemNum = sj.SOItemNum
   AND ewo.Lot = sj.Lot
WHERE CAST(pj.Start_Time AS DATE) = CAST(GETDATE() AS DATE)
  AND sj.Completed_Dt IS NOT NULL;";

        /// <summary>
        /// SQL script to create a temporary table for storing completed job information.
        /// The table structure matches the output of <see cref="SelectCompletedJobsForToday"/>.
        /// </summary>
        public const string CreateTempCompletedJobsTable = @"
CREATE TABLE #CompletedJobs
(
    NeSoNum NVARCHAR(100) NOT NULL,
    DieNum NVARCHAR(50) NOT NULL,
    Press INT NOT NULL
);";

        /// <summary>
        /// SQL script to update production order status to completed (status = 5) in the 
        /// epicsProduction2 table based on matching records in the #CompletedJobs temporary table.
        /// Matches are determined by sales order number (sonum), die number (die), and press number (pressnum).
        /// </summary>
        public const string UpdateTargetRowsFromTempTable = @"
UPDATE ep
SET ep.status = 5
FROM [StackPlan].[dbo].[epicsProduction2] ep
INNER JOIN #CompletedJobs cj
    ON ep.sonum = cj.NeSoNum
   AND ep.die = cj.DieNum
   AND ep.pressnum = cj.Press;";
    }
}
