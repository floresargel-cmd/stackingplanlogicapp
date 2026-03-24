namespace StackPlan.Domain.Constants
{
    public static class SawJobLookupSqlScripts
    {
        public const string SelectCurrentSawJobTemplate = @"
            SELECT TOP (1)
                d.name AS DIE,
                t.name AS Temper,
                wo.WO_ITEM + '-' + CAST(wo.WO_LOT AS VARCHAR(20)) AS SONUM,
                wo.PCS_NUM
            FROM [{0}].[APEX].[dbo].[SAW_JOB] sj
            INNER JOIN [{0}].[APEX].[dbo].[PRESS_JOB] pj
                ON pj.id = sj.PRESS_JOB_ID
            INNER JOIN [{0}].[APEX].[dbo].[WORKORDER] wo
                ON wo.id = pj.WORKORDER_ID
            INNER JOIN [{0}].[APEX].[dbo].[DIE] d
                ON d.id = wo.DIE_ID
            INNER JOIN [{0}].[APEX].[dbo].[TEMPER] t
                ON t.id = wo.TEMPER_ID
            WHERE sj.START_DT IS NOT NULL
              AND sj.STOP_DT IS NULL;";

        public const string SelectPreviousSawJobTemplate = @"
            SELECT TOP (1)
                d.name AS DIE,
                t.name AS Temper,
                wo.WO_ITEM + '-' + CAST(wo.WO_LOT AS VARCHAR(20)) AS SONUM,
                wo.PCS_NUM
            FROM [{0}].[APEX].[dbo].[SAW_JOB] sj
            INNER JOIN [{0}].[APEX].[dbo].[PRESS_JOB] pj
                ON pj.id = sj.PRESS_JOB_ID
            INNER JOIN [{0}].[APEX].[dbo].[WORKORDER] wo
                ON wo.id = pj.WORKORDER_ID
            INNER JOIN [{0}].[APEX].[dbo].[DIE] d
                ON d.id = wo.DIE_ID
            INNER JOIN [{0}].[APEX].[dbo].[TEMPER] t
                ON t.id = wo.TEMPER_ID
            WHERE sj.START_DT IS NOT NULL
              AND sj.STOP_DT IS NOT NULL
            ORDER BY sj.STOP_DT DESC;";
    }
}
