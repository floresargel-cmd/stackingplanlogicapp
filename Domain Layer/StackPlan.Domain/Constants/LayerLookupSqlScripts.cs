namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates for querying layer-related data in the APEX database.
    /// </summary>
    public static class LayerLookupSqlScripts
    {
        /// <summary>
        /// SQL template for selecting the sum of PCS (pieces) grouped by layer from the LAYER table.
        /// <para>
        /// The template expects a database name as the first format argument.
        /// </para>
        /// <para>
        /// Parameters:
        /// <list type="bullet">
        ///   <item>
        ///     <description><c>@basketId</c>: The basket identifier to filter records.</description>
        ///   </item>
        ///   <item>
        ///     <description><c>@layerId</c>: The saw job identifier to filter records.</description>
        ///   </item>
        /// </list>
        /// </para>
        /// <para>
        /// The query returns the layer number and the sum of PCS for each layer, ordered in descending order by layer.
        /// </para>
        /// </summary>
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
