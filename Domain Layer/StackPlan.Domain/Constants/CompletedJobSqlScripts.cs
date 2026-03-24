namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script constants for operations related to completed jobs.
    /// </summary>
    public static class CompletedJobSqlScripts
    {
        /// <summary>
        /// SQL script to select completed jobs for the current day from two different press job sources.
        /// Combines results from SAE01PRESS02 and SAE01PRESS01 databases, joining with work order data.
        /// Returns a unique job identifier (<c>NeSoNum</c>), die number, and press number for jobs
        /// that have a non-null completion date and started today.
        /// </summary>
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
        /// SQL script to create a temporary table <c>#CompletedJobs</c> for storing completed job data.
        /// The table includes columns for the unique job identifier (<c>NeSoNum</c>), die number, and press number.
        /// </summary>
        public const string CreateTempCompletedJobsTable = @"
CREATE TABLE #CompletedJobs
(
    NeSoNum NVARCHAR(100) NOT NULL,
    DieNum NVARCHAR(50) NOT NULL,
    Press INT NOT NULL
);";

        /// <summary>
        /// SQL script to update the status of rows in the <c>epicsProduction2</c> table to 5,
        /// for records that match entries in the <c>#CompletedJobs</c> temporary table
        /// based on job identifier, die number, and press number.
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
