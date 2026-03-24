namespace StackPlan.Domain.Constants
{
    public static class CompletedJobSqlScripts
    {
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

        public const string CreateTempCompletedJobsTable = @"
CREATE TABLE #CompletedJobs
(
    NeSoNum NVARCHAR(100) NOT NULL,
    DieNum NVARCHAR(50) NOT NULL,
    Press INT NOT NULL
);";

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
