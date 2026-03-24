namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates for querying saw job information from the APEX database.
    /// </summary>
    public static class SawJobLookupSqlScripts
    {
        /// <summary>
        /// SQL template to select the current active saw job.
        /// <para>
        /// Returns the die name, temper, sales order number (SONUM), and piece number (PCS_NUM)
        /// for the most recent saw job that has started but not yet stopped.
        /// </para>
        /// <remarks>
        /// The template expects a single string format parameter for the database name.
        /// </remarks>
        /// </summary>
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

        /// <summary>
        /// SQL template to select the most recent completed saw job.
        /// <para>
        /// Returns the die name, temper, sales order number (SONUM), and piece number (PCS_NUM)
        /// for the last saw job that has both a start and stop date.
        /// </para>
        /// <remarks>
        /// The template expects a single string format parameter for the database name.
        /// Results are ordered by stop date in descending order.
        /// </remarks>
        /// </summary>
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
