namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script templates for layer lookup operations.
    /// </summary>
    public static class LayerLookupSqlScripts
    {
        /// <summary>
        /// SQL template to retrieve the sum of pieces (PCS) grouped by layer.
        /// </summary>
        /// <remarks>
        /// This query selects layers and their total piece counts from the LAYER table.
        /// Results are grouped by layer and ordered in descending order.
        /// <para>
        /// <strong>Template Parameters:</strong>
        /// <list type="bullet">
        /// <item><description>{0} - The database name to be formatted into the query.</description></item>
        /// </list>
        /// </para>
        /// <para>
        /// <strong>Query Parameters:</strong>
        /// <list type="bullet">
        /// <item><description>@basketId - The basket identifier to filter results.</description></item>
        /// <item><description>@layerId - The saw job identifier to filter results.</description></item>
        /// </list>
        /// </para>
        /// </remarks>
        public const string SelectLayerPcsSumsTemplate = @"
            SELECT
                layer,
                SUM(ISNULL(PCS, 0)) AS SumPCS
            FROM [{0}].[APEX].[dbo].[LAYER]
            WHERE BASKET_ID = @basketId
              AND SAW_JOB_ID = @layerId
            GROUP BY layer
            ORDER BY layer DESC;";
    }
}
