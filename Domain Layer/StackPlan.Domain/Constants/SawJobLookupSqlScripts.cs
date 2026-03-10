namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL query templates for looking up saw job information from the APEX database.
    /// </summary>
    public static class SawJobLookupSqlScripts
    {
        /// <summary>
        /// SQL query template to retrieve the currently active saw job.
        /// Selects the job that has started but not yet completed (START_DT is not null and STOP_DT is null).
        /// </summary>
        /// <remarks>
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>{0} - Database/server name</description></item>
        /// </list>
        /// <para>Returns the following columns:</para>
        /// <list type="bullet">
        /// <item><description>DIE - Die name</description></item>
        /// <item><description>Temper - Temper name</description></item>
        /// <item><description>SONUM - Work order number in format 'WO_ITEM-WO_LOT'</description></item>
        /// <item><description>PCS_NUM - Piece count from the work order</description></item>
        /// </list>
        /// </remarks>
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
        /// SQL query template to retrieve the most recently completed saw job.
        /// Selects the job that has both started and completed (START_DT and STOP_DT are not null),
        /// ordered by the most recent stop date.
        /// </summary>
        /// <remarks>
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>{0} - Database/server name</description></item>
        /// </list>
        /// <para>Returns the following columns:</para>
        /// <list type="bullet">
        /// <item><description>DIE - Die name</description></item>
        /// <item><description>Temper - Temper name</description></item>
        /// <item><description>SONUM - Work order number in format 'WO_ITEM-WO_LOT'</description></item>
        /// <item><description>PCS_NUM - Piece count from the work order</description></item>
        /// </list>
        /// </remarks>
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
