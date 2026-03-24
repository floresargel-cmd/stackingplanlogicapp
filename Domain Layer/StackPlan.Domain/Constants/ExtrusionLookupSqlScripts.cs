namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates for extrusion job lookups.
    /// </summary>
    public static class ExtrusionLookupSqlScripts
    {
        /// <summary>
        /// SQL template to select the latest started extrusion job.
        /// <para>
        /// The template expects a database name as a format argument (<c>{0}</c>).
        /// </para>
        /// <para>
        /// Returns the most recent work order with status 'STARTED', including item, lot, sales order number,
        /// piece number, die name, and temper name.
        /// </para>
        /// <example>
        /// Usage:
        /// <code>
        /// string sql = string.Format(ExtrusionLookupSqlScripts.SelectLatestStartedExtrusionJobTemplate, "MyDatabase");
        /// </code>
        /// </example>
        /// </summary>
        public const string SelectLatestStartedExtrusionJobTemplate = @"
            SELECT TOP (1)
                wo.wo_item,
                wo.wo_lot,
                (wo.wo_item + '-' + CAST(wo.wo_lot AS VARCHAR(50))) AS soNum,
                wo.pcs_num,
                die.name AS die_name,
                temper.name AS temper_name
            FROM [{0}].[APEX].[dbo].[V_WORKORDER_INFO] info
            INNER JOIN [{0}].[APEX].[dbo].[V_WORKORDER] wo
                ON wo.id = info.id
            LEFT JOIN [{0}].[APEX].[dbo].[DIE] die
                ON wo.die_id = die.id
            LEFT JOIN [{0}].[APEX].[dbo].[TEMPER] temper
                ON wo.temper_id = temper.id
            WHERE info.workorder_status_name = 'STARTED'
            ORDER BY wo.id DESC;";
    }
}
