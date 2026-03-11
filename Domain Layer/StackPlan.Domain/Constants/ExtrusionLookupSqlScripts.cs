namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script templates for querying extrusion-related data from the APEX database.
    /// </summary>
    public static class ExtrusionLookupSqlScripts
    {
        /// <summary>
        /// SQL query template to retrieve the most recently started extrusion job.
        /// </summary>
        /// <remarks>
        /// This query joins work order information with die and temper details to provide
        /// a complete view of the latest active extrusion job. The query uses a parameterized
        /// database name placeholder for dynamic database targeting.
        /// 
        /// <para><strong>Template Parameters:</strong></para>
        /// <list type="bullet">
        /// <item><description>{0} - The database name to query</description></item>
        /// </list>
        /// 
        /// <para><strong>Returns the following columns:</strong></para>
        /// <list type="bullet">
        /// <item><description>wo_item - Work order item identifier</description></item>
        /// <item><description>wo_lot - Work order lot number</description></item>
        /// <item><description>soNum - Concatenated sales order number (format: item-lot)</description></item>
        /// <item><description>pcs_num - Number of pieces</description></item>
        /// <item><description>die_name - Name of the die used in the extrusion process</description></item>
        /// <item><description>temper_name - Name of the temper specification</description></item>
        /// </list>
        /// 
        /// <para><strong>Query Behavior:</strong></para>
        /// <list type="bullet">
        /// <item><description>Filters work orders with status 'STARTED'</description></item>
        /// <item><description>Orders by work order ID in descending order</description></item>
        /// <item><description>Returns only the most recent record (TOP 1)</description></item>
        /// </list>
        /// </remarks>
        /// <example>
        /// Usage with string.Format:
        /// <code>
        /// string query = string.Format(SelectLatestStartedExtrusionJobTemplate, "ProductionDB");
        /// </code>
        /// </example>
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
